# Tenebrous Fishing Demo

An admin website that changes a mobile game while you watch. Recolour a fish, make it bigger, or add a custom fish on
the site, tap **Refresh** in the iPhone game, and the changed fish is in the lake.

The game is a lake-shore fishing scene cut from *Tenebrous Lands*, a procedurally generated medieval game in Unity. The
game's own code and art live in a private repository (the art is licensed); this repository is everything around it:
the API, the database, the admin site, the shared fish contract and the pipeline that ships them.

> **Status:** in progress. API, database, contract and admin site run locally; Azure deployment and the iPhone build
> are next. See [Milestones](#milestones).

## How it fits together

```mermaid
flowchart LR
    admin["Admin site<br/>React + TypeScript<br/>(Azure Static Web Apps)"]
    api["Fish API<br/>.NET 10 minimal API<br/>(Azure Container Apps)"]
    db[("PostgreSQL<br/>(Azure Database)")]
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
3. The game saves every list it receives. With no network it uses the saved list, and on a first launch with no network
   the default fish built into the game, so the demo still works on bad conference Wi-Fi. The screen always says
   which one it is using.

## What's in here

| Path | What |
| --- | --- |
| [`contracts/`](contracts/) | The JSON of `GET /fish`, with a sample both sides test against |
| [`src/FishingDemo.Contracts`](src/FishingDemo.Contracts/) | The fish classes, the edit rules and the default fish, shared by the API **and the Unity game**. .NET Standard 2.1, C# 9, no dependencies, and also a Unity package. |
| [`src/FishingDemo.Api`](src/FishingDemo.Api/) | The API: endpoints, EF Core + PostgreSQL, migrations, admin sign-in |
| [`admin/`](admin/) | The admin site: React + TypeScript on Vite. Pictures of the base fish are in `admin/public/fish/`. |
| [`tests/`](tests/) | xUnit: the rules and contract, and the API against a real PostgreSQL in Docker |
| [`.github/workflows/`](.github/workflows/) | CI: build, test, lint, Docker image |
| [`docs/`](docs/) | How-tos, such as [changing the admin password](docs/admin-password.md), [adding the fish pictures](docs/fish-pictures.md) and [the settings a deployed environment needs](docs/deploy-settings.md) |

## The API

| | Endpoint | |
| --- | --- | --- |
| `GET` | `/fish` | Every fish, default and custom, for the game. Public. `ETag` / `If-None-Match` → `304`. |
| `POST` | `/admin/login` | Username and password → an 8-hour **editor** bearer token. Rate limited to 5 a minute per address. |
| `POST` | `/admin/guest` | No password → an 8-hour **guest** bearer token, read only. Rate limited to 30 a minute per address. |
| `GET` | `/admin/fish` | The same list, for the admin site. Editor or guest. |
| `POST` | `/admin/fish` | Adds a custom fish. Editor only. `{ baseId, name, tint, minSize, maxSize }` → `201` with the fish. `400` with the field that broke a rule (a name already in use is a `name` problem), `409` when there are already 30 custom fish. |
| `PUT` | `/admin/fish/{id}` | Edits a fish. Editor only. `{ name, tint, minSize, maxSize }`; a default fish sends its own name unchanged. `400` with the field that broke a rule, `404` for an unknown fish. |
| `DELETE` | `/admin/fish/{id}` | Deletes a custom fish. Editor only. `204`; `409` for a default fish, `404` for an unknown one. |

A guest gets `403` from every endpoint that changes a fish. Adding, editing or deleting a fish moves the list's
`version`, and so the ETag, forward.
| `GET` | `/health` | Up, and the database reachable. |
| `GET` | `/openapi/v1.json` | OpenAPI document. |

## Run it locally

You need the .NET 10 SDK, Node 22 or later, and Docker. From the repository root, start PostgreSQL on
localhost:5432, then the API, which migrates the database on start and listens on http://localhost:5024:

```bash
docker compose up -d db
dotnet run --project src/FishingDemo.Api
```

In a second terminal, start the admin site. The `cp` line makes your local settings file, once; in CMD use `copy`
instead. When `npm run dev` prints its address, the site is on http://localhost:5173.

```bash
cd admin
cp .env.example .env.local
npm install
npm run dev
```

Sign in with `admin` / `local-dev-password`. Those development values are in
[`appsettings.Development.json`](src/FishingDemo.Api/appsettings.Development.json) and protect nothing; every deployed
environment sets its own through environment variables. To change the password, see
[docs/admin-password.md](docs/admin-password.md). To look without signing in, click **Continue as a guest**: you
see every fish but can change none.

Tests: `dotnet test` (the API tests need Docker running), and `npm run lint && npm run build` in `admin/`.

## Design choices and trade-offs

- **One contract, compiled into both sides.** The fish classes and edit rules are a dependency-free .NET Standard 2.1
  library that the API references as a project and Unity loads as a package. The game applies the same rules to
  whatever it loads, so a bad list can never reach the lake. The admin site mirrors the rules in TypeScript for instant
  feedback; the API stays the authority.
- **Offline first, but never silently stale.** Three sources in order: the API, the saved list, the built-in list. The
  game always shows which one it's using.
- **Refresh, not push.** A button the presenter taps is predictable in a 30-second demo. Polling or SignalR would be the
  next step for a real product.
- **The site edits look, not species.** A fish's tint and size range can change, and a custom fish is a new name,
  tint and size range on a default fish's model. Which species exist, their models, their size limits and their
  behaviour stay in code (`BaseFishCatalog` in the contracts, which the game compiles), and so does seeded world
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
- **Themes are CSS variables.** Every colour, font and themed image is a variable in
  [`admin/src/index.css`](admin/src/index.css). Teal sets them all and follows the system's dark mode; Medieval
  inherits Teal and overrides what it changes. The medieval group box frame is a 9-slice `border-image` that
  [`build-frame.ps1`](admin/src/themes/medieval/build-frame.ps1) assembles from the corner and band pieces.
- **Tests against real PostgreSQL** (Testcontainers), not an in-memory fake, so CI exercises what production runs.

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

| | Target | |
| --- | --- | --- |
| 1 | early Dec 2026 | The fishing scene on an iPhone (TestFlight), touch controls, built-in fish |
| 2 | Dec 20 | The game reads fish from the deployed API, with saved fish and Refresh |
| 3 | Jan 5 2027 | Admin site deployed; the whole demo works end to end |
| 4 | after | Leaderboard |

## How AI tools were used

Built with [Claude Code](https://claude.com/claude-code) as a pair programmer: scaffolding, the first draft of the
endpoints, tests and site, and reviews against the project's coding standards. Design decisions, scope and every
commit were reviewed and made by me.

## License

[MIT](LICENSE)
