# The fish list contract

`GET /fish` returns the JSON in [fish-list.sample.json](fish-list.sample.json). It is the only thing the game and the
backend agree on, so both sides have a test that reads this sample.

| Field | Meaning |
| --- | --- |
| `version` | the newest `updatedAt` in the list; also sent as the ETag |
| `id` | the game's species id (`fish1`..`fish9`); only the five lake fish are listed |
| `name` | display name; the admin site shows it but can't change it |
| `tint` | `#RRGGBB` multiplied onto the fish's texture; `#FFFFFF` means no tint |
| `minSize`, `maxSize` | a scale on the fish model, relative to its normal size (`1.0`). Each caught fish rolls a size in this range. Allowed: `0.25` to `4.0`, and `minSize` ≤ `maxSize`. |
| `updatedAt` | when this fish was last edited (UTC) |

The game ships with this same list built in, and saves the last list it received, so it still has fish with no network.
