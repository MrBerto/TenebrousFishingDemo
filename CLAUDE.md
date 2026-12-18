# Tenebrous Lands Management

Public backend and management site for Tenebrous Lands, built from modules. The first module is Fishing: the admin site
changes each lake fish's size and color tint, and the iPhone game picks it up when the player taps Refresh. The Unity
game itself lives in the private TenebrousLands repo (`Showcase/FishingShowcase`); its plan is
`AI Docs/FishingShowcase/Fishing-Showcase-Plan.md` there.

- `contracts/` — the JSON of `GET /fish`. The game and the API both test against the sample. Change it deliberately.
- Stack: .NET 10 minimal API, EF Core + Npgsql, PostgreSQL; React + TypeScript (Vite); Docker; GitHub Actions; Azure
  (Container Apps, Static Web Apps); the deployed database is Neon's free PostgreSQL.
- Projects: `TenebrousLands.Management.Api` (endpoints, sign-in), `.Data` (`ManagementDb`, records, repositories,
  migrations), `.Contracts` (shared with Unity). Database code goes in Data, never in the API.
- The API reaches the database only through a module's repository interface (`IFishRepository`), injected into the
  endpoint. No `ManagementDb`, `DbSet`, LINQ-to-EF query (`db.Fish.Where(...)`, `.FindAsync`, `.AnyAsync`, `.Add`,
  `.Remove`), `SaveChanges` or `Microsoft.EntityFrameworkCore` using in the API, except the registration and health
  check in `Api/Database/DatabaseSetup.cs`. Records and `DbSet`s stay `internal` to Data; repositories take and return
  the Contracts classes, never a record.
- A module is a folder of its own on every side: `admin/src/Modules/<Module>/` listed in `admin/src/modules.ts`,
  `Api/<Module>/` mapped in `Program.cs`, `Data/<Module>/` added to `ManagementDb` with its repository registered in
  `ManagementDataSetup`, and `Contracts/<Module>/` when the game needs it. A module never imports from another module; what two modules share moves to the shared code
  (`admin/src/Login`, `CustomControls`, `Theme` and the files at the top of `admin/src`, such as `http.ts`;
  `Api/Admin`). A hook or helper with nothing module-specific in it goes in the shared code even while only one module
  uses it.
- Shared models target .NET Standard 2.1 and C# 9 at most, so Unity can compile them. No dependencies in that project.
- The rules below in full, with their reasons: [docs/standards.md](docs/standards.md). Why the code is shaped as it
  is: [docs/design-decisions.md](docs/design-decisions.md). The C# style rules are in `.editorconfig` and fail the build.
- C# naming as in the game repo: `_privateField` (static too), `PascalCase`. Names over comments; `///` XML doc (JSDoc
  in TypeScript) where a comment stays. A *why* inside a body moves to a named test and `docs/design-decisions.md`.
  Contracts documents every public member.
- A name says what kind of thing it holds, in C# and TypeScript alike. A bare domain noun is only for that domain
  object: `fish` is a `Fish`, `fishList` a `FishList`. A service, collection or helper around it says so:
  `fishRepository`, `fishRoutes`, `fishApi`, `customFish` for a list. No name that reads as two things in the same
  scope (a `fish` and a `fish` record), and no single letters except a short lambda's parameter (`f => f.IsCustom`).
  Field names in the JSON contract (`FishList.fish`) stay as the contract spells them.
- US spelling everywhere: names, comments, messages and Markdown (`color`, `behavior`, `center`, `gray`, `canceled`,
  `judgment`, `license`). A name from outside the repo keeps its own spelling (`aria-labelledby`).
- Nothing fails silently: no empty `catch`, every failed request is logged and surfaced.
- A logger is named for the code that writes the line, never for a dependency it calls: `ILogger<ThatClass>`, or for
  a static endpoints class, `loggerFactory.CreateLogger(typeof(FishAdminEndpoints))`. One endpoints class logs under
  one name, so a single filter finds all of its lines.
- Secrets only in environment variables, user-secrets or the host's secret store. Never in the repo.
- Admin site: colors, fonts and themed images come only from the theme variables in `admin/src/index.css`. Components
  and other rules, including the stylesheets beside components, use the variables, never a literal; a themed image is
  a variable, never a `url()` in a component rule. Teal is the standard theme: it sets every variable, and every other
  theme inherits it and overrides only what it changes. A variable added for one theme gets a Teal value too. A new
  theme is added to `themes` in `admin/src/Theme/theme.ts` and to `index.css` together.
- Values shared by the site and the API have one owner and a mirror that names it: the base fish and edit rules
  (`Modules/Fishing/fish.ts` ↔ `BaseFishCatalog`, `FishEditRules`), the sign-in answer and its roles
  (`Login/session.ts` ↔ `AdminToken`, `AdminRoles`). Change both together.
- A new setting the API reads goes in [docs/deploy-settings.md](docs/deploy-settings.md) too.

## Writing documentation

Read this before changing the README, `docs/` or any other Markdown. How-to guides go in `docs/`, linked from the
README.

- **Commands copy and paste as they are.** No comments inside a command block (`# …`, `// …`, `REM …`): explain the
  command in the sentence before or after it. A comment pasted into CMD becomes part of the command.
- One command per line, run from the repository root unless the text says otherwise.
- Say in the text what to replace, e.g. "with your hash in place of `<hash>`, keeping the quotes".
- Say what success looks like (the line it prints, the page that opens) and what the common failure means.

**Never `git add`, `git commit` or `git push`.** Alberto reviews and commits everything himself. Leave finished work
in the working tree and say what changed.

**Review every finished feature.** Once a feature is built and tested, ask whether to start a new session to review it.
On a yes, start it fresh, with none of the feature's conversation, in the same checkout so it sees the uncommitted
changes, and give it only `/CodeReviewForRules`. It reviews the code against the rules without knowing how it was made.
Ask once per feature, not after every small fix.
