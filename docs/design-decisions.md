# Design decisions

Why the code is shaped the way it is. The README's "Design choices and trade-offs" gives the short public version.
This page holds the reasons in full, so the code doesn't have to.

Each entry gives the decision, why, and what would make us revisit it. Add an entry when a choice is not obvious from
the code, or when a comment would otherwise have to explain it ([standards.md](standards.md#comments)). Code that
depends on an entry may point at it in one `<remarks>` line.

## Fishing

### The list's version is a row of its own

*2026-12-12.* `FishList.Version` is kept in `fish_list_version` (`FishListVersionRecord`), not worked out from the
fish.

- **Why:** a deleted fish leaves no `UpdatedAt` behind. A version taken from the newest `UpdatedAt` moves *back*
  when the most recently changed fish is deleted. It can land on a version a game already holds for a list that still
  had that fish, and the game then gets `304` and keeps the deleted fish.
- **How:** `FishRepository.ChangeListAsync` moves the row forward in the same transaction as each add, edit and
  delete, to `GREATEST(now, version + 1 µs)`. The `UPDATE` locks the row until the change commits, so two changes at
  once get two different versions, each later than the last, even when the clock reads the same for both.
- **Pinned by:** `Deleting_the_newest_fish_still_moves_the_version_forward`, `The_sample_version_is_utc_and_no_older_than_any_fish`.
- **Revisit:** if the list grows past what one row lock can serialize. It won't, at 30 custom fish.

### The version is read before the fish

*2026-12-13.* `FishRepository.LoadListAsync` reads the version first, then the fish, with no transaction around them.

- **Why:** a change can land between the two reads. In this order it pairs *newer* fish with the *older* version, and
  the game downloads once more on its next Refresh. In the other order it could pair *older* fish with the *newer*
  version: the game would store old fish under the new ETag and get `304 Not Modified` until the next change.
- **Pinned by:** nothing. The race needs a change to land between two queries, which a test can't time reliably.
- **Revisit:** if `LoadListAsync` gets a snapshot transaction, the order stops mattering.

### Only lake fish are shown, but sea fish are in the data

*2026-12-12.* Each base fish has a `FishWater`, and `GET /fish` lists each fish's categories. The lake scene and the
site show `lakesAndRivers` only (`shownCategory` in `FishingModule.tsx`).

- **Why:** a sea scene then needs no change to the contract.
- **Pinned by:** `Every_base_fish_is_caught_in_lakes_and_rivers_for_now`, `Sea_trout_is_the_one_lake_fish_also_in_the_sea`.

### Deleting a fish leaves the site's copy of the version alone

*2026-12-12.* `DELETE /admin/fish/{id}` answers `204` with no body, so the site doesn't learn the new version. After
an add or an edit the site takes the version from the saved fish's `updatedAt`; after a delete it keeps the old one
(`remove` in `FishingModule.tsx`).

- **Why:** the site never shows or sends the version; only the game uses it, as an ETag. A stale copy costs nothing.
- **Revisit:** if the site starts sending the version back, for example as `If-Match` to catch two editors at once.
  Then a delete must answer with the new version.

### The grid view keeps its side-panel column on a wide screen

*2026-12-17.* In the fishing page's grid view, the column for the chosen fish's card is always there on a wide screen,
showing "No fish chosen" until a fish is picked. On a narrow screen (`narrowScreen` in `FishGrid.tsx`, 800 px) the
open card takes the grid's place instead, and the grid comes back once the card is saved, added or closed.

- **Why:** a column that appeared only when a fish was chosen made the grid narrower on the first click, so the rows
  moved under the pointer. On a phone there is no room for both, and a card below a long grid is out of sight.
- **Revisit:** if the side panel needs to grow wider than its fixed 340 px, or the grid gets more columns than fit
  beside it.

## Admin site

### Roles live in the signed token

*2026-12-12.* The role (`editor` or `guest`) is a claim in the signed bearer token (`AdminRoles`), and every admin
endpoint has a policy for it.

- **Why:** the site can't change a claim in a signed token. Hiding Save, Add and Delete from a guest is only a
  courtesy; a guest who calls them anyway gets `403` (`A_guest_cannot_edit_a_fish` and the tests beside it).
- **Rule that follows:** a guest sees only what `GET /fish` already shows, so nothing private may ever go behind the
  guest role.

### The medieval frame is a 9-slice of the art's own measurements

*2026-12-12.* `frame.png`, which `Theme/medieval/build-frame.ps1` assembles, has 43 px corners. The band is the outer
27 px of each side. The inner 16 px is where the corner knots overhang the box, so the box's surface reaches 16/43 of
the way under the border to meet the band. The ornament, `frame-ornament.png`, is 16 × 27 px and sits in the band.
`GroupBox.css` names these as `--frame-corner`, `--frame-band`, `--frame-overhang` and `--frame-ornament-width`, and
draws every size as a fraction of `--frame-size`, so the whole frame scales together.

- **Why the scale only shrinks:** above 1 the art blurs, so `--frame-scale` is capped at 1. Phones get 0.6.
- **Revisit:** if the art is redrawn: measure it again and change the four variables.

### Themes are variables, and Teal sets them all

*2026-12-12.* Every color, font and themed image is a variable in `admin/src/index.css`. Teal sets every variable,
on `:root`. Every other theme inherits Teal's light values and overrides what it changes. Only Teal follows the
system's dark mode, so other themes always start from the light values.

- **Why:** a new theme is a short list of overrides and can't leave a variable unset. A component never names a
  color, so a theme change never touches a component.

### Display preferences fall back when storage fails

*2026-12-17.* The theme and each module's view are kept in `localStorage` through `savedChoice.ts`. Reading or saving
one is wrapped in a `catch` that falls back to the default (or keeps the choice for this visit only) and warns in the
console. This is the one exception to "no `catch` that only logs and carries on" in docs/standards.md.

- **Why it can fail:** `localStorage` can throw, not only return nothing. Blocking site data or cookies (by the user
  or a browser policy) makes even a read throw a `SecurityError`. A full quota makes a save throw a
  `QuotaExceededError`. Some browsers, older Safari especially, gave private windows a zero quota, so every save threw.
  A page inside another site's iframe can have its storage partitioned or blocked.
- **Why falling back is enough:** nothing is lost but a preference, and the page works the same. Without the `catch`,
  `savedTheme()` in `main.tsx` runs before React starts, so a storage error would leave the whole site blank.
- **Why a failure isn't remembered:** each read or save tries storage again. Most causes can clear while the page is
  open (the user unblocks the site, space frees up), a retry costs one call on a rare user action, and remembering would
  add state that could keep the site from saving after the cause is gone. A warning per failed attempt is acceptable.
- **Revisit:** if a preference starts to matter beyond display (anything the user would miss), it needs a visible
  message instead, or should live on the server.

### Confirmations use the site's own dialog, not window.confirm or a UI library

*2026-12-17.* Asking before a delete or before discarding unsaved changes goes through `CustomControls/useConfirm`,
which shows `ConfirmDialog`: the browser's native `<dialog>` opened with `showModal()`, holding a `GroupBox`.

- **Why:** `window.confirm` can't take the theme. The native dialog already gives a modal with a backdrop, keeps focus
  inside it and closes on Escape, so a library such as Bootstrap would add a dependency and a second set of styles
  that fight the theme variables, for nothing the browser lacks.
- **Revisit:** if the site needs many richer controls (menus, date pickers), weigh a headless library that leaves the
  styling to the theme.

### The sign-in says when the database is waking up

*2026-12-18.* When a sign-in has not answered after `slowSignInDelayMs` (2 seconds), `SignInForm` shows "Please wait
a few more seconds: the systems are getting ready for you." under the button. The message goes away when the sign-in
answers or fails.

- **Why:** the deployed database is Neon's free PostgreSQL, which suspends when idle. The first request after a quiet
  spell, usually the first sign-in of the day, waits 10 to 20 seconds while it starts. Without the message, the
  button only reads "Signing in…" for that long and the site looks stuck.
- **How:** the message is a `role="status"` paragraph that is always in the page and empty until it is needed, so a
  screen reader announces the text when it arrives. A live region added together with its text is often not
  announced. While empty it is positioned absolutely, so it adds no gap under the button.
- **Pinned by:** the three tests in `SignInForm.test.tsx`.
- **Revisit:** if the database moves to a plan that doesn't sleep, the message can go.

## Tests

### One database or factory per test class that uses up a limit

*2026-12-13.* `RateLimitTests` and `CustomFishLimitTests` each get their own `FishApiFactory`, and so their own
PostgreSQL.

- **Why:** the test server's requests all come from one address, so they share one rate-limit window. A class that
  uses up the sign-in limit would stop every other class in the same factory from signing in. Filling the list with
  custom fish would likewise break other tests' adds.
- **Rule that follows:** `FishApiFactory.SignedInClient` signs in once and reuses the token, and tests that share a
  factory give each custom fish a unique name (`UniqueName`).
