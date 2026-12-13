# Settings for a deployed environment

The values in [`appsettings.Development.json`](../src/TenebrousLands.Management.Api/appsettings.Development.json) only work on your
own machine. A deployed API reads its settings from environment variables, or from the host's secret store for the
secret ones; never from a file in the repo. An environment variable spells the setting's path with two underscores,
so `Admin:PasswordHash` becomes `Admin__PasswordHash`.

Set each of these before the first deploy, and check the list again whenever the API gains a setting.

## The API (Azure Container Apps)

| Environment variable | Secret | What it is |
| --- | --- | --- |
| `ConnectionStrings__ManagementDb` | Yes | The Azure PostgreSQL connection string. |
| `Admin__Username` | No | The admin's username. |
| `Admin__PasswordHash` | Yes | The hash of the admin's password. [docs/admin-password.md](admin-password.md) shows how to make it. |
| `Jwt__SigningKey` | Yes | A random key of 32 bytes, base64 encoded, that signs the sign-in tokens. Never reuse the development key. |
| `AdminSite__Origins__0` | No | The admin site's address, such as `https://<your-site>.azurestaticapps.net`, with no trailing `/`. The API refuses the site's requests (CORS) from any other address. |
| `Database__MigrateOnStartup` | No | `true` while the API runs as a single replica. With several, run migrations from the deploy pipeline instead and set it to `false`. |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | No | `true`. Container Apps' ingress is a proxy, so without it every visitor looks like the proxy's address and shares one sign-in limit (5 a minute) and one guest limit (30 a minute). |

If a required setting is missing, the API stops at start-up and its log names the setting. With the forwarded headers
setting missing, the API starts but the log line `Rate limit refused ... from <address>` shows the same address for
every visitor.

## The admin site (Azure Static Web Apps)

| Build variable | What it is |
| --- | --- |
| `VITE_API_URL` | The API's address, such as `https://<your-api>.azurecontainerapps.io`. It is read when the site is built, so changing it means building again. |

A site built without it shows "VITE_API_URL is not set" on the sign-in form. A wrong address shows "Can't reach the
API".

## Checking it worked

Open the API's `/health` address in a browser: it answers `Healthy` when the API is up and reaches the database. Then
sign in on the admin site as the admin and as a guest.
