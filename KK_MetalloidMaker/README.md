# KK_MetalloidMaker v2.0

A **BepInEx** plugin for **Koikatsu! / Koikatsu Party (KK, HF Patch)** to create **Liquid Mercury / Chrome** **Metalloid** characters inspired by **Marble_Dragon**'s *The Metal Sun Rises (TMSR / MS)* series directly inside **Character Maker** and **CharaStudio**.

## Major Upgrades in v2.0

1. **Built-in Liquid-Mercury Studio Chrome Cubemap & ReflectionProbe**
   - In Character Maker and many dark Koikatsu maps, Unity's default `Standard` shader lacks a Reflection Probe, causing metallic surfaces to look flat and gray.
   - v2.0 procedurally generates a **Studio Chrome Cubemap (`Liquid Mercury (TMSR Chrome)`)** attached individually to each Metalloid character (without affecting normal characters in the scene), featuring high-contrast vertical studio softbox strips and deep dark rim falloff — delivering the exact **glossy mirror highlight bands down the thighs/chest/hair + crisp dark contours** seen in Marble_Dragon's artwork.
   - Choose from 3 reflection styles: **Liquid Mercury (TMSR Chrome)**, **Bright Mirror Studio**, or **Scene Environment Only** (if you use `KK_Graphics` / custom Reflection Probes in Studio), along with a **Chrome Brightness (`0.2 – 3.5`)** slider.

2. **5 Color-Matched Metal Presets + Custom Mode**
   - **Cobalt (`#1FB29E`)**: Deep emerald-teal chrome, **Cyber Ring** optical sensor eyes + dark sclera.
   - **Silver (`#DCE0E6`)**: Bright mirror chrome silver, glowing cyan eyes + **white sclera** matching Marble_Dragon's Silver character.
   - **Lead (`#36363C`)**: Dark gunmetal / glossy black-chrome with crisp silver highlights, **Cyber Ring** optical sensor eyes + dark sclera.
   - **Copper (`#E03B04`)**: Vivid glossy red-orange copper + dark sclera.
   - **Gold (`#EDA614`)**: Rich warm mirror 24k gold + dark sclera.

3. **Glowing Optical Sensor Eyes (`_AlphaMask`-aware) + Signature Glowing Cyan Chest Rings**
   - Reads both `_MainTex` and `_AlphaMask` from Koikatsu so anime iris shapes remain crisp (no square eye artifacts) and hair meshes stay solid without alpha holes when stripping textures.
   - 3 eye styles: **Solid Glowing Iris**, **Cyber Optical Sensor (Ring)** (Cobalt & Lead Beta style), and **Original Eye Pattern (Glowing)**.
   - **Glowing Cyan Chest Rings (TMSR Signature)**: Automatically spawns a pair of glowing cyan rings with bottom beads anchored to the chest bones (`cf_s_bnipacc_L/R`) that move naturally with bust physics and poses, with **Ring Scale**, **Ring Depth Offset**, and a 1-click toggle.

4. **3 Quick Transformation Stage Buttons**
   - **Full Metalloid**: Full transformation across body, face, hair, eyes, and glowing cyan rings.
   - **Body Only (Mid-TF)**: Metallic body only while keeping human face and hair (for mid-transformation scenes like in TMSR).
   - **Human + Glowing Eyes**: Normal human appearance with glowing cyan eyes only.

5. **Automatic Save/Load in Character Cards (`.png`) and Studio Scenes**
   - Powered by `KKAPI` + `ExtensibleSaveFormat`, fully backwards-compatible with v1.0 cards.

---

## Installation

Copy `dist/KK_MetalloidMaker.dll` to:
```text
<Koikatsu Folder>\BepInEx\plugins\KK_MetalloidMaker.dll
```

## Quick Start

- **Character Maker**: Open **Body → Metalloid** → select one of the 5 metals (`Cobalt`, `Silver`, `Lead`, `Copper`, `Gold`) → fine-tune **Chrome Brightness**, **Eye Iris Style**, **Glowing Cyan Rings**, individual body/clothing regions, or **Accent** colors for 2.0 armor/accessories.
- **CharaStudio**: Select a character → **Anim → CurrentState → Metalloid**, or press **`Ctrl + Shift + M`** to open the full floating editor window. Enable **Bloom** in Studio for the best glowing cyan eyes and chest rings.

## Build from Source

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```
