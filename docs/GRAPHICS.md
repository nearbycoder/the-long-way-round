# Twelve techniques, with and without

Every pair is the same moment in the shipped game, from the same camera, once with one technique and once without it. Nothing is drawn or retouched. The game can do this live: Settings, Graphics lab.

The pictures are taken by the Linux player at 1920x1080 on the best quality setting (`tools/capture.sh gfx`), and [the page](https://nearbycoder.github.io/the-long-way-round/#gfx) shows them with a slider. The costs come from reading the shaders in `unity/Assets/Shaders`, not from a stopwatch.

## 01 Procedural noise
Brushing in the brass, crackle in the enamel, smudges on the glass and the cloud under it. One 256 pixel texture of clouds, cells and grain is made at the start and read at several sizes in every shader. *Cost:* two to eight texture reads for each pixel, most of them on the glass.

| With | Without |
| --- | --- |
| ![Procedural noise, on](graphics/01_on.webp) | ![Procedural noise, off](graphics/01_off.webp) |

## 02 Normal mapping
Rivets, engraving and the enamel wires catch the light without being there. Normal maps come from the bloodshot models; brushing and enamel wires add their own slope in the shader. *Cost:* one more texture for each machine part, and a few extra reads on worlds and wires.

| With | Without |
| --- | --- |
| ![Normal mapping, on](graphics/02_on.webp) | ![Normal mapping, off](graphics/02_off.webp) |

## 03 Roughness maps
Worn spots shine, handled ones do not, and the glass is only a clean mirror where nobody has touched it. A roughness channel for each part, and a smudge map that also decides how blurred the reflection is. *Cost:* shares a texture with the shadow and metal channels, so nearly nothing.

| With | Without |
| --- | --- |
| ![Roughness maps, on](graphics/03_on.webp) | ![Roughness maps, off](graphics/03_off.webp) |

## 04 Ambient occlusion
Dark where two things meet, and a soft dark patch under everything that stands on the glass. Baked into the parts by bloodshot; the shade on the glass is worked out from the balls, rings and arms themselves, not from the screen. *Cost:* a short loop over at most 24 balls and a handful of rings for each pixel of glass.

| With | Without |
| --- | --- |
| ![Ambient occlusion, on](graphics/04_on.webp) | ![Ambient occlusion, off](graphics/04_off.webp) |

## 05 Soft directional shadows
Every world throws a long shadow away from the sun, sharp near it and soft far off. With two suns there are two. No shadow map: each pixel asks how much of the sun is hidden behind each ball and ring, so nothing swims or shimmers. *Cost:* the most expensive light in the picture: the same loop again for the glass, the brass and each step of the haze.

| With | Without |
| --- | --- |
| ![Soft directional shadows, on](graphics/05_on.webp) | ![Soft directional shadows, off](graphics/05_off.webp) |

## 06 Subsurface scattering
Comets, ice worlds and enamel let some of the light through instead of stopping it. Light wraps past the edge of day, and comes straight through when the sun is behind. *Cost:* a few sums in the light that is already there.

| With | Without |
| --- | --- |
| ![Subsurface scattering, on](graphics/06_on.webp) | ![Subsurface scattering, off](graphics/06_off.webp) |

## 07 Planar reflection
The whole machine a second time, upside down in the black glass. A second camera under the table really draws it, and the glass blurs it where it is smudged. *Cost:* a second drawing of the scene, 288 to 900 lines high by quality. The first thing to switch off on a slow machine.

| With | Without |
| --- | --- |
| ![Planar reflection, on](graphics/07_on.webp) | ![Planar reflection, off](graphics/07_off.webp) |

## 08 Caustics
Light bent by comet ice, by water and by the big lens, wandering about on the glass. A pattern of folded light is thrown away from the sun behind up to eight clear things. *Cost:* two texture reads for each of them, on the glass only.

| With | Without |
| --- | --- |
| ![Caustics, on](graphics/08_on.webp) | ![Caustics, off](graphics/08_off.webp) |

## 09 Fresnel rim light
A thin bright edge, so a dark world does not vanish against the dark. Surfaces that turn away from you pick up the colour of the act, and a little of the sun. *Cost:* one power function.

| With | Without |
| --- | --- |
| ![Fresnel rim light, on](graphics/09_on.webp) | ![Fresnel rim light, off](graphics/09_off.webp) |

## 10 Volumetric fog
Haze over the table with wedges of shadow in it. Two to seven steps through a drifting layer of cloud, each one asking whether it can see the sun. *Cost:* grows with quality, because every step pays for a shadow.

| With | Without |
| --- | --- |
| ![Volumetric fog, on](graphics/10_on.webp) | ![Volumetric fog, off](graphics/10_off.webp) |

## 11 Emissive bloom
A glow round the sun, the comets and the lit window, and nowhere else. The picture is kept brighter than a screen can show, and only what is brighter than white spills. *Cost:* a few small blurred copies of the picture.

| With | Without |
| --- | --- |
| ![Emissive bloom, on](graphics/11_on.webp) | ![Emissive bloom, off](graphics/11_off.webp) |

## 12 ACES filmic tone mapping
Bright things keep their colour and dark things stay deep. The film curve runs last, with an exposure chosen for each act. *Cost:* one look-up for each pixel.

| With | Without |
| --- | --- |
| ![ACES filmic tone mapping, on](graphics/12_on.webp) | ![ACES filmic tone mapping, off](graphics/12_off.webp) |
