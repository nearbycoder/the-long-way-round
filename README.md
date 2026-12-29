# The Long Way Round

![A brass orrery on black glass, with comets going round a small sun on brass wires](docs/cover.jpg)

Every comet you throw keeps going round for ever, and pays you every time it comes home. It is also an instrument: every homecoming and every near pass is a note, on the beat and in key, so what you build is a piece of music only you have.

**[Play it in your browser](https://nearbycoder.github.io/the-long-way-round/play/)**, free. Or read [the page about it](https://nearbycoder.github.io/the-long-way-round/) first, which has a small one to try.

Three to four hours to a proper ending. After that the machine is yours to keep running.

## Downloads

From [the latest release](https://github.com/nearbycoder/the-long-way-round/releases/latest):

| For | File | The first time you open it |
| --- | --- | --- |
| Windows 10 or 11, 64-bit | [windows.zip](https://github.com/nearbycoder/the-long-way-round/releases/download/v1.0.0/the-long-way-round-1.0.0-windows.zip) | Unpack all of it. On the blue box: More info, Run anyway. |
| Mac with Apple silicon | [mac.zip](https://github.com/nearbycoder/the-long-way-round/releases/download/v1.0.0/the-long-way-round-1.0.0-mac.zip) | Open it once, click Done, then System Settings, Privacy & Security, Open Anyway. |
| Linux, 64-bit x86 | [linux.zip](https://github.com/nearbycoder/the-long-way-round/releases/download/v1.0.0/the-long-way-round-1.0.0-linux.zip) | Start the `.x86_64` file. If nothing happens: `chmod +x *.x86_64`. |
| Android, 64-bit | [android.apk](https://github.com/nearbycoder/the-long-way-round/releases/download/v1.0.0/the-long-way-round-1.0.0-android.apk) | Allow your browser to install apps when it asks. |

The builds are not signed with a paid certificate, so each system asks you once whether you mean it. [SHA256SUMS.txt](https://github.com/nearbycoder/the-long-way-round/releases/download/v1.0.0/SHA256SUMS.txt) in the release lets you check that a file is the one that was uploaded.

## Controls

| | Mouse or touch | Keyboard | Gamepad |
| --- | --- | --- | --- |
| Aim | Press anywhere on the table and pull back | Arrows or WASD, Shift for finer | Left stick |
| Throw | Let go | Space | A or right trigger |
| Changed your mind | Back to where you began, or right click | Esc | Let the stick go |
| The drawer | Its handle | E or Tab, 1 to 5 for the trays | Y, bumpers for the trays |
| Buy the next wire | Its button | F | X |
| Look at a wire, or let it go | Tap the wire | | |
| Wind, when the key is full | The key | R | View |
| Closer, farther | Wheel or two fingers | | |
| Settings | The corner button | Esc | Menu |

It saves by itself. Text size, reduced motion, flashes, colour-safe cues, sound and picture quality are in the settings, together with a page of switches that turns each graphics technique off and on. [The same twelve pairs](docs/GRAPHICS.md), with what each one is and what it costs, are in `docs/`.

## How it is made

Unity 7 (7000.0.0b2) with URP and hand-written shaders. Everything three-dimensional is modelled and rendered from [bloodshot](https://github.com/anomalyco/bloodshot) sources in `models/`. The rules are plain C# with no engine types in `unity/Assets/Scripts/Core`, so they can be tested without opening the editor.

```
docs/      design, contract, graphics proof
models/    bloodshot sources for every asset
audio/     the code that makes the sound
unity/     the Unity project
site/      this game's web page, no framework and no build step of its own
tools/     building, checking, releasing
```

To build it on Linux with that editor installed:

```
tools/build.sh linux            # or windows, mac, android, web, all: results in build/out/
tools/ram.sh dev                # a player for testing, built in memory
tools/capture.sh                # plays it and takes every picture and film on the page
tools/release.sh 1.0.0          # packs the downloads into dist/
tools/site/build.sh             # converts captures, reads the sizes, assembles build/pages/
node tools/site/check.mjs       # four widths, links, and a throw by mouse, keyboard and finger
```

## Licence

[MIT](LICENSE). The typefaces have their own open licence. Who and what made it is in [CREDITS.md](CREDITS.md).

One of [eight games made the same morning](https://nearbycoder.github.io/numbers-go-up/).
