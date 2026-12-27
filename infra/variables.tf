variable "environment" {
  description = "Ambiente: hom (branch develop) ou prod (branch main)."
  type        = string

  validation {
    condition     = contains(["hom", "prod"], var.environment)
    error_message = "environment deve ser hom ou prod."
  }
}

variable "location" {
  description = "Região dos recursos."
  type        = string
  default     = "brazilsouth"
}

variable "prefix" {
  description = "Prefixo dos nomes dos recursos."
  type        = string
  default     = "autorepair"
}

variable "shared_resource_group_name" {
  description = "Resource group criado pelo bootstrap, onde fica o Key Vault compartilhado."
  type        = string
}

variable "key_vault_name" {
  description = "Key Vault compartilhado criado pelo bootstrap."
  type        = string
}

variable "gateway_resource_group_name" {
  description = "Resource group do API Management (repo fiap-autorepair-infra-k8s)."
  type        = string
  default     = "rg-autorepair-aks"
}

variable "maximum_instance_count" {
  description = "Teto de instâncias da function. Baixo de propósito: limita a vazão de tentativas de login (ver o README)."
  type        = number
  default     = 5
}

variable "jwt_issuer" {
  description = "Issuer do token (precisa ser igual ao da API)."
  type        = string
  default     = "Fiap.Workshop"
}

variable "jwt_audience" {
  description = "Audience do token (precisa ser igual ao da API)."
  type        = string
  default     = "Fiap.Workshop"
}
