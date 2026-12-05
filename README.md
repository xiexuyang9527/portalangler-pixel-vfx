# PortalAngler: Chunky Pixel VFX

A standalone Unity showcase extracted from the VFX module of **PortalAngler**, an online co-op fishing party game in development. It demonstrates how one configurable world-space particle system delivers distinct silhouettes and timings for gameplay feedback.

## Run
1. Open this directory as a project in Unity **6000.6.3f1**. It uses Universal Render Pipeline **17.6.0**.
2. Open **Assets/Showcase/PixelVfxShowcase.unity** and press Play. Water splash, frost shatter, shield block, and teleport cycle automatically.
3. For more presets, open **PortalAngler → Chunky Pixel VFX Gallery** while in Play Mode.

## How it works
- **Runtime:** Shared particle banks, per-layer capacity controls, and a pooled beam renderer.
- **Rendering:** Point-sampled animated particle atlas, additive/alpha materials, and URP depth fading.
- **API:** Call PixelVfxLibrary.EmitWaterSplash(worldPosition, radius) for a water impact. EmitPreset(preset, worldPosition, direction, scale) plays a named effect.

This repository contains only the isolated demonstration, not the game itself or its vendor asset packs. No redistribution license is granted by this showcase.

## Particle atlas preview

![Four animation frames per particle family](Assets/PixelVfx/Resources/PixelVfx/ChunkyPixelVfxAtlas.png)
