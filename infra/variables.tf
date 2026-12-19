variable "subscription_id" {
  type    = string
  default = "3f864e3f-69af-4304-b1aa-e96cdc020553"
}

variable "tenant_id" {
  type    = string
  default = "c466d599-238d-413a-9197-42a4fa6d85fd"
}

variable "resource_group_name" {
  type    = string
  default = "metasolutionlab-resources"
}

# ── Card service (App Service) ─────────────────────────────
variable "api_name" {
  type    = string
  default = "sendnconnect-rfid-systems"
}

# Shared plan: other apps run on it too, so Terraform only reads it.
variable "app_service_plan_name" {
  type    = string
  default = "ASP-metasolutionlabresources-846a"
}

variable "app_config_endpoint" {
  type    = string
  default = "https://msl-app-configuration.azconfig.io"
}

# Entra app "sendnconnect-rfid-card-management". Its secret is set by hand in the portal, never in Terraform.
variable "api_client_id" {
  type    = string
  default = "a93eb470-144f-4bb5-a662-12b984b83aac"
}

# ── Zitadel ────────────────────────────────────────────────
variable "zitadel_authority" {
  type    = string
  default = "https://metasolutionlab-tenant-sso-koexbj.us1.zitadel.cloud"
}

# Project id of "sendnconnect-rfid"; Zitadel puts it in the token audience.
variable "zitadel_audience" {
  type    = string
  default = "370762415266123175"
}

# ── UI (Static Web App) ────────────────────────────────────
variable "ui_name" {
  type    = string
  default = "sendnconnect-rfid-ui"
}

variable "ui_location" {
  type    = string
  default = "eastus2"
}

variable "extra_cors_origins" {
  type    = list(string)
  default = ["http://localhost:3000"]
}
