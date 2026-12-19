terraform {
  required_version = ">= 1.5"

  required_providers {
    azurerm = {
      source  = "hashicorp/azurerm"
      version = "~> 4.0"
    }
  }

  # Same state storage as the JUJU Terraform, under its own key.
  backend "azurerm" {
    resource_group_name  = "msl-juju-tfstate"
    storage_account_name = "mslterraformstate"
    container_name       = "juju-terraform"
    key                  = "sendnconnect-rfid/terraform.tfstate"
  }
}

provider "azurerm" {
  features {}
  subscription_id                 = var.subscription_id
  resource_provider_registrations = "none"
}
