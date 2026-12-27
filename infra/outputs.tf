output "resource_group_name" {
  value = azurerm_resource_group.auth.name
}

output "function_app_name" {
  value = azurerm_function_app_flex_consumption.auth.name
}

output "default_hostname" {
  value = azurerm_function_app_flex_consumption.auth.default_hostname
}

# Lido pelo pipeline para cadastrar a chave na function depois do deploy; nunca impresso.
output "gateway_function_key" {
  sensitive = true
  value     = random_password.gateway_function_key.result
}
