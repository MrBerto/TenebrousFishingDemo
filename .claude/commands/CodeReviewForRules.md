---
description: Review uncommitted changes (or a range/paths) against this repo's rules in CLAUDE.md
argument-hint: "[all | <git-range> | <path>...] [--fix]"
---

Review code against this repo's own written rules, and clean it up so it keeps scaling as features are added. This
looks for rule breaks, missing abstractions, improvements the rules do not spell out yet (step 4), and rules that
no longer match the code. For a hunt for correctness bugs, use `/code-review` as well.

**The rules live in [CLAUDE.md](../../CLAUDE.md) and, in full with their reasons, in
[docs/standards.md](../../docs/standards.md).** Read both first, every run. The checklist in step 3 adds what the
stack needs on top. If this command disagrees with them, they win: they are the living documents, and a convention
agreed in a review belongs there, not in this command. Why the code is shaped as it is lives in
[docs/design-decisions.md](../../docs/design-decisions.md); a change that contradicts an entry there is a finding.

## 1. Resolve the scope

`$ARGUMENTS` controls what gets reviewed:

- **empty (default): the work not committed yet.** Everything in the working tree that differs from `HEAD`: staged,
  unstaged and untracked files (`git status --short`, `git diff HEAD`, and each untracked file in full).
- **`all`**: the entire repository.
- **a git range** (`abc123..HEAD`, `main..`): exactly that range.
- **paths**: those files or directories in full.
- **`--fix`** may be combined with any of the above; see step 6.

State the resolved scope in one line before reviewing (`Reviewing 9 changed and 4 new files: 7 TypeScript/CSS,
6 C#`), so it is obvious what was and was not covered. Skip `package-lock.json`, EF migration `*.Designer.cs` and
model snapshots, and build output.

## 2. Measure before judging

Ground the review in numbers rather than impressions, scoped to the changed files:

- Line count of each changed file, and its longest functions or methods.
- `cd admin; npm run lint` and `npm run build` when anything under `admin/` changed.
- `dotnet build` when any C# changed, and `dotnet test` when the API, the contracts or the tests changed. The API
  tests need Docker Desktop running; if it is not, say the tests did not run rather than reporting them as passing.
  The build already enforces `.editorconfig` (naming, namespaces, unused members and usings) and the Contracts' XML
  docs; a change to `.editorconfig` or `Directory.Build.props` that turns a rule off is a finding.
- Grep the changed files for the mechanical rules: `any` and `as unknown as` in TypeScript, `catch` blocks that do
  nothing or only `console.log`, `localStorage` holding a token, hard-coded URLs or keys, colors written as literals
  outside the theme files, `//` or `/* */` comments inside a method, function or component body, empty C# `catch`,
  `?.` on a dependency that must be present.

Say in the report which checks were mechanical and which were judgment.

## 3. Checklist

**Both sides**
- Names carry the intent; a comment that explains *what* means the name is wrong. A comment that explains *why*
  inside a body is a **should**: its content moves to a named test and `docs/design-decisions.md` (see "Comments" in
  `docs/standards.md`). A doc comment that repeats a value the code holds (a limit, a size, a count) is a **should**:
  point at the constant with `<see cref>` or name it instead.
- Nothing fails silently: every failed request is logged on the API and shown to the user on the site.
- No secret, password, key or connection string in the repo beyond the labeled local development values.
- Size is a review trigger, with the limits in "Size" in `docs/standards.md`. Crossing one is a question about the
  missing abstraction, not a verdict.
- One copy of each rule: the site's checks in `admin/src/Modules/Fishing/fish.ts` must match `FishEditRules` in the
  contracts, and `Role` and `Session` in `admin/src/Login/session.ts` must match `AdminRoles` and `AdminToken`. A
  value changed on one side and not the other is a **must**.
- Modules stay apart: a module's code lives in its own folder on each side (see CLAUDE.md) and never imports from
  another module. Database code is in the Data project, never in the API.
- The API uses the database only through a repository interface (`IFishRepository`). In `src/*.Api`, any of these
  outside `Api/Database/DatabaseSetup.cs` is a **must**: `ManagementDb` as a parameter or field, a `DbSet`, a query on
  one (`db.Fish.Where(...)`, `FindAsync`, `AnyAsync`, `CountAsync`, `ToListAsync`, `Add`, `Remove`), `SaveChanges`,
  `Database.`, or `using Microsoft.EntityFrameworkCore`. The `DbSet`s are internal, so no query is possible without
  naming `ManagementDb`; the mechanical check is
  `rg -n --glob "*.cs" --glob "!**/Database/DatabaseSetup.cs" "ManagementDb|DbContext|DbSet|SaveChanges|Microsoft\.EntityFrameworkCore|\.Database\." src/TenebrousLands.Management.Api`
  and it must print nothing. In Data, records and `DbSet`s stay `internal`, and a repository returns Contracts
  classes, never a record.
- A new setting the API reads is listed in `docs/deploy-settings.md`.

**Admin site (React + TypeScript)**
- Strict types; no `any`. Types for a module's API data come from one place in its folder (`Modules/Fishing/fish.ts`)
  and match `contracts/`.
- Every API call goes through `http.ts`, from `Login/session.ts` or a module's own endpoints file (`fishApi.ts`). Its
  errors reach the screen as a message the user can act on, and a 401 signs the user out.
- Components do one job. State lives in the lowest component that needs it; a prop passed through two components
  unchanged is a sign it belongs higher or in context.
- Colors, fonts and themed images come from the theme variables in `index.css`; a themed image is a variable, never
  a `url()` in a component rule. Teal sets every variable, other themes override only what they change, and a theme
  is listed in both `Theme/theme.ts` and `index.css`.
- Every theme still reads well: Teal light, Teal dark (it follows the system's dark mode), Medieval and any added.
  Check contrast (4.5:1 for body text) for text on the new surfaces, including text on the page background itself.
- Accessible: every input has a label holding only that input, its error messages are tied to it with
  `aria-describedby` (not placed inside the label), buttons have a `type`, an `aria-label` sits only on an element
  with a role, a dialog is named by its heading (`aria-labelledby`) and described by its message
  (`aria-describedby`), focus is visible, and nothing works by color alone.
- Works at phone width; the site is shown live, sometimes from a phone.

**API and contracts (C#)**
- Contracts stay .NET Standard 2.1 / C# 9 with no dependencies, so Unity can compile them.
- A change to the JSON of `GET /fish` updates `contracts/fish-list.sample.json` on purpose, and the game's plan in
  the TenebrousLands repo needs to hear about it: say so in the report.
- New endpoints say who may call them, validate input with `ProblemDetails`, and have tests in both
  `tests/TenebrousLands.Management.Api.Tests` (against PostgreSQL) and `tests/TenebrousLands.Management.Api.UnitTests`
  (against the module's fake repository: who may call it, what reaches the repository, and the repository's failures).
  A new repository method gets a matching method on the fake.
- A fake repository stores what the real one stores: names normalized, tints upper-cased, the list's version moving
  forward on every change. What only PostgreSQL does (the unique name index, the version-row lock) is tested in
  `Api.Tests`, never assumed in the fake. A fake that skips the rules or the version, such as a public method that
  puts a fish in directly, is a **should**.
- `_privateField` and `PascalCase`; `///` XML doc where a comment stays.
- Names say what they hold (CLAUDE.md), on both sides. A **should** for each variable, parameter, field or property
  named with a bare domain noun (`fish`, `list`) that holds something else, such as a repository, route group, client,
  record or collection; say what to call it instead (`fishRepository`, `fishRoutes`). Judgment check: read each new
  or changed declaration's type against its name.
- US spelling (CLAUDE.md) in names, comments, messages and Markdown. A **nit** for each British spelling (`colour`,
  `behaviour`, `centre`, `grey`, `cancelled`, `judgement`, `licence`), except a name defined outside the repo
  (`aria-labelledby`).

**Docs** (when Markdown changed): follow "Writing documentation" in CLAUDE.md.

## 4. Look for improvements

The checklist only holds what was agreed so far. After it, read the scope again as the person who will use it and
the person who will change it next, and ask:

- **What does the user see when this fails?** Follow each failure to the screen: a server error, an answer in an
  unexpected shape, an empty error list, a body that is not JSON, the network or the API being down. A path that
  ends showing nothing, or showing the browser's or a library's own wording ("Failed to fetch", a JSON parse error),
  is a finding. A failure that only happens when something is badly broken may stop at a clear message; it needs
  no retry or recovery UI, since a reload is enough.
- **Edge values in the UI**: an empty or half-typed number input (`NaN`), the longest name, the smallest and largest
  allowed value, phone width. Nothing draws `NaN` or breaks the layout.
- **Assistive technology**: what a screen reader announces for each control, error and image, not only whether the
  attributes exist.
- **Casts and guards**: an `as` on outside data (an API answer, storage, an event's value) where a type guard that
  already exists could check it.
- **Duplication across the two sides**: a value written in both the site and the API (a role, a limit, a field name)
  with nothing saying which one owns it.
- **Docs and comments that drifted**: a comment, README line or doc that no longer matches the code, such as a
  renamed theme or a rule that now covers more.
- **Rules that do not match the code**: a CLAUDE.md rule the code does not follow everywhere. Decide which is right.
  Propose a change to the code, or a new wording for the rule, never both silently.
- **Gaps in the rules**: a convention the scope follows, or should follow, that nothing written down asks for. Propose
  the line to add to CLAUDE.md or to this checklist.
- **Settings and limits nobody checks**: a setting the README says to set that no config or doc for deploying lists,
  or a limit (rate limit, size, lifetime) that no test pins down.

Report each as a **should** or **could**, with the fix. Suggestions for the rules themselves go in their own section
of the report (step 5); do not change CLAUDE.md or this command unless asked.

## 5. Report

- **Only report on what the scope changed.** A problem in a file merely touched goes once under "pre-existing",
  unless the change made it materially worse.
- **Every finding carries a concrete fix**, sized honestly.
- **Do not invent findings to fill the report.** If the changes are clean, say so plainly and stop.

Two groups, each most severe first: **Rule breaks** (steps 2 and 3), then **Improvements** (step 4).

```
[must|should|could] <rule or topic> — <file>:<line>
  What: one sentence.
  Why it matters: one sentence.
  Fix: the specific change.
```

Then **Rule changes**: each proposed addition or rewording for CLAUDE.md or this checklist, with the exact text and
the finding that prompted it. Close with **Pre-existing issues in files this change touched** (listed, not fixed)
and **Checks that did not run** (and why).

## 6. Fixing

**Do not apply fixes unless `--fix` was passed**, or the user asks after reading the report.

When fixing: apply **must** findings; ask before **should** findings that change an API shape, the contracts or the
file layout. Keep the change behavior-preserving, rerun the checks from step 2, and do not restyle code the scope
did not touch. Never stage or commit.
