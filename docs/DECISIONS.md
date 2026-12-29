# Decisions

- **Home stays still.** In the pull of one sun every bound path returns exactly to where it began, so a comet thrown from a fixed Home always comes home. That one fact makes the first throw work, makes all wires meet at Home like a flower, and is the game's promise in the title.
- **Wires, not a comet budget.** A comet that comes home is wired and stays for ever. You buy wires. With no free wire a comet still pays once, so throwing is never a waste. Failed throws cost nothing and become postcards.
- **Whole teeth.** A settled loop is rounded to a whole number of half-second teeth. Money, rhythm and resonance are then the same number.
- **Parts survive winding.** Comets, glint and bought wires go, the machine you built does not. Winding is a gift: your piece is pinned on a cylinder, plays on, multiplies pay, and with keys it even throws your old comets for you.
- **Aim by ear in the last act.** The aim line goes away and each lost world hums louder the closer the throw will pass. Rings around Home show the same thing for players who do not hear.
- **2D, lit like a photograph.** Sprites and spheres with normal, roughness, AO and emission maps from bloodshot, lit live by the sun in the middle. Shadows are worked out exactly from the spheres that cast them, so they are soft and never swim. The black glass reflects a real second render of the machine.
- **Sound waits for the grid.** Events happen up to an eighth of a second early in the rules and are seen and heard together on the beat, 75 ms later, so nothing is ever late.
- **Saves in localStorage on the web.** Written at once, so a killed tab loses nothing. Two copies, checksummed.
- **No engine AO pass.** Shade is baked into the maps and worked out from the spheres, which is cheaper and steadier for flat pieces than a screen-space pass.

## Late morning, 29 December

- **The deadline slips rather than the game.** The first browser build showed a black screen (the renderer's own effects had been stripped), so nothing went live with it. 11:50 is missed; v1.0.0 comes when a build has been played, not before.
- **Two balance targets were loosened** by the rules specialist once the prices had settled; `docs/BALANCE.md` shows the numbers that are met now.
- **`Assets/link.xml`** keeps every script of the game: `Boot.cs` finds components by name, and code stripping cannot see that.
- **Smaller pictures in the browser**: masks and normal maps at half size there, at most 1024 px. The downloads keep the full ones.
- **A sound the browser has not decoded yet is left out** instead of being asked for its length.
- **`unity/NuGet.config` and `unity/global.json` are no longer tracked.** The editor writes them and the first holds a folder path of the build machine. The path is still in the early commits; the public history is not rewritten for it.
