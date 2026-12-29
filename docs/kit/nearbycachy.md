# Unity on nearbycachy (proven 2026-12-29)

- Licensed, Unity 7000.0.0b2 with every module, no display, Radeon 780M, 16 threads, about 50 GB of free memory.
- Assign a URP asset. Without one, cameras render black and Unity still exits 0.
- Under Xvfb pass `-force-vulkan`, or Unity picks software OpenGL.
- Never `xvfb-run -a` for parallel runs: use fixed display numbers (`xvfb-run -n 141 ...`). `tools/unity.sh` does all of this.
- First open of a URP project takes about 80 s, later ones about 25 s.
- Not installed: blender, git-lfs, adb on PATH (it is in the editor's Android SDK).
