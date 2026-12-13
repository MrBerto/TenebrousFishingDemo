# Admin password

The admin site has one account. The API never stores its password, only a hash of it in `Admin:PasswordHash`. On
sign-in it hashes what you typed and compares the two.

## The development password

After cloning, sign in to the local admin site with:

- Username: `admin`
- Password: `local-dev-password`

[`appsettings.Development.json`](../src/TenebrousLands.Management.Api/appsettings.Development.json) holds that password's hash. Both
are public, on purpose: they only protect a database on your own machine. Every deployed environment sets its own hash
and never uses this one.

If you store your own hash in user-secrets (below), it overrides this one on your machine only: your password works
and `local-dev-password` no longer does. User-secrets are read only when the API runs in the Development environment,
which `dotnet run` uses by default.

## Changing it

### 1. Make a hash

From the repository root, in a terminal (CMD or PowerShell):

```bash
dotnet run --project src/TenebrousLands.Management.Api -- hash-password
```

At the `Admin password:` prompt, type the password and press Enter. It prints one line starting with `AQAAAAIA…`:
that's the hash. Copy it.

- **Use a terminal, not Visual Studio's Run button.** Started from Visual Studio, the prompt isn't where you're
  looking, and nothing seems to happen.
- **Nothing after `hash-password`.** The password is never an argument, so it never lands in your shell history. With
  anything extra, the API starts normally instead (you'll see `Now listening on: http://localhost:5024`).
- **What you type is visible on screen.** Don't run it while sharing your screen.
- **It writes no file.** It only prints the hash; putting it somewhere is the next step.

### 2. Give the hash to the API

**Just for you (recommended):** keep it in [user-secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets),
outside the repository. It overrides the value in `appsettings.Development.json`. Run each line on its own, from
the repository root.

Once per clone, unless `TenebrousLands.Management.Api.csproj` already has a `UserSecretsId` (it's a random id, fine to commit):

```bash
dotnet user-secrets init --project src/TenebrousLands.Management.Api
```

Then, with the hash in place of `<hash>`, keeping the quotes:

```bash
dotnet user-secrets set "Admin:PasswordHash" "<hash>" --project src/TenebrousLands.Management.Api
```

Leave `appsettings.Development.json` as it is. If its `PasswordHash` is empty and user-secrets has none either, the API
refuses to start with `The PasswordHash field is required`.

**For everyone who clones the repository:** replace the hash in `appsettings.Development.json`. That file is public, so
only do it for a throwaway password, and update the note at its top and the README, which both name
`local-dev-password`. Don't paste the hash of a password you use anywhere else: anyone can download it and try
passwords against it offline.

### 3. Restart and check

The API reads its settings only at start-up, so stop it (Ctrl+C) and run it again. Sign in at http://localhost:5173
with the new password; the old one should be refused.

To go back to `local-dev-password`:

```bash
dotnet user-secrets remove "Admin:PasswordHash" --project src/TenebrousLands.Management.Api
```

## If the API won't start

`Failed to bind to address http://127.0.0.1:5024: address already in use` means an earlier copy of the API is still
running, often one started from Visual Studio or another terminal. Stop that one first; in PowerShell this finds it:

```powershell
Get-Process -Id (Get-NetTCPConnection -LocalPort 5024 -State Listen).OwningProcess
```
