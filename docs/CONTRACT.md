# Who builds what, and how the pieces meet

Clock: `date` often. v1.0.0 live by 11:50 machine time (CST), 2026-12-29. Everybody commits only their own files (`git add <own paths>; git commit`, retry if the index is locked; never `git add -A`, never stash, never reset). Unity: ONE editor in `unity/` at a time and only the integrator runs it there. Anyone else who needs an editor makes a copy: `cp -a --reflink=auto unity ~/idle8/tlwr-<name>-unity` (own copy, sync your own files in) and runs `PROJ=<copy> tools/unity.sh <Class.Method>`. `tools/unity.sh` uses Vulkan and X displays 171 to 179. Without a URP asset assigned cameras render black.

## Coordinates
- The plane of play is Unity's XY plane at z = 0. 1 unit = 1 rule unit (`K.HomeR` = 10). Camera sits at negative z. **Height above the plane is -z.** The black glass table top is at z = +1.6. Under the glass (z = 5 to 60) is deep space.
- Perspective camera, vertical fov 28, leaning back about 20 degrees from straight down (camera is shifted towards -y and looks at the table), eased per act so that the outermost owned world fits the smaller screen side. `CameraRig` owns it. `CameraRig.I.ScreenToPlane(Vector2 px) -> Vector2 world` and `WorldToScreen`.

## C# (namespaces `LongWay.Core`, `LongWay`)
- `Assets/Scripts/Core/*` (asmdef LongWay.Core, no engine): `Types.cs` is fixed. `Sim` (class) has:
  `GameState S; List<Ev> Events (drained by the game each frame); double Now; static Sim New(ulong seed); static Sim Load(string text) /* throws on nonsense */; string Save(); void Step(double dt);`
  `AimInfo Aim(double angle, double power) /* angle in radians of the THROW, power 0..1 */; int Throw(double angle, double power); double Snap(double angle,double power) /* power after the click wheel */; double ThrowReady /*0..1*/;`
  `List<World> Worlds; V2 WorldPos(int i, double t); V2 CometPos(Comet c, double t); V2 CometVel(Comet c, double t); double PorchRadius; double MaxSpeed;`
  `PartState State(string partId); double Cost(string partId); bool Buy(string partId); bool Has(string partId) /* owned and in use */; void Use(string partId) /* pick this half of a pair */; double WireCost; bool BuyWire(); void LetGo(int cometId); double Glint, PerSecond;`
  `double KeyFill /*0..1*/; bool CanWind; int TurnsIfWound; Cylinder PreviewCylinder(); void Wind(string modeId); bool BuyKey(string id); int KeyCost(id); List<Mode> ModesOpen;`
  `AwayReport Away(double seconds); void TakeAwayGift(int choice); GuestInfo? Guest /* id, pos, vel, radius */; int LostPings(string id), LostNeed(string id); void Ending(); double FreeWires;`
  `static Catalog: Parts, Keys, Modes, Stories, Guests, Letters, Worlds` (lists, full text, in tray order). `Fmt.Num(double)` formats numbers ("1,240", "38.2K", "4.10M", "1.2B", "T", "Qa" ...).
- `Assets/Scripts/Game/Game.cs` (`LongWay.Game`, singleton `Game.I`): owns `Sim`, steps it, autosaves, raises `static event Action<Ev> Game.OnEvent` **at the event's grid time** for visuals (same frame as it should be seen) and `static event Action<Ev,double> Game.OnScheduled` immediately with its dsp time for audio. `Game.I.Sim`, `Game.I.Paused`, `Game.I.TimeScale`, `Game.I.Phase` (Title, Play, Winding, Ending, Credits), `Game.I.SetPhase`, `Game.Opt` (settings: music, sfx, quality 0..3, textSize, reducedMotion, shake, flashes, colourSafe, notation), `Game.I.Aiming` (bool), `Game.I.AimNow` (AimInfo), `Game.I.Hand` (pull vector).
- `Assets/Scripts/Game/ThrowInput.cs`: all pointer, touch, keyboard, pad input for throwing. `CameraRig.cs`: camera, zoom, trauma shake, ending flight.
- `Assets/Scripts/View/Look.cs` (`Look.I`): sets every shader global each frame (list below), quality tier, the twelve technique switches `Look.I.Tech[1..12]`, act palettes, reflection camera, post volume.
- `Assets/Scripts/View/WorldsView.cs` (sun, worlds, home, machine arms and gears), `CometsView.cs` (comets, tails, wires, aim line), `Fx.cs` (particles, rings, popups, gems, shockwaves, guests).
- `Assets/Scripts/UI/*`: `Ui.cs` (`Ui.I`) builds everything in UI Toolkit from code + `Resources/ui/*.uss`; `Hud`, `Drawer`, `WindingUi`, `Menus` (title, settings, graphics lab, controls, postcards, guests, shelf, credits), `Letters` (Winifred's notes). `Ui.I.Blocks(Vector2 screenPx)` tells input a pointer is over UI.
- `Assets/Scripts/Audio/Conductor.cs` (`Conductor.I`): plays everything from `Resources/audio/`. `Conductor.I.Ui(string sfx)`, `Conductor.I.Pull(float power, bool click)`, `Conductor.I.Hum(float[] near, float[] pan)`.

## Shader globals (`Assets/Shaders/Orrery.hlsl` declares them; `Look.cs` sets them)
`_SunPos _SunCol(rgb*intensity) _SunRad`, `_Sun2Pos _Sun2Col _Sun2Rad`, `_Occ[24]` (xyz, radius) + `_OccN` (sphere shadow casters: worlds, home, moon), `_Glass[8]` (xyz, radius) + `_GlassN` (caustic casters: lens, ice worlds, big comets), `_Tint*` act palette, `_T01.._T12` technique switches 0/1, `_ReflTex` planar reflection, `_EnvTex` (studio environment, equirect or octahedral, mips by roughness), `_NoiseTex` (tiling rgba noise), `_CausTex`, `_Dark` 0..1 (Act V), `_Aim`, `_GameTime`.
Functions in `Orrery.hlsl` any shader may use: `half3 OrreryLit(Surf s)` with `struct Surf { float3 pos; half3 n, v, albedo; half rough, metal, ao, sss, rim; half3 sssCol, emit; }`, `half SunShadow(float3 pos, float3 lightPos)` (analytic soft sphere shadows), `half3 Caustics(float3 pos)`, `half3 Fog(half3 c, float3 pos)`, `half3 Env(half3 dir, half rough)`, `Fbm`, `Hash`.
All shaders are hand-written HLSL for URP, WebGL2 safe (no compute, no structured buffers; instancing through `UNITY_INSTANCING_BUFFER` or per-vertex data), with `Shader "LongWay/<Name>"`.

## The twelve techniques, where each lives
01 noise: brushed brass, enamel crackle, glass smudges, nebula. 02 normal maps: every machine sprite and enamel world (cloisonné wires stand proud). 03 roughness maps: worn high spots, fingerprints on the glass. 04 AO: baked in the `_m` maps and analytic contact shade under everything. 05 soft shadows: analytic sphere shadows from the sun (and Ember) across glass, rings, arms and fog. 06 subsurface: comet ice, Hush, enamel glaze, Home's window glow. 07 planar reflection: a real second, mirrored render of the machine in the black glass. 08 caustics: light through ice, Marl's water and the Burning Lens, moving on the glass. 09 fresnel rim: worlds, comets, brass edges. 10 volumetric fog: lit haze over the table with shadow wedges behind worlds, nebula depth below. 11 bloom: sun, comets, windows, in-tune wires. 12 ACES with tuned exposure per act.

## Art files (all from bloodshot `.blood` sources in `models/`, exported by `models/build.sh`)
In `unity/Assets/Resources/art/`, PNG, straight alpha, padded edges, square powers of two:
- machine sprites `<name>_a` (albedo rgb + alpha), `<name>_n` (normal, x right, y up, z to viewer, 0.5 centred), `<name>_m` (R roughness, G AO, B metal, A emission mask). Seen from straight above, lit flat for albedo.
- worlds: equirect 2:1 maps `<world>_a`, `_n`, `_m` (1024x512; giants 2048x1024) wrapped on analytic spheres.
- parts for the drawer: `part_<id>` 256x256 rgba beauty render, three-quarter view, warm key from top left, plus `keypart_<id>`; `guest_<id>` 256 sprites; `ui_*` pieces.
- `env.png` equirect studio environment, `glass_smudge`, `felt`, `wood`, `paper` tileables with normals where useful.
Machine names: `gear_a gear_b gear_c gear_d ring_thin ring_teeth arm_long arm_short hub collar finial sling_fork sling_cup home_base home_house porch key_hole winding_key lens_frame cylinder rim_segment screw plate_name comet_ice shard_a shard_b shard_c`. Worlds: `sun home moon cinder verdigris marl bellows hush child_a child_b ember lost_1..lost_7`.

## Audio files
`unity/Assets/Resources/audio/`: instruments `ins_<voice>_<midi>` (one sample every 4 semitones, 44.1 kHz mono ogg or wav, peak -3 dB, clean attack, natural tail 1.5 to 4 s), voices: `celesta` (homecomings), `glass` (glass harp, inner worlds), `kalimba`, `bell` (giants), `harp` (rings), `bowl` (Hush), `choir` (Ember, lost worlds), `musicbox` (cylinders). Beds `bed_<act>` seamless loops on root + fifth only (they must fit every mode), 32 s = one cylinder at 120 bpm. `sfx_*`: pull ratchet, click, throw whoosh, wire bend, burn, bounce, drawer open/close, part lift, screw in, wire buy, key turn, cylinder pins, page, postcard, bell, ice crack, gem, guest, found, swell, last throw.

## Performance
600 wired comets possible (cap shown at 400), 60 fps on a laptop in WebGL2. No per-frame garbage. Pool everything.
