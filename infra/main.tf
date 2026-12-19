locals {
  rg_id  = "/subscriptions/${var.subscription_id}/resourceGroups/${var.resource_group_name}"
  ui_url = "https://${azurerm_static_web_app.ui.default_host_name}"

  cors_settings = {
    for i, origin in concat([local.ui_url], var.extra_cors_origins) : "Cors__AllowedOrigins__${i}" => origin
  }
}

data "azurerm_service_plan" "shared" {
  name                = var.app_service_plan_name
  resource_group_name = var.resource_group_name
}

# Both apps already exist; these blocks adopt them into Terraform instead of creating new ones.
import {
  to = azurerm_linux_web_app.api
  id = "${local.rg_id}/providers/Microsoft.Web/sites/${var.api_name}"
}

import {
  to = azurerm_static_web_app.ui
  id = "${local.rg_id}/providers/Microsoft.Web/staticSites/${var.ui_name}"
}

# ── Card service ───────────────────────────────────────────
resource "azurerm_linux_web_app" "api" {
  name                = var.api_name
  resource_group_name = var.resource_group_name
  location            = data.azurerm_service_plan.shared.location
  service_plan_id     = data.azurerm_service_plan.shared.id
  https_only          = true

  # Off today; deploys use the Azure login in GitHub Actions, not publish passwords.
  ftp_publish_basic_authentication_enabled       = false
  webdeploy_publish_basic_authentication_enabled = false

  site_config {
    always_on                         = true
    health_check_path                 = "/health"
    health_check_eviction_time_in_min = 10
    minimum_tls_version               = "1.2"
    ftps_state                        = "FtpsOnly"

    application_stack {
      dotnet_version = "8.0"
    }
  }

  app_settings = merge({
    ASPNETCORE_ENVIRONMENT = "Production"

    # Azure App Configuration (DB connection string, Key Vault references for the DB user/password).
    AZURE_APPCONFIG_ENDPOINT = var.app_config_endpoint
    AZURE_CLIENT_ID          = var.api_client_id
    AZURE_TENANT_ID          = var.tenant_id

    # Zitadel token validation. App Configuration may also set these; the values are the same.
    Zitadel__Authority            = var.zitadel_authority
    Zitadel__Audience             = var.zitadel_audience
    Zitadel__RequireHttpsMetadata = "true"
    BypassAuth                    = "false"

    # Kafka on the VPS (same broker as JUJU). The address comes from App Configuration key
    # MQ_SERVER_URL (label "prod"); the broker only accepts SSL.
    AZURE_APPCONFIG_LABEL    = "prod"
    Kafka__SecurityProtocol  = "Ssl"
  }, local.cors_settings)

  logs {
    detailed_error_messages = false
    failed_request_tracing  = false

    application_logs {
      file_system_level = "Warning"
    }

    http_logs {
      file_system {
        retention_in_days = 3
        retention_in_mb   = 100
      }
    }
  }

  lifecycle {
    ignore_changes = [
      # Set by hand in the portal; Terraform must never hold or remove it.
      app_settings["AZURE_CLIENT_SECRET"],
      app_settings["azure.vault.url"],
      app_settings["WEBSITE_HTTPLOGGING_RETENTION_DAYS"],
      tags,
    ]
  }
}

# ── UI ─────────────────────────────────────────────────────
resource "azurerm_static_web_app" "ui" {
  name                = var.ui_name
  resource_group_name = var.resource_group_name
  location            = var.ui_location
  sku_tier            = "Free"
  sku_size            = "Free"

  lifecycle {
    # The GitHub link was made in the portal; the deploy itself is the GitHub Action in the UI repo.
    ignore_changes = [repository_url, repository_branch, repository_token, app_settings, tags]
  }
}
