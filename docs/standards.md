# Coding standards

How code is written in this repo, on the API and the admin site. [CLAUDE.md](../CLAUDE.md) holds the short form of
every rule. This page gives the longer form and the reasons. When the two disagree, fix whichever is wrong. Don't
keep two versions of a rule.

Design decisions, meaning why the code is shaped the way it is, go in [design-decisions.md](design-decisions.md).
`/CodeReviewForRules` checks changes against this page and CLAUDE.md.

## What the build checks

Where a rule can be checked by a tool, it is. A person reviewing then only has to judge what no tool can.

- [`.editorconfig`](../.editorconfig) sets the C# naming and style rules. `Directory.Build.props` turns on
  `EnforceCodeStyleInBuild` and `TreatWarningsAsErrors`, so `dotnet build` fails on a break. It covers file-scoped
  namespaces (block-scoped in Contracts), no `this.`, explicit access modifiers, `readonly` where possible, no unused
  private members or usings, and the naming rules below.
- `GenerateDocumentationFile` is on for every project, so a `<see cref>` that names something missing fails the build.
  Contracts must also document every public member (CS1591). Unity reads those docs with no other context.
- `npm run lint` (oxlint) and `npm run build` (`tsc -b`, strict) in `admin/` check the TypeScript, the tests'
  included. `npm test` (Vitest) runs the site's tests. CI runs all three.

To see a style rule's own page, follow the link in the build error, such as `IDE1006`.

## Naming

Names carry the intent. If a comment explains *what* something is, the name is wrong.

- C#: `PascalCase` for types, members and constants. `camelCase` for locals and parameters. `_camelCase` for private
  fields, static ones included. Interfaces start with `I`.
  - Microsoft's own style writes private static fields as `s_name`. This repo uses `_name` for those too, so it reads
    the same as the TenebrousLands game repo. That is a deliberate choice.
- TypeScript: `camelCase` for values and functions, `PascalCase` for components, types and constant objects that mirror
  a C# class (`FishTint`, `FishCategory`).
- A name says what kind of thing it holds. A bare domain noun is only for that domain object: `fish` is a `Fish`. A
  service, collection or helper says what it is: `fishRepository`, `fishRoutes`, `customFish` for a list.
- Single letters only for a short lambda's parameter (`f => f.IsCustom`).
- JSON field names follow the contract (`FishList.fish`), whatever the rule above says.
- Async methods end in `Async`.
- US spelling, in names, comments, messages and Markdown alike: `color`, `behavior`, `center`, `gray`, `canceled`,
  `judgment`, `license`. The frameworks spell `Color` and `color:` that way, so one spelling keeps a search for
  `color` finding everything, and most readers of this public repo read US English. A name defined outside the repo
  keeps its own spelling (`aria-labelledby`).

## Comments

**The code shows how it works. A document tells why.** A reader should be able to follow a method from its name,
signature and body. Wanting to write a comment means a name, a type or a test is missing.

1. **Try these first, in order:** rename it, extract a named method or hook, extract a named type or constant, write a
   test that states the rule. Only then write a comment.
2. **When a comment stays, it is a doc comment on a member:** `///` in C#, `/** */` in TypeScript. It shows in
   tooltips and moves with the member. A comment floating inside a body does neither.
   - `<summary>` says what the member is. `<remarks>` gives a constraint the caller can't see. `<inheritdoc cref>`
     when a member means the same as another one (`NewCustomFish.Tint` is `Fish.Tint`).
   - One or two sentences. Never repeat the member's name, and never repeat a value the code already holds: write
     `<see cref="AdminSignIn.SignInsPerMinute"/>`, not "5 a minute".
   - One doc comment per member. A `</summary>` followed directly by another `<summary>` means a member was moved or
     deleted and left its comment behind.
3. **A story inside a body is a defect.** If it explains *what*, fix the name. If it explains *why*, move it:
   - into a test named for the rule, which fails when someone breaks it (`A_fish_deleted_by_someone_else_during_an_edit_is_404`);
   - into [design-decisions.md](design-decisions.md), with the reason, the date and what would make us revisit it;
   - and, only when the constraint is invisible where the member is used, leave one `<remarks>` line that points at
     the entry.
4. **A reason names what it depends on.** "Mirrors `BaseFishCatalog.cs`" can be found from both files. "The test server
   has no remote address" names nothing, and stops being true without anyone noticing. Better still, where it is cheap,
   assert the fact in a test.
5. **Stylesheets** follow the same rule. A `/* */` block stays where it explains art measurements or a theme choice
   the variables can't name. It never restates a rule from this page.

## Size

Line counts are a reason to look again, not a ban. Crossing one means "look for the missing function, component or
type". The answer can be "this is one thing", but then write that down.

| Unit | Look again at |
| --- | --- |
| Function or method | 60 lines |
| React component | 200 lines |
| C# type (one file) | 400 lines |

Test files are lists of independent tests and are exempt. A test method is not: a long one wants a shared
helper.

## Nothing fails silently

- No empty `catch`, and no `catch` that only logs and carries on as if nothing happened.
- Except reading or saving a display preference (theme, view) in `localStorage`: that falls back to the default and
  warns in the console, since the page works either way. `savedChoice.ts` does it for every such preference; why
  storage can fail is in [design-decisions.md](design-decisions.md), "Display preferences fall back when storage fails".
- The API logs every failed request and answers with `ProblemDetails`, without internal details.
- The site shows every failed request as a message the user can act on. A 401 signs the user out.
- A dependency that must be present fails loudly: no `?.` that quietly does nothing.
- A logger is named for the code that writes the line: `ILogger<ThatClass>`, or for a static endpoints class
  `loggerFactory.CreateLogger(typeof(FishAdminEndpoints))`.

## Values the site and the API share

Each one has one owner, and the copy names the owner:

| Value | Owner | Copy |
| --- | --- | --- |
| Base fish and their size limits | `BaseFishCatalog.cs` | `admin/src/Modules/Fishing/fish.ts` |
| Edit rules and limits | `FishEditRules.cs` | `fish.ts` |
| Roles and the sign-in answer | `AdminRoles.cs`, `AdminToken` | `admin/src/Login/session.ts` |
| The JSON of `GET /fish` | `contracts/fish-list.sample.json` | the Contracts classes and `fish.ts` |

Change the owner and the copy in the same change.

## Modules and the database

- A module is a folder on every side: `admin/src/Modules/<Module>/`, `Api/<Module>/`, `Data/<Module>/`, and
  `Contracts/<Module>/` when the game needs it. A module never imports from another. Shared code lives in
  `admin/src/Login`, `CustomControls`, `Theme`, the files at the top of `admin/src` (such as `http.ts`) and
  `Api/Admin`. A hook or helper with nothing module-specific in it goes there even while only one module uses it.
- The API reaches the database only through a module's repository interface, such as `IFishRepository`. Records and
  `DbSet`s are `internal` to Data, and a repository speaks the Contracts classes. CLAUDE.md lists what the API may not
  name.
- Contracts targets .NET Standard 2.1 and C# 9 with no dependencies, so Unity compiles it. That rules out file-scoped
  namespaces, `required`, primary constructors on classes, collection expressions and nullable
  annotations there.

## Admin site

- Strict TypeScript. No `any`, and no `as` on outside data where a type guard can check it.
- Every API call goes through `http.ts`.
- A question to the user uses `CustomControls/useConfirm`, never `window.confirm`, so it takes the theme.
- A form that can hold unsaved changes reports them, and its page passes them on through `onUnsavedChange` (with
  `useUnsavedForms` for several forms), so the site asks before signing out, leaving the module or closing the tab.
- Colors, fonts and themed images come only from the variables in `admin/src/index.css`. Teal sets every variable;
  other themes override only what they change. A new theme goes in `Theme/theme.ts` and `index.css` together.
- Every input has a label, its problems are tied to it with `aria-describedby`, buttons have a `type`, and nothing
  works by color alone. A dialog is named by its heading (`aria-labelledby`) and described by its message
  (`aria-describedby`).
- It works at phone width.

## Tests

- **Two layers for the API.** `Api.Tests` runs the real API against PostgreSQL in Docker. `Api.UnitTests` runs it with
  `FakeFishRepository`, for what a database can't be made to do on cue. A new endpoint gets tests in both.
- **A fake stores what the real one stores:** names normalized, tints upper-cased, the version moving forward. What
  only PostgreSQL does, such as the unique name index, is tested against PostgreSQL.
- **Names are sentences about behavior:** `A_guest_cannot_edit_a_fish`, `Only_the_carp_may_grow_beyond_one_and_a_half_times_normal`.
  Microsoft's guide suggests `Method_Scenario_Expected`. This repo tests behavior seen from outside, so a sentence
  reads better and survives renames.
- **A fixed bug gets a named test** rather than a comment.
- **The admin site's tests** use Vitest and React Testing Library in jsdom, a simulated page. A test file sits beside
  the code it tests as `<name>.test.ts` or `<name>.test.tsx`. Its `it(...)` names are sentences too: `it('keeps the
  card and its change when the user cancels')`. A test finds things the way a user does, by role, label and text. It
  checks a CSS class only where the class itself changes what the user sees, such as the grid's narrow layout. It
  fakes a module's API file (`vi.mock('./fishApi.ts')`) rather than the network. What jsdom lacks is faked in
  `admin/src/test/`: `fakeDialog.ts` (`showModal`, `close`, Escape) and `fakeScreen.ts` (a screen width for
  `useMediaQuery`), beside shared helpers such as `dialogs.ts`. A module's own test helpers and sample data live in
  its folder (`Modules/Fishing/test/`); the fishing sample is `contracts/fish-list.sample.json` itself, typed as
  `FishList`, so the build fails if `fish.ts` drifts from the contract.
- **Running the site's tests:** `npm test` in `admin/`. The "Tests" paragraph of the [README](../README.md) says what
  success and a common failure look like.
