# Settings for a deployed environment

The values in [`appsettings.Development.json`](../src/TenebrousLands.Management.Api/appsettings.Development.json) only work on your
own machine. A deployed API reads its settings from environment variables, or from the host's secret store for the
secret ones; never from a file in the repo. An environment variable spells the setting's path with two underscores,
so `Admin:PasswordHash` becomes `Admin__PasswordHash`.

Set each of these before the first deploy, and check the list again whenever the API gains a setting.

## What is deployed

Everything is in the Azure subscription *TenebrousLands Subscription* (pay-as-you-go), in the resource group
`rg-tenebrous-management`, region East US. It was made with the Azure CLI. No name here is a secret.

| What | Name | Address or note |
| --- | --- | --- |
| API | Container App `ca-tenebrous-management-api` | https://api.tenebrouslands.com, also at its own address https://ca-tenebrous-management-api.delightfuldune-62a70c15.eastus.azurecontainerapps.io. 0.25 vCPU and 0.5 GiB, scales from 0 to 1 replica. |
| Its environment | Container Apps environment `cae-tenebrous-management` | Consumption plan |
| Its logs | Log Analytics workspace `log-tenebrous-management` | Capped at 0.1 GB a day, kept 30 days |
| Admin site | Static Web App `swa-tenebrous-management` | https://admin.tenebrouslands.com, also at its own address https://purple-tree-0b07d740f.8.azurestaticapps.net. Free tier, region East US 2 (Free has no East US). |
| Domain | `tenebrouslands.com`, registered at Cloudflare | DNS at Cloudflare; see [The domain](#the-domain) |
| API image | `ghcr.io/mrberto/tenebrouslandsmanagement/management-api` | GitHub Container Registry, public, tagged with the commit |
| Database | Neon, free tier, region AWS US East 1 | Not in Azure: a pay-as-you-go subscription has no free Azure PostgreSQL |
| Deploy identity | Entra app registration `gh-tenebrous-management-deploy` | Contributor on the resource group only. Its federated credential trusts workflow runs on `main` of this repository, so GitHub stores no Azure secret. |
| Budget | `tenebrous-monthly-5usd` | $5 a month on the subscription. Emails the Owner at 50%, 80% and 100% of actual spend, and at 100% forecast. |

Each of these is free or inside a free allowance, so a month should cost $0. The API scales to zero when idle, so the
first request after a quiet spell takes a few seconds longer.

## How a deploy runs

A push to `main` runs [`ci.yml`](../.github/workflows/ci.yml). After the API and site jobs pass, `Deploy API` pushes
the image to ghcr.io, points the Container App at it and waits until `/health` answers `Healthy`. Then
`Deploy admin site` builds the site with the API's address as `VITE_API_URL` and uploads it. A failing test stops both.
A pull request runs the tests only.

The deploy jobs sign in to Azure with OIDC and need three repository variables (Settings → Secrets and variables →
Actions → Variables). They are ids, not secrets, but they are kept out of this public repo:

| Variable | Where to find its value |
| --- | --- |
| `AZURE_CLIENT_ID` | Azure portal → Microsoft Entra ID → App registrations → `gh-tenebrous-management-deploy` → Overview → Application (client) ID |
| `AZURE_TENANT_ID` | The same Overview page → Directory (tenant) ID |
| `AZURE_SUBSCRIPTION_ID` | Azure portal → Subscriptions → *TenebrousLands Subscription* → Subscription ID |

With any of them missing, `azure/login` fails with "Not all values are present".

The federated credential (`github-main` on the app registration) must match the subject GitHub puts in the token,
character for character. GitHub writes the owner and repository with their numeric ids:
`repo:MrBerto@35472878/TenebrousLandsManagement@1461598222:ref:refs/heads/main`. "AADSTS700213: No matching federated
identity record found" means they differ: the job log prints the subject GitHub sent on the line `subject claim -`.
Renaming or transferring the repository changes it, and so does running the deploy from another branch.

A rename also changes the image path, because `ci.yml` names the image `ghcr.io/${GITHUB_REPOSITORY,,}/management-api`.
The first deploy after a rename pushes a new package. It may start private: open it on GitHub → Package settings, make
it public, and under Manage Actions access give this repository the Write role.

The image package on ghcr.io is public and linked to this repository, so its workflows may push to it and Azure pulls
it without a password. The very first push, which created the package, failed with "error from registry: denied";
re-running the job worked. If a push is denied again, open the package on GitHub → Package settings → Manage Actions
access and check that this repository has the Write role.

If `/health` answers `500` while the log shows `FormatException` from `AdminSignIn.SigningKey`, the
`jwt-signing-key` secret is not plain base64. Making the key in Git Bash on Windows can leave a carriage return on
its end; make it in PowerShell with `[Convert]::ToBase64String` instead.

## The API (Azure Container Apps)

| Environment variable | Secret | What it is |
| --- | --- | --- |
| `ConnectionStrings__ManagementDb` | Yes | The PostgreSQL connection string, in the Npgsql form `Host=…;Database=…;Username=…;Password=…;SSL Mode=Require`. |
| `Admin__Username` | No | The admin's username. |
| `Admin__PasswordHash` | Yes | The hash of the admin's password. [docs/admin-password.md](admin-password.md) shows how to make it. |
| `Jwt__SigningKey` | Yes | A random key of 32 bytes, base64 encoded, that signs the sign-in tokens. Never reuse the development key. |
| `AdminSite__Origins__0`, `AdminSite__Origins__1`, … | No | Each address the admin site is served from, with no trailing `/`. The API refuses the site's requests (CORS) from any other address. Deployed: `__0` is `https://purple-tree-0b07d740f.8.azurestaticapps.net`, `__1` is `https://admin.tenebrouslands.com`. |
| `Database__MigrateOnStartup` | No | `true` while the API runs as a single replica. With several, run migrations from the deploy pipeline instead and set it to `false`. |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | No | `true`. Container Apps' ingress is a proxy, so without it every visitor looks like the proxy's address and shares one sign-in limit (5 a minute) and one guest limit (30 a minute). |

The secret ones are Container App secrets (`db-connection`, `admin-password-hash`, `jwt-signing-key`), and the
environment variables point to them with `secretref:`. To replace one, put the secret's name in place of `<name>` and
the new value in place of `<value>`, keeping the quotes:

```powershell
az containerapp secret set -g rg-tenebrous-management -n ca-tenebrous-management-api --secrets "<name>=<value>"
```

It prints nothing when it worked. The app reads secrets when it starts, so restart it next. This lists the revisions:

```powershell
az containerapp revision list -g rg-tenebrous-management -n ca-tenebrous-management-api -o table
```

With the newest revision's name in place of `<revision>`:

```powershell
az containerapp revision restart -g rg-tenebrous-management -n ca-tenebrous-management-api --revision <revision>
```

A value typed on the command line stays in your shell history. Clear it afterwards, or set the secret in the portal
instead (the Container App → Settings → Secrets).

If a required setting is missing, the API stops at start-up and its log names the setting. With the forwarded headers
setting missing, the API starts but the log line `Rate limit refused ... from <address>` shows the same address for
every visitor.

## The admin site (Azure Static Web Apps)

| Build variable | What it is |
| --- | --- |
| `VITE_API_URL` | The API's address, `https://api.tenebrouslands.com`. It is read when the site is built, so changing it means building again. The deploy job sets it from `API_URL` at the top of [`ci.yml`](../.github/workflows/ci.yml), which is also the address its `/health` check calls. |

A site built without it shows "VITE_API_URL is not set" on the sign-in form. A wrong address shows "Can't reach the
API".

## Checking it worked

Open the API's `/health` address in a browser: it answers `Healthy` when the API is up and reaches the database. Then
sign in on the admin site as the admin and as a guest. Last, check that `GET /fish` answers with the list and an
`ETag`:

```powershell
curl.exe -i https://api.tenebrouslands.com/fish
```

It starts with `HTTP/1.1 200 OK` and has an `ETag:` line. If the site says "Can't reach the API" while `/health`
answers, the site's address is missing from the `AdminSite__Origins__…` settings.

## The domain

`tenebrouslands.com` is registered at Cloudflare, and its DNS is there too. Three records point it at Azure:

| Type | Name | Content | Proxy status |
| --- | --- | --- | --- |
| `CNAME` | `admin` | `purple-tree-0b07d740f.8.azurestaticapps.net` | DNS only |
| `CNAME` | `api` | `ca-tenebrous-management-api.delightfuldune-62a70c15.eastus.azurecontainerapps.io` | DNS only |
| `TXT` | `asuid.api` | The Container App's custom domain verification id | |

Keep both CNAMEs **DNS only** (the gray cloud). With Cloudflare's proxy on, Azure can't renew its HTTPS certificates
for the two names, and they stop working when the current ones expire. Azure issues and renews both certificates
itself, free.

This prints the verification id for the `TXT` record:

```powershell
az containerapp show -g rg-tenebrous-management -n ca-tenebrous-management-api --query properties.customDomainVerificationId -o tsv
```

The site's name was attached with `az staticwebapp hostname set`, and the API's with `az containerapp hostname add`,
then `az containerapp hostname bind --validation-method CNAME`, which also makes its certificate.
