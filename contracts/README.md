# The fish list contract

`GET /fish` returns the JSON in [fish-list.sample.json](fish-list.sample.json). It is the only thing the game and the
backend agree on, so both sides have a test that reads this sample.

```json
{
  "version": "2026-12-12T18:05:00Z",
  "fish": [
    { "id": "fish3", "name": "Sea Trout", "baseId": "fish3", "isCustom": false, "categories": ["lakesAndRivers", "sea"],
      "tint": "#FFFFFF", "minSize": 1.0, "maxSize": 1.0, "updatedAt": "2026-11-17T00:00:00Z" },
    { "id": "custom-3f9a1c2e", "name": "Golden Carp", "baseId": "fish9", "isCustom": true, "categories": ["lakesAndRivers"],
      "tint": "#FFC040", "minSize": 2.0, "maxSize": 3.0, "updatedAt": "2026-12-12T18:05:00Z" }
  ]
}
```

| Field | Meaning |
| --- | --- |
| `version` | when the list last changed: a fish added, edited or deleted. Never moves back; also sent as the ETag. At least the newest `updatedAt`. |
| `id` | stable id. A default fish has its species id (`fish1`, `fish2`, `fish3`, `fish8`, `fish9`); a custom fish has one the API made, `custom-` and 8 hex digits |
| `name` | display name. A default fish keeps its species name; a custom fish has the name the admin gave it (1 to 40 characters, unique without regard to case) |
| `baseId` | the base fish: which model the game draws, and whose size limits apply. A default fish is its own base. |
| `isCustom` | `false` for the default fish of each species, `true` for one the admin added |
| `categories` | where the fish is caught: `lakesAndRivers` (freshwater and anadromous fish) and/or `sea` (saltwater and anadromous fish). The lake scene shows `lakesAndRivers`. |
| `tint` | `#RRGGBB` multiplied onto the fish's texture; `#FFFFFF` means no tint |
| `minSize`, `maxSize` | a scale on the fish model, relative to its normal size (`1.0`). Each caught fish rolls a size in this range. Within the base fish's limits, below, and `minSize` ≤ `maxSize`. |
| `updatedAt` | when this fish was added or last edited (UTC) |

The list holds the default fish first, then the custom ones. There are at most 30 custom fish.

## Base fish and their size limits

These live in code, not in the JSON: `BaseFishCatalog` in [src/TenebrousLands.Management.Contracts/Fishing](../src/TenebrousLands.Management.Contracts/Fishing/),
which the game compiles, mirrored in the admin site's `admin/src/Modules/Fishing/fish.ts`.

| `baseId` | Name | Water | Size limits |
| --- | --- | --- | --- |
| `fish1` | Chub | freshwater | 0.5 to 1.5 |
| `fish2` | Rainbow Trout | freshwater | 0.5 to 1.5 |
| `fish3` | Sea Trout | anadromous | 0.5 to 1.5 |
| `fish8` | Northern Pike | freshwater | 0.5 to 1.5 |
| `fish9` | Common Carp | freshwater | 0.5 to 3.0 |

The game ships with the default fish built in (`FishDefaults`), and saves the last list it received, so it still
has fish with no network. It checks every fish it loads with `FishEditRules.IsAcceptable`, which also refuses a fish
whose `baseId` it has no model for.
