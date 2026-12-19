output "api_url" {
  value = "https://${azurerm_linux_web_app.api.default_hostname}"
}

output "ui_url" {
  value = local.ui_url
}

# Deploy token for the UI's GitHub Action (secret AZURE_STATIC_WEB_APPS_API_TOKEN_PROUD_CLIFF_03E3D300F).
output "ui_deploy_token" {
  value     = azurerm_static_web_app.ui.api_key
  sensitive = true
}
