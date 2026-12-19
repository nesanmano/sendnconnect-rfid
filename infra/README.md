# Infrastructure (Terraform)

Manages the RFID card service (App Service `sendnconnect-rfid-systems`) and the admin UI
(Static Web App `sendnconnect-rfid-ui`). Both already existed, so `import` blocks adopt them.

- State: storage account `mslterraformstate`, container `juju-terraform`, key `sendnconnect-rfid/terraform.tfstate`.
- The App Service plan is shared with other apps, so it is only read, never changed.
- `AZURE_CLIENT_SECRET` stays a manual app setting. Terraform ignores it.
- Code is deployed by the GitHub Actions in each repo, not by Terraform.

Run (Azure Cloud Shell is easiest, it is already signed in):

```bash
cd infra
terraform init
terraform plan
terraform apply
```
