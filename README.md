# Heat-Revealed Calligraphy on a Dome (Unity VR)

![Frost melting to reveal the calligraphy](docs/images/melt.png)
<!-- TODO: replace with a GIF or screenshot of the melting effect -->

You stand inside a mosque-style dome in VR. An Arabic inscription, **الخط العربي** ("Arabic calligraphy"), runs around the dome at eye height, hidden under a layer of frost. Your hand (or your gaze) works as a heat source: wherever you point, the frost melts and the calligraphy appears. When you move away, the heat spreads out and the cold comes back.

The frost is driven by a **real heat-diffusion simulation running on the GPU** (a Unity compute shader), not by a painted mask.

[![Watch the demo video](https://img.youtube.com/vi/BNGp6rSLxZo/hqdefault.jpg)](https://www.youtube.com/watch?v=BNGp6rSLxZo)

---

## Why I built this

This project connects a few things I care about:

| Where it comes from | Where it shows in the project |
|---|---|
| My mother's research on calligraphy | An Arabic inscription on a curved architectural surface |
| Geometry processing | Mapping text onto a curved surface and measuring the distortion |
| Physics simulation | A heat-equation solver on the GPU, and its stability limit |
| My VR semester project | Interaction with the hand and gaze, VR-ready shaders |
| Performance tuning | Measuring frame rate against simulation resolution |

---

## What I built

### 1. Geometry (Blender → Unity)
- **Dome:** a UV sphere (64 segments, 32 rings, radius 4 m), cut in half with Bisect. The normals are flipped so the dome is visible from the inside.
- **Inscription band:** a separate ring cut from the dome between **0.8 m and 2.0 m** height (about 11.5° to 30° above the base), scaled to 99% so it sits just in front of the wall and doesn't z-fight with it.
- **UVs:** Sphere Projection (aligned to the object, polar Z). U runs around the dome (0 → 1), and V runs from the bottom to the top of the band (0 → 1).

### 2. Calligraphy texture
- Written in Inkscape with the **Amiri** font (SIL Open Font License), which shapes and joins Arabic letters correctly.
- The band is about **23.3 m** around at mid-height and **1.28 m** tall along the curve, a ratio of about 18 : 1. The text repeats **4 times** around the dome, so each copy is about 4.6 : 1, which gives a **2048 × 448 px** texture with a transparent background.

### 3. Heat simulation (compute shader)
- The band's UV space is divided into a grid of **512 × 32 cells**. Each cell stores a temperature.
- Every step, each cell moves toward the average of its four neighbours (explicit finite differences, the "FTCS" scheme):

  `T_new = T + s · (T_left + T_right + T_up + T_down − 4·T)`, where `s = α·Δt / Δx²`

- **Boundaries:** periodic around the dome (the band has no start or end), and clamped (insulated) at the top and bottom.
- **Ping-pong buffers:** two render textures, read from one and write to the other, then swap. Otherwise cells would read neighbours that were already updated in the same step.
- **Heat source:** a disc of cells around the point where a raycast from the hand hits the band (`RaycastHit.textureCoord` gives the UV directly). The distance wraps around the dome, so the heater also works across the UV seam.
- **Cooling:** every cell slowly relaxes back to the cold temperature, so the frost grows back when the heat source moves away.

### 4. Frost shader (URP, single-pass-instanced ready)
- **Frost is a threshold on temperature:** `frost = 1 − smoothstep(melt − soft, melt + soft, T)`.
- Where it's cold, the shader shows frost. Where it's warm, it shows the stone wall with the calligraphy. The `smoothstep` gives the melt line a soft edge.

### 5. VR
- Unity 6, URP, OpenXR and the XR Interaction Toolkit.
- Developed and tested with the **XR Interaction Simulator**, because I had no headset available during development.
- The heat source can be the **right controller** (point at the wall) or the **main camera** (look at the wall).

---

## Results

### Stability: why the time step has to be small
The explicit method is only stable when

`s = α·Δt / Δx² ≤ 1/4`, which means `Δt ≤ Δx² / (4α)`.

I tested this directly. With `s = 0.2` the heat spreads smoothly. With `s = 0.3` a checkerboard pattern appears within a second and grows until the whole band saturates.

| Stable (s = 0.2) | Unstable (s = 0.3) |
|---|---|
| ![stable](docs/images/stable.png) | ![explosion](docs/images/explosion.png) |
<!-- TODO: add both screenshots -->

**The cost of resolution:** if the grid is made 2× finer, Δx² becomes 4× smaller, so each step may only cover 4× less time, and there are also 4× more cells. Simulating the same amount of time costs **16× more work**.

### Frame rate vs. grid size
To keep the same physical melting speed, the number of steps per frame goes up ×4 each time the grid gets 2× finer.

![Frame time vs. grid size](docs/images/fps_chart.png)

| Grid | Steps per frame | Cells × steps per frame | Time per frame | FPS |
|---|---|---|---|---|
| no simulation (baseline) | – | – | 8.0 ms | 125 |
| 512 × 32 | 10 | 164k | 10.4 ms | 96 |
| 1024 × 64 | 40 | 2.6M | 9.4 ms | 106 |
| 2048 × 128 | 160 | 42M | 47 ms | 21 |
| 4096 × 256 | 640 | 671M | 812 ms | 1 |

What the numbers show:
- **Up to 1024 × 64 the solver is almost free.** The frame time stays close to the 8 ms baseline, and the small differences between these rows are measurement noise. The frame rate is limited by everything else (rendering the scene, the Editor), not by the simulation.
- **At 2048 × 128 it hits a wall:** 21 FPS, far below the 72 FPS that VR needs (a budget of 13.9 ms per frame).
- **The theory predicted the slope.** From 2048 × 128 to 4096 × 256 the work grows 16×, and the frame time grew from 47 ms to 812 ms, about **17×**. Subtracting the 8 ms baseline, the simulation's own cost grew from about 39 ms to about 804 ms (about 20×), which is close to the predicted 16×.
- **Conclusion:** with the explicit method, 1024 × 64 is the largest grid that fits comfortably in the VR budget on this machine. A finer grid needs either fewer steps (slower melting), an implicit solver, or a smarter grid.

Measured in the Unity Editor on my laptop (TODO: GPU model), averaged over 3-second windows, **not on a headset**. VR needs 72–90 FPS, and a standalone headset like the Quest has a much weaker GPU, so the usable grid size there would be smaller.

### UV stretch
I put a checkerboard on the band to see where the mapping stretches.

![checker](docs/images/checker_stretch.png)
<!-- TODO: add the screenshot -->

- The top edge of the band (30°) is shorter than the bottom edge (11.5°) by a factor of cos 30° / cos 11.5° ≈ 0.88. So the **top is about 12% narrower**, and the letters are slightly squeezed there.
- This is small because I kept the band low on the dome. On the dome's default sphere UVs, the same checker turns into tall thin stripes near the top, so the distortion there is much larger.

---

## What I simplified (honest notes)

- **Diffusion runs in UV space, not on the surface.** The solver treats every cell as the same size. On the dome, cells near the top of the band are physically narrower, so heat spreads slightly too fast sideways there. The correct approach would use the **surface metric** (the Laplace–Beltrami operator) or a **mesh Laplacian** on the dome itself. On my band the error is about 12%, but it would grow quickly if the band went higher up the dome.
- **The cells are almost square, but not exactly.** One cell is about 4.5 cm wide (23.3 m / 512) and 4.0 cm tall (1.28 m / 32). I used one `s` for both directions instead of separate Δx and Δy.
- **No real units.** Temperature goes from 0 (frozen) to 1 (warm), and `s`, heat power and cooling were tuned by eye, not taken from a real material.
- **No phase change.** Real ice needs extra energy (latent heat) to melt. Here, frost is only a visual threshold on temperature.
- **Explicit time stepping only.** It's simple and fast per step, but limited by the stability condition above.
- **Blender → Unity coordinate systems.** Blender is right-handed and Unity is left-handed, so the text came out mirrored after import. I fixed it with a negative texture tiling (−4) in the shader.

## What I would improve

1. **Surface-correct diffusion:** scale the horizontal term by cos(latitude), or build a cotangent Laplacian on the mesh, and compare the melt shape with the UV-space version.
2. **Implicit solver:** backward Euler (with Jacobi or multigrid iterations) is stable for any time step, which would make fine grids affordable.
3. **Measure on a real headset**, with a GPU profiler instead of an FPS average.
4. **Physical units and latent heat**, so the melting speed matches a real material.
5. **Better interaction:** heat only while the trigger is pressed, and a warm glow on the controller.

---

## How to run

1. Open the project in **Unity 6** (6000.6 or newer) with URP.
2. Open `Assets/Scenes/SampleScene`.
3. Press Play. Without a headset, the XR Interaction Simulator starts automatically. Hold the right mouse button to look around; the frost melts where you look.
4. To use the controller instead, drag **Right Controller** into the **Hand** field of the `HeatSim` object.

### Main files
| File | What it does |
|---|---|
| `Assets/HeatSim/HeatDiffusion.compute` | GPU heat solver (`Init` and `Step` kernels) |
| `Assets/HeatSim/HeatSimulation.cs` | Creates the grid, runs the solver, raycasts from the hand |
| `Assets/HeatSim/FrostShader.shader` | Frost and calligraphy shader (URP) |
| `Assets/HeatSim/FpsMeter.cs` | Logs the average frame rate every 3 seconds |

## Credits
- **Amiri** font by Khaled Hosny, SIL Open Font License.
- Built with Unity, Blender and Inkscape.
