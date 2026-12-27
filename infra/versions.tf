terraform {
  required_version = ">= 1.9"

  required_providers {
    azurerm = {
      source  = "hashicorp/azurerm"
      version = "~> 4.0"
    }
    random = {
      source  = "hashicorp/random"
      version = "~> 3.6"
    }
  }

  # Resource group, storage account e key (um estado por ambiente: auth-function-<env>.tfstate)
  # vêm do pipeline (-backend-config), a partir das variáveis da organização do bootstrap.
  backend "azurerm" {
    container_name   = "tfstate"
    use_oidc         = true
    use_azuread_auth = true
  }
}

provider "azurerm" {
  features {}

  # Os providers da assinatura são registrados uma vez pelo bootstrap.
  resource_provider_registrations = "none"
}
