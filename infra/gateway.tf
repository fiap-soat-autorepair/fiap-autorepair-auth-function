# Rota /<env>/auth no API Management criado pelo repo fiap-autorepair-infra-k8s (ticket 51). Fica
# aqui porque este repo conhece a URL e a chave da function; ver a decisão 9 do README do cluster.

data "azurerm_resources" "api_management" {
  resource_group_name = var.gateway_resource_group_name
  type                = "Microsoft.ApiManagement/service"
}

locals {
  api_management_name = one(data.azurerm_resources.api_management.resources).name
}

# Chave da function usada só pelo gateway. O valor nasce aqui, para o gateway não depender do host
# da function estar no ar durante o apply; o pipeline a cadastra na function depois do deploy
# (az functionapp keys set).
resource "random_password" "gateway_function_key" {
  length  = 48
  special = false
}

resource "azurerm_api_management_named_value" "auth_function_key" {
  name                = "auth-function-key-${var.environment}"
  resource_group_name = var.gateway_resource_group_name
  api_management_name = local.api_management_name
  display_name        = "auth-function-key-${var.environment}"
  secret              = true
  value               = random_password.gateway_function_key.result
}

resource "azurerm_api_management_api" "auth" {
  name                  = "auth-${var.environment}"
  resource_group_name   = var.gateway_resource_group_name
  api_management_name   = local.api_management_name
  revision              = "1"
  display_name          = "Auth (${var.environment})"
  path                  = "${var.environment}/auth"
  protocols             = ["https"]
  service_url           = "https://${azurerm_function_app_flex_consumption.auth.default_hostname}/api/v1/auth"
  subscription_required = false
}

resource "azurerm_api_management_api_operation" "authenticate_customer" {
  operation_id        = "authenticate-customer"
  api_name            = azurerm_api_management_api.auth.name
  api_management_name = local.api_management_name
  resource_group_name = var.gateway_resource_group_name
  display_name        = "Autenticar cliente por CPF"
  method              = "POST"
  url_template        = "/cpf"
}

resource "azurerm_api_management_api_policy" "auth" {
  api_name            = azurerm_api_management_api.auth.name
  api_management_name = local.api_management_name
  resource_group_name = var.gateway_resource_group_name

  xml_content = <<-XML
    <policies>
      <inbound>
        <base />
        <set-header name="x-functions-key" exists-action="override">
          <value>{{auth-function-key-${var.environment}}}</value>
        </set-header>
      </inbound>
      <backend>
        <base />
      </backend>
      <outbound>
        <base />
      </outbound>
      <on-error>
        <base />
      </on-error>
    </policies>
  XML

  depends_on = [azurerm_api_management_named_value.auth_function_key]
}
