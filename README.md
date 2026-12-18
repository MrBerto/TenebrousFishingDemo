# Tenebrous Lands Management

A management website for a mobile/PC game, built from modules, one per part of the game. The first is **Fishing**:
recolor a fish, make it bigger, or add a custom fish on the site, and the game's PC build reads the changed fish from
the API the next time it starts. The goal is the iPhone game changing while you watch: tap **Refresh** and the changed
fish is in the lake.

![The fishing page of the admin site](docs/images/admin-fishing.png)

The game is *Tenebrous Lands*, a procedurally generated medieval game in Unity; the fishing module drives its lake-shore
fishing scene. The game's own code and art live in a private repository (the art is licensed); this repository is
everything around it: the API, the database, the admin site, the shared contracts and the pipeline that ships them.

> **Status:** in progress. Every push to `main` that passes the tests deploys the API to Azure Container Apps and the
> admin site to Azure Static Web Apps. The game, a PC build for now, reads its fish from the deployed API when it
> starts and saves them; to pick up a change, restart it. The iPhone build and the in-game Refresh button come later.
> See [Milestones](#milestones).

| | Address |
| --- | --- |
| API | https://api.tenebrouslands.com (`/health`, `/fish`) |
| Admin site | https://admin.tenebrouslands.com |

## How it fits together

```mermaid
flowchart LR
    admin["Admin site<br/>React + TypeScript<br/>(Azure Static Web Apps)"]
    api["Management API<br/>.NET 10 minimal API<br/>(Azure Container Apps)"]
    db[("PostgreSQL<br/>(Neon, free tier)")]
    game["iPhone game<br/>Unity"]
    cache["Saved fish<br/>on the phone"]
    builtin["Default fish<br/>built into the game"]

    admin -- "sign in, add, edit, delete fish" --> api
    api -- EF Core --> db
    game -- "GET /fish (ETag)" --> api
    game -. "no network" .-> cache
    cache -. "never fetched" .-> builtin
```

1. The admin signs in and edits a fish's tint or size range, or adds a custom fish based on a default one. The API
   checks the change against the shared rules, stores it and moves the list's version forward.
2. In the game, **Refresh** asks `GET /fish` with the version it already has. An unchanged list costs one empty `304`.
   Until the Refresh button is built, the game asks once, when it starts.
3. The game saves every list it receives. With no network it uses the saved list, and on a first launch with no network
   the default fish built into the game, so the game still works on bad conference Wi-Fi. The screen always says
   which one it is using.

## What's in here

| Path | What |
| --- | --- |
| [`contracts/`](contracts/) | The JSON of `GET /fish`, with a sample both sides test against |
| [`src/TenebrousLands.Management.Contracts`](src/TenebrousLands.Management.Contracts/) | What the API **and the Unity game** share, one folder per module. `Fishing/`: the fish classes, the edit rules and the default fish. .NET Standard 2.1, C# 9, no dependencies, and also a Unity package. |
| [`src/TenebrousLands.Management.Data`](src/TenebrousLands.Management.Data/) | The database: `ManagementDb` (EF Core + PostgreSQL), each module's tables and repository in its own folder, and the migrations |
| [`src/TenebrousLands.Management.Api`](src/TenebrousLands.Management.Api/) | The API: admin sign-in in `Admin/`, each module's endpoints in its own folder (`Fishing/`) |
| [`admin/`](admin/) | The admin site: React + TypeScript on Vite. See [The admin site's folders](#the-admin-sites-folders). Pictures of the base fish are in `admin/public/fish/`. |
| [`tests/`](tests/) | xUnit: the rules and contract (`Contracts.Tests`), the endpoints against a fake repository (`Api.UnitTests`, no Docker), and the whole API against a real PostgreSQL in Docker (`Api.Tests`) |
| [`.github/workflows/`](.github/workflows/) | CI: build, test, lint, Docker image; on `main`, deploy the API and the admin site to Azure. See [docs/deploy-settings.md](docs/deploy-settings.md). |
| [`docs/`](docs/) | How-tos, such as [changing the admin password](docs/admin-password.md), [changing the database](docs/database-migrations.md), [adding the fish pictures](docs/fish-pictures.md) and [the settings a deployed environment needs](docs/deploy-settings.md) |

## Modules

A module is one part of the game the site manages, and it is a folder on each side:

| Side | Where the fishing module lives |
| --- | --- |
| Admin site | `admin/src/Modules/Fishing/`: its page, its forms, its types and its endpoints, listed in `admin/src/modules.ts` |
| API | `src/TenebrousLands.Management.Api/Fishing/`, mapped in `Program.cs` with `MapFishingModule()` |
| Database | `src/TenebrousLands.Management.Data/Fishing/`: its tables, added to `ManagementDb` with `AddFishing()`, and `IFishRepository`, registered in `ManagementDataSetup` |
| Contracts | `src/TenebrousLands.Management.Contracts/Fishing/`, when the game needs the module's classes |

A new module adds the same folders and one entry in each of those lists. The sign-in, the roles, the theme, the header
with a tab per module and the error banner are shared, so a module brings only its own page and data.

## The admin site's folders

| Folder | What |
| --- | --- |
| `admin/src/` | `App.tsx` (the header, the module tabs, the sign-in gate, the error banner and the question before unsaved changes are lost), `modules.ts`, `http.ts` (every request), `unsavedChanges.ts` (a page's count of unsaved forms), `savedChoice.ts` (display preferences kept between visits), `useMediaQuery.ts` and `index.css` (the theme variables and the shared styles) |
| `admin/src/Login/` | The sign-in form and the session: signing in, signing out and the role |
| `admin/src/CustomControls/` | Controls any module can use, such as `GroupBox`, `ProblemList` and `useConfirm` (the themed confirmation dialog) |
| `admin/src/Theme/` | The theme list, the theme picker and the Medieval theme's images |
| `admin/src/Modules/<Module>/` | One folder per module |

## The API

Shared by every module:

| | Endpoint | |
| --- | --- | --- |
| `POST` | `/admin/login` | Username and password → an 8-hour **editor** bearer token. Rate limited to 5 a minute per address. |
| `POST` | `/admin/guest` | No password → an 8-hour **guest** bearer token, read only. Rate limited to 30 a minute per address. |
| `GET` | `/health` | Up, and the database reachable. |
| `GET` | `/openapi/v1.json` | OpenAPI document. |

The fishing module:

| | Endpoint | |
| --- | --- | --- |
| `GET` | `/fish` | Every fish, default and custom, for the game. Public. `ETag` / `If-None-Match` → `304`. |
| `GET` | `/admin/fish` | The same list, for the admin site. Editor or guest. |
| `POST` | `/admin/fish` | Adds a custom fish. Editor only. `{ baseId, name, tint, minSize, maxSize }` → `201` with the fish. `400` with the field that broke a rule (a name already in use is a `name` problem), `409` when there are already 30 custom fish. |
| `PUT` | `/admin/fish/{id}` | Edits a fish. Editor only. `{ name, tint, minSize, maxSize }`; a default fish sends its own name unchanged. `400` with the field that broke a rule, `404` for an unknown fish. |
| `DELETE` | `/admin/fish/{id}` | Deletes a custom fish. Editor only. `204`; `409` for a default fish, `404` for an unknown one. |

A guest gets `403` from every endpoint that changes anything. Adding, editing or deleting a fish moves the list's
`version`, and so the ETag, forward.

## Run it locally

You need the .NET 10 SDK 10.0.405 or later (the version [`global.json`](global.json) names), Node 22 or later, and
Docker. From the repository root, start PostgreSQL on localhost:5432, then the API, which migrates the database on
start and listens on http://localhost:5024:

```bash
docker compose up -d db
dotnet run --project src/TenebrousLands.Management.Api
```

A clone from before the rename to Tenebrous Lands Management kept its fish in a Docker volume called `fishdemo-db`. The
database is now `tenebrous`, in a new volume `tenebrous-db`, so the first `docker compose up -d db` after the rename
starts it empty and the API fills it with the default fish; custom fish made before are not carried over. To find the
old volume, run:

```powershell
docker volume ls
```

Its name ends in `fishdemo-db`, such as `tenebrousfishingdemo_fishdemo-db` (the start is your clone's folder name).
With that name in place of `<volume>`, delete it:

```powershell
docker volume rm <volume>
```

It prints the volume's name when it worked. "volume is in use" means an old container still holds it: run
`docker compose down` first, then delete the volume again.

In a second terminal, start the admin site. The `cp` line makes your local settings file, once; in CMD use `copy`
instead. When `npm run dev` prints its address, the site is on http://localhost:5173.

```bash
cd admin
cp .env.example .env.local
npm install
npm run dev
```

Sign in with `admin` / `local-dev-password`. Those development values are in
[`appsettings.Development.json`](src/TenebrousLands.Management.Api/appsettings.Development.json) and protect nothing; every deployed
environment sets its own through environment variables. To change the password, see
[docs/admin-password.md](docs/admin-password.md). To look without signing in, click **Continue as a guest**: you
see every fish but can change none.

Tests: `dotnet test` runs the API's tests (the integration tests in `Api.Tests` need Docker running). In `admin/`,
`npm test` runs the site's tests, and `npm run lint` and `npm run build` check its code. Without Docker, the endpoint
tests still run on their own in a few seconds:

```powershell
dotnet test tests/TenebrousLands.Management.Api.UnitTests
```

It ends with a line starting `Passed!` and the number of tests. If it fails with "file is locked by
TenebrousLands.Management.Api", the API is running from the same build: stop it (Ctrl+C in its terminal) and run the
tests again.

The site's tests need neither the API nor a browser: they run in a simulated page with the API's answers faked. From
the `admin` folder, run:

```powershell
npm test
```

It ends with `Test Files` and `Tests` lines that say `passed` and the counts. A failing test prints `FAIL`, the
test's name, and what it expected beside what it got. If it fails at once with "'vitest' is not recognized as an
internal or external command" (in Git Bash, "vitest: not found"), the test packages are not installed yet: run
`npm install` in `admin/` and try again.

## Design choices and trade-offs

- **Modules share the frame, not each other.** One sign-in, one pair of roles, one database and one theme serve every
  module; a module's own code stays in its folder on each side and never reaches into another module's. The roles'
  policies (`read`, `edit`) apply to every module, so a new module needs no new sign-in work.
- **The database is its own project, behind a repository per module.** The API's endpoints check the rules and call
  `IFishRepository`; the tables, the queries that keep the fish list's version in step, and the migrations are in the
  Data project. The records and tables are `internal` to it and the repository speaks the shared contract classes, so
  the compiler, not only review, keeps database code out of the API, and an endpoint can be tested against a fake
  repository. EF Core's `DbContext` is already a unit of work, so there is no generic `IRepository<T>` on top of it:
  each repository names the operations its module needs.
- **One contract, compiled into both sides.** The fish classes and edit rules are a dependency-free .NET Standard 2.1
  library that the API references as a project and Unity loads as a package. The game applies the same rules to
  whatever it loads, so a bad list can never reach the lake. The admin site mirrors the rules in TypeScript for instant
  feedback; the API stays the authority.
- **Offline first, but never silently stale.** Three sources in order: the API, the saved list, the built-in list. The
  game always shows which one it's using.
- **Refresh, not push.** A button the presenter taps is predictable when showing the game live. Polling or SignalR would be the
  next step for a real product.
- **The site edits look, not species.** A fish's tint and size range can change, and a custom fish is a new name,
  tint and size range on a default fish's model. Which species exist, their models, their size limits and their
  behavior stay in code (`BaseFishCatalog` in the contracts, which the game compiles), and so does seeded world
  generation: server data is cosmetic.
- **Water categories are data, not screens.** Each base fish has a water type: freshwater, saltwater or anadromous.
  From that, each fish in `GET /fish` lists its categories, `lakesAndRivers` and/or `sea`. The lake scene and the site
  show `lakesAndRivers` only, so a sea scene needs no new contract.
- **A version that never moves back.** A deleted fish leaves no `updatedAt` behind, so the version is one row of its
  own, moved forward in the same transaction as every add, edit and delete. The row stays locked until the change
  commits, so two changes at once still get two versions.
- **Previews tint like the game.** The site multiplies the tint into each pixel of the base fish's picture and leaves
  its transparency alone, as the game's shader does. Every picture is drawn on one scale, so a large carp looks
  larger than a large chub. See [docs/fish-pictures.md](docs/fish-pictures.md).
- **A separate table type.** `FishRecord` is stored, `Fish` is sent; the schema can change without changing the
  contract.
- **Migrations on start-up** are fine for one replica. With several, they would move into the deploy pipeline.
- **Permissions live in the token, not the page.** The role (`editor` or `guest`) is a claim in the signed token and
  each admin endpoint has a policy for it. The site hides the Save, Add and Delete buttons from a guest only as a
  courtesy; a guest who calls `POST`, `PUT` or `DELETE` anyway gets `403`. A guest can see only what the public `GET /fish` already shows, so anything that
  must stay private never goes behind the guest role.
- **Themes are CSS variables.** Every color, font and themed image is a variable in
  [`admin/src/index.css`](admin/src/index.css). Teal sets them all and follows the system's dark mode; Medieval
  inherits Teal and overrides what it changes. The medieval group box frame is a 9-slice `border-image` that
  [`build-frame.ps1`](admin/src/Theme/medieval/build-frame.ps1) assembles from the corner and band pieces.
- **Two layers of API tests.** The integration tests run the whole API against real PostgreSQL (Testcontainers), not
  an in-memory fake, so CI exercises what production runs. The endpoint tests swap in a fake `IFishRepository` to
  cover what a real database cannot be made to do on cue: a fish deleted by another editor between the check and the
  change, or the database failing, and they prove a refused request never reaches the repository.

## Known limitations

- One admin account and an open guest role, with a password hash and signing key from configuration. A real product
  would use an identity provider and roles.
- Sign-in and guest visits are rate limited per client address. Behind Azure Container Apps' ingress the API must be
  told to trust the proxy, with the environment variable `ASPNETCORE_FORWARDEDHEADERS_ENABLED` set to `true`;
  without it every visitor shares the proxy's address and a single limit. [docs/deploy-settings.md](docs/deploy-settings.md)
  lists it with every other setting a deployed environment needs.
- The leaderboard isn't built yet. When it is, the game will report its own scores, so a score could be faked. The fixes
  worth having: server-issued catch sessions, plausibility checks against each fish's size range and catch timing, and
  signed requests.

## Milestones

| | Target | | Status |
| --- | --- | --- | --- |
| 1 | Dec 20 2026 | The game reads fish from the deployed API, with saved fish | Done, on PC. Fish load once when the game starts; restart it to pick up a change. |
| 2 | Jan 5 2027 | Admin site deployed; the fishing module works end to end | Done |
| 3 | later | The fishing scene on an iPhone (TestFlight), touch controls, and an in-game Refresh | Not started |
| 4 | after | Leaderboard | Not started |

## How AI tools were used

Built with [Claude Code](https://claude.com/claude-code) as a pair programmer: scaffolding, the first draft of the
endpoints, tests and site, and reviews against the project's coding standards. Design decisions, scope and every
commit were reviewed and made by me.

## License

[MIT](LICENSE)
