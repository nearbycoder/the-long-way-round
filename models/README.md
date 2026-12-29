# The workshop: how the machine is made

Every brass part of the game is modelled in [Bloodshot](https://github.com/anomalyco/bloodshot)'s language, Blood, in `models/machine/*.blood`, and turned into sprite maps by a small tool.

    models/build.sh machine                 all of them (BLOODSHOT=<checkout> to use your own, else build/bloodshot is cloned)
    models/build.sh machine gear_a hub      a few of them
    OUT=/some/folder models/build.sh ...    somewhere other than unity/Assets/Resources/art

1. **Mesh.** `kit.blood` has the bench: `teeth` (cycloidal watch teeth), `crossings` (spokes), `plate` (cut and chamfered), `turned` (lathe), `bead`, `wire`, `band`, `numeral`, `hours`, `ticks`, `wave`, `scroll`, `Model.screw`, `Model.jewel`. Parts lie flat: x right, y up the picture, z to the eye, one unit is half the picture. `Model.fine(how, face, edge, mesh)` gives flat faces one finish and chamfers another. `write_model` writes `<name>.lwm`.
2. **Maps.** `tools/maps/maps.c` (C, OpenMP, zlib) looks at the mesh from straight above with 4x4 samples a pixel and writes three PNGs:
   - `<name>_a` albedo, straight alpha, colours padded past the edge. sRGB. For metal this is the reflectance colour; nothing is lit.
   - `<name>_n` normal, x right, y up, z to the viewer, 0.5 centred. Linear, no DXT5nm swizzle in the file.
   - `<name>_m` R roughness, G occlusion, B metal, **A emission mask (not transparency: import it without "alpha is transparency")**. Linear.
   Occlusion is ray marched over the height field. Brushing, perlage, engine turning, hairline scratches, wear on proud edges, tarnish in corners, crackle in enamel and engraving are made in texture space so they stay sharp.
3. **Finish** is a word per part: `brass brass_line brass_sun brass_perl brass_polish brass_dark gold gold_line steel steel_line blued blued_line copper enamel_blue enamel_night enamel_cream enamel_red enamel_green enamel_teal enamel_white ruby window ember black stone leather wood paper felt soot`. Direction: `circ:x,y`, `lin:degrees`, `sun:x,y`, `cyl:degrees`, `guil:waves,swings`, `flat`. Anything called `engrave*` (`engrave engrave_black engrave_blue engrave_gold engrave_red`) is cut into whatever lies under it.
4. **Proof.** `build/machine/lit/<name>.png` puts the written maps back together under a lamp at the left, a lamp at the right, and in a studio. Light from the left must light the slopes that face left.

## How big things are (half the picture = 1)

| sprite | px | where things are |
| --- | --- | --- |
| gear_a, gear_b, gear_c, gear_d | 1024, 512, 512, 512 | tooth tips at r 0.95. 72, 48, 36, 18 teeth. Pitch circle at 0.9125, 0.8975, 0.885, 0.8325: two wheels mesh when their pitch circles touch and their tooth counts are in the ratio of their radii. A tooth points along +x at rotation 0 of half a tooth |
| ring_teeth | 1024 | 144 teeth, tips at r 0.97, open inside r 0.838 |
| ring_thin | 1024 | r 0.916 to 0.960 |
| arm_long | 1024 | lies along x. Hub pivot (-0.83, 0), far pivot (0.88, 0) |
| arm_short | 512 | hub pivot (-0.78, 0), far pivot (0.84, 0) |
| hub | 1024 | coin edge at r 0.965; enamel sky 0.52 to 0.69; dome inside 0.44 |
| collar | 512 | r 0.50 to 0.78, clamp screw at the right to x 0.95 |
| finial | 512 | base r 0.93 |
| rim_segment | 512 | tiles along x, 8 ticks a tile. y from -0.97 (inside) to 0.97 (outside): bend it round the table with uv |
| screw | 256 | washer r 0.95, head r 0.70 |
| plate_name | 1024 | plate 1.90 x 0.62 across the middle |
| sling_fork | 512 | turns on (0, -0.62), opens towards +y, cord eyes at (-0.60, 0.74) and (0.60, 0.74) |
| sling_cup | 512 | cup r 0.66, cord eyes at (-0.80, 0) and (0.80, 0) |
| home_base | 1024 | coin edge at r 0.965, garden inside 0.744, path leads down from the middle |
| home_house | 512 | cottage, front to the bottom of the picture, windows and lamp in the emission mask. About 0.45 of the width of home_base looks right |
| porch | 1024 | ring r 0.80 to 0.977 |
| key_hole | 512 | hole centred on (0, 0.05) |
| winding_key | 512 | bow at the top, collar at (0, 0), square end at the bottom |
| lens_frame | 1024 | glass goes inside r 0.79; trunnions left and right |
| cylinder | 1024 | drum x -0.80 to 0.80, radius 0.50 in y; note rings every 0.045 from x -0.72 to 0.72 |
| comet_ice | 512 | a lump about r 0.7. From `tools/maps/ice.c`, not from a mesh: a solid cut by planes, and a second ray that walks through the ice and meets milk, bubbles, cracks and dirt. In `_m`, A is how much light comes through |
| shard_a, shard_b, shard_c | 128 | splinters, long, middling and stout; same tool, same meaning of A. They turn on the middle of the picture |
