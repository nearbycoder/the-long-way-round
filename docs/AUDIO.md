# Sound

Everything you hear is synthesised by the Python in `audio/` (numpy and scipy only) and stored as Ogg Vorbis in `unity/Assets/Resources/audio/`. There are no recordings and no third-party samples.

- `audio/lib.py`: modes with doublets, contact pulses, a wooden room, a plate, a hall, PADsynth ensembles, loudness.
- `audio/instruments.py`: the eight voices. `audio/beds.py`: beds and the lost worlds' voices. `audio/sfx.py`: hands, brass, wood, paper, ice.
- `audio/mix.py`: renders and measures a minute of simulated play per act with the same levels as the game; `mix.py trailer` makes `audio/trailer.ogg` (45 s).
- Rebuild: `python -m venv build/audio/venv && build/audio/venv/bin/pip install numpy scipy soundfile matplotlib`, then run the scripts (needs `ffmpeg`).

## Instruments: `ins_<voice>_<midi>`, mono, one every 4 semitones, tallest peak -3 dB, equal loudness inside a voice
| voice | midi | where | what it is |
| --- | --- | --- | --- |
| celesta | 46-98 | homecomings | felt hammer, steel bar, tuned wooden box |
| glass | 46-94 | inner worlds, a new wire | a wet finger on a wine glass |
| kalimba | 42-90 | Verdigris, tails | thumb, steel tine, hollow board |
| bell | 34-78 | giants, round trips | brass tube and rawhide, no tierce so it fits every scale |
| harp | 34-94 | rings, big chords | gut string over spruce |
| bowl | 34-82 | Hush | bronze bowl, wool mallet, slow beating |
| choir | 42-82 | Ember, lost worlds | six voices, vibrato, breath |
| musicbox | 54-102 | cylinders, in-tune loops | pin, steel tooth, cigar box |

## Beds: `bed_1` to `bed_5`, `bed_end`, `bed_dark`, stereo
Root D and its fifth only. One circle is 32 s; the file is 34 s with a 2 s linear fade at each end. Start the next copy 32 s after the last and the overlap adds up to exactly the original, so do NOT set `loop`: that is how the seam survives browser codecs. Beds have no beat, because a scale with another root plays them up to 3 semitones faster or slower. Acts: 1 reed organ, glass, a far harp; 2 adds strings and dust; 3 adds the deep string, a bell across the valley and voices; 4 adds brass and brighter strings; 5 is nearly empty: cold glass, far voices, bowls; end is everything.
`hum_1` to `hum_7` (8 s circle, 1 s fades): the lost worlds, in order Tuesday, Little Brother, The Garden, Mostly Rain, Dover, The Good Chair, Nine Years Old.

## Effects: `sfx_<name>`, names for `Conductor.I.Ui(name)`
`ratchet_1..3` `click` `stretch` (loop, 4 s circle) `throw` `throw_big` `wirebend` `burn` `bounce` `drawer_open` `drawer_close` `lift` `screw` `wire` `key` `pins` `page` `postcard` `doorbell` `crack` `gem_1..3` `guest` `caught` `found` `swell` `last` `ping` `lamp` `no` `hover` `tap` `ready` `bye` `swap` `eight` `act` `everyone`. Common synonyms work too (`open`, `close`, `buy`, `press`, `tab`, `letter`, `letgo`, `error`, `wind` ...); an unknown name is a `tap`.

## Conductor
`Ui(name)`, `Pull(power, click)` every frame of a pull, `Hum(near, pan)` every frame of an aim in the dark, `Preview(mode)`, `PlayCylinder(cylinder)` / `StopCylinder()`, `Quiet(bool)` for hidden tabs, `Touch()` when a gesture is known to have happened. Buying, wiring, throwing and everything else the rules report is played by itself. 44 voices with stealing (quietest and most finished first, and a stolen note fades for 0.1 s on a second source instead of being cut); the same note twice on a tick is one louder note; at most 12 notes start together, fewer when the pool is nearly full, homecomings before passes; crowds get quieter; beds duck. Moving a slider is heard at once, also by notes still ringing.
To measure the real mix of a development build: `TLWR_TAPE=/path/mix.wav tools/play.sh "new; act 5 400; wait 30; quit"` writes everything the listener hears, and the log counts voices, thefts and late notes. Settings: `music` is notes, beds and cylinders, `sfx` is hands and brass.
