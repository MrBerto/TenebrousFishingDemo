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

*2026-12-12.* Every colour, font and themed image is a variable in `admin/src/index.css`. Teal sets every variable,
on `:root`. Every other theme inherits Teal's light values and overrides what it changes. Only Teal follows the
system's dark mode, so other themes always start from the light values.

- **Why:** a new theme is a short list of overrides and can't leave a variable unset. A component never names a
  colour, so a theme change never touches a component.

## Tests

### One database or factory per test class that uses up a limit

*2026-12-13.* `RateLimitTests` and `CustomFishLimitTests` each get their own `FishApiFactory`, and so their own
PostgreSQL.

- **Why:** the test server's requests all come from one address, so they share one rate-limit window. A class that
  uses up the sign-in limit would stop every other class in the same factory from signing in. Filling the list with
  custom fish would likewise break other tests' adds.
- **Rule that follows:** `FishApiFactory.SignedInClient` signs in once and reuses the token, and tests that share a
  factory give each custom fish a unique name (`UniqueName`).
