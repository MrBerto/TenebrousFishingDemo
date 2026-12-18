# The fish pictures on the admin site

Each fish card on the admin site shows a picture of its base fish, tinted the way the game will tint it, at the fish's
smallest and largest size. There is one picture per base fish, in `admin/public/fish/`, named by its base id:
`fish1.png`, `fish2.png`, `fish3.png`, `fish8.png` and `fish9.png`.

The pictures in the repository now are gray placeholders, each marked "placeholder". The real ones are renders of
the in-game models, made in the Tenebrous Lands Unity project. Never use the art pack's own source images: their
license does not allow publishing them.

## What a picture must be

- **A PNG with a transparent background.** The site tints only the fish and leaves the background clear.
- **Untinted, and light.** The site multiplies the tint into every pixel, as the game's shader does: white stays the
  tint, black stays black. A picture rendered with no tint therefore previews any tint truthfully.
- **The same size and the same camera for every fish.** Render all five at the same image size (512 × 256 is a good
  size), with the same orthographic camera size and the model at its normal scale (`1.0`). The site draws every
  picture on one scale, so a fish that is longer in the game must be longer in its picture. The largest size any fish
  may have (the carp's 3.0) fills the card's width.
- **Side on, facing left**, so the cards line up.

## Replacing the placeholders

Copy each render over its placeholder, keeping the file name, for example the carp render to
`admin/public/fish/fish9.png`. Nothing else changes: the site loads `/fish/<baseId>.png` for each base fish.

To check, run the admin site (see [Run it locally](../README.md#run-it-locally)) and open http://localhost:5173. Each
card shows its fish twice; set a tint and the fish takes it while the background stays clear. When a picture is
missing, the card says "No picture of the … yet", and the browser's console names the file it could not load.

## Adding a base fish

A new base fish needs a picture with its id as the name, next to the others, as well as its entry in
`BaseFishCatalog.cs` and `admin/src/fish.ts`.
