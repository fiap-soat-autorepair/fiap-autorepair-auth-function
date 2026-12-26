data "azurerm_key_vault" "shared" {
  name                = var.key_vault_name
  resource_group_name = var.shared_resource_group_name
}

resource "azurerm_resource_group" "auth" {
  name     = "rg-${var.prefix}-auth-${var.environment}"
  location = var.location
}

# Nome do storage é global na Azure e limitado a 24 caracteres minúsculos.
resource "random_string" "storage_suffix" {
  length  = 6
  special = false
  upper   = false
}

resource "azurerm_storage_account" "auth" {
  name                            = "st${var.prefix}fn${var.environment}${random_string.storage_suffix.result}"
  resource_group_name             = azurerm_resource_group.auth.name
  location                        = azurerm_resource_group.auth.location
  account_tier                    = "Standard"
  account_replication_type        = "LRS"
  min_tls_version                 = "TLS1_2"
  allow_nested_items_to_be_public = false

  identity {
    type = "SystemAssigned"
  }
}

# Onde o pacote publicado fica para o Flex Consumption.
resource "azurerm_storage_container" "deployments" {
  name                  = "deployments"
  storage_account_id    = azurerm_storage_account.auth.id
  container_access_type = "private"
}

resource "azurerm_service_plan" "auth" {
  name                = "asp-${var.prefix}-auth-${var.environment}"
  resource_group_name = azurerm_resource_group.auth.name
  location            = azurerm_resource_group.auth.location
  os_type             = "Linux"
  sku_name            = "FC1"
}

# O endpoint e o cabeçalho OTLP só existem no Key Vault quando a license key do New Relic foi
# informada no repo do cluster. Uma Key Vault reference para um segredo inexistente viraria o
# texto literal "@Microsoft.KeyVault(...)" e quebraria o exporter, então só entra se existir.
data "azurerm_key_vault_secrets" "shared" {
  key_vault_id = data.azurerm_key_vault.shared.id
}

locals {
  name = "func-${var.prefix}-auth-${var.environment}"

  otlp_enabled = contains(data.azurerm_key_vault_secrets.shared.names, "otel-exporter-otlp-endpoint")

  key_vault_reference = "@Microsoft.KeyVault(VaultName=${data.azurerm_key_vault.shared.name};SecretName=%s)"

  app_settings = merge(
    {
      "AzureWebJobsStorage__accountName"     = azurerm_storage_account.auth.name
      "ConnectionStrings__DefaultConnection" = format(local.key_vault_reference, "${var.environment}-sql-auth-connection-string")
      "Jwt__SecretKey"                       = format(local.key_vault_reference, "${var.environment}-jwt-secret-key")
      "Jwt__Issuer"                          = var.jwt_issuer
      "Jwt__Audience"                        = var.jwt_audience
      "Jwt__ExpirationInMinutes"             = "15"
      "OTEL_SERVICE_NAME"                    = "fiap-autorepair-auth-function-${var.environment}"
      "OTEL_RESOURCE_ATTRIBUTES"             = "deployment.environment.name=${var.environment}"
    },
    local.otlp_enabled ? {
      "OTEL_EXPORTER_OTLP_ENDPOINT" = format(local.key_vault_reference, "otel-exporter-otlp-endpoint")
      "OTEL_EXPORTER_OTLP_HEADERS"  = format(local.key_vault_reference, "otel-exporter-otlp-headers")
      "OTEL_EXPORTER_OTLP_PROTOCOL" = "http/protobuf"
    } : {}
  )
}

resource "azurerm_function_app_flex_consumption" "auth" {
  name                = local.name
  resource_group_name = azurerm_resource_group.auth.name
  location            = azurerm_resource_group.auth.location
  service_plan_id     = azurerm_service_plan.auth.id

  storage_container_type      = "blobContainer"
  storage_container_endpoint  = "${azurerm_storage_account.auth.primary_blob_endpoint}${azurerm_storage_container.deployments.name}"
  storage_authentication_type = "SystemAssignedIdentity"

  runtime_name           = "dotnet-isolated"
  runtime_version        = "10.0"
  maximum_instance_count = var.maximum_instance_count
  instance_memory_in_mb  = 2048

  https_only   = true
  app_settings = local.app_settings

  identity {
    type = "SystemAssigned"
  }

  site_config {}
}

# Os dois papéis que a identidade dos pipelines pode atribuir (condição do bootstrap).
resource "azurerm_role_assignment" "storage" {
  scope                = azurerm_storage_account.auth.id
  role_definition_name = "Storage Blob Data Owner"
  principal_id         = azurerm_function_app_flex_consumption.auth.identity[0].principal_id
  principal_type       = "ServicePrincipal"
}

resource "azurerm_role_assignment" "key_vault" {
  scope                = data.azurerm_key_vault.shared.id
  role_definition_name = "Key Vault Secrets User"
  principal_id         = azurerm_function_app_flex_consumption.auth.identity[0].principal_id
  principal_type       = "ServicePrincipal"
}
