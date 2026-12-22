<div align="center">

# ❄️ SeasonDrift

**A lightweight, restrained, interactive four-season particle overlay for any Windows window or fullscreen desktop.**

[简体中文](README.md) | **English**

![Version](https://img.shields.io/badge/Version-v1.3.1-0ea5e9?style=flat-square)
[![CI](https://github.com/yangc3365-oss/season-drift/actions/workflows/ci.yml/badge.svg)](https://github.com/yangc3365-oss/season-drift/actions/workflows/ci.yml)
![Platform](https://img.shields.io/badge/Platform-Windows%2010%2F11-0078D6?style=flat-square&logo=windows)
![Runtime](https://img.shields.io/badge/.NET%20Framework-4.x%20Built--in-512BD4?style=flat-square)
![Size](https://img.shields.io/badge/Binary-~70%20KB-success?style=flat-square)
![License](https://img.shields.io/badge/License-MIT-blue?style=flat-square)

[Quick Start](#-quick-start) • [Seasonal Themes](#-four-season-themes) • [Interactions & Easter Eggs](#-interactions--easter-eggs) • [Settings & Hotkeys](#-live-settings--hotkeys) • [Roadmap](#-roadmap)

</div>

---

## ✨ Highlights

- **Ultra-Lightweight & Zero Dependencies**: Built with pure C# and Windows built-in hardware-accelerated WPF (~**70 KB** single binary). No Electron, Python, or external runtimes required.
- **Works With Any Window**: Supports **Active Window Mode** (automatically follows whichever desktop app you're currently focused on — VS Code, Chrome, Word, Terminal, etc.) and **Fullscreen Work-Area Mode**, with full High-DPI support and automatic focus pause when watching fullscreen videos or gaming.
- **100% Click-Through by Default**: Never blocks typing, clicking, scrolling, or text selection, and never steals keyboard focus.
- **Four-Season Themes + Dynamic Tray Icons**: Switch instantly between ❄️ **Winter Snow**, 🌸 **Spring Sakura**, ✨ **Summer Fireflies**, and 🍂 **Autumn Leaves** — the system tray icon transforms to match each season.
- **Tactile Physics & Restrained Easter Eggs**: Natural wind gusts, cursor air wake, gradual snow accumulation (up to half-screen), manual/auto border snowplow, rollable snowballs, melting wall splats, **minimalist snowmen**, and **breakable top icicle targets**.
- **Dark Minimalist Live Settings Panel**: Double-click the tray icon to tweak particle count, wind, bottom offset, accumulation speed, and easter eggs with instant live preview.

---

## 🌸 Four-Season Themes

| Theme | Config Key | Tray Icon | Visual & Interactive Style |
| :--- | :--- | :--- | :--- |
| ❄️ **Winter Snow** | `"winter"` | Ice Snowflake | Multi-depth snowfall, growing snowbank, rollable snowballs, melting decals, snowplow, mini snowmen & icicle targets |
| 🌸 **Spring Sakura** | `"spring"` | Pink Blossom | Tumbling sakura petals, soft petal bed, sweep-up petals, petal-ball throwing & mini sakura lanterns |
| ✨ **Summer Fireflies** | `"summer"` | Golden Spark | Warm breathing fireflies wandering freely across dark UIs, gently scattering away from your cursor |
| 🍂 **Autumn Leaves** | `"autumn"` | Maple Leaf | Tumbling amber & crimson leaves, autumn leaf bank, leaf-ball throwing & mini pumpkins |

---

## 🚀 Quick Start

### Option 1: Download Prebuilt Release (Recommended)

1. Go to [**Releases**](https://github.com/yangc3365-oss/season-drift/releases) and download the latest `SeasonDrift-v*.zip`.
2. Extract the archive and double-click `start-seasondrift.bat` (or `SeasonDrift.exe`).
3. Look for the seasonal icon in your Windows system tray — **double-click** it to open the live settings panel.

### Option 2: Build From Source (No Visual Studio Needed)

Windows 10/11 includes the `.NET Framework 4.x` compiler out of the box:

```powershell
git clone https://github.com/yangc3365-oss/season-drift.git
cd season-drift
powershell -ExecutionPolicy Bypass -File .\run-tests.ps1
.\start-seasondrift.bat
```

---

## 🎮 Interactions & Easter Eggs

| Interaction | How to Trigger | Effect |
| :--- | :--- | :--- |
| **Cursor Air Wake** | Move your mouse anywhere | Gently parts nearby snowflakes/petals; fireflies shyly scatter away (100% click-through) |
| **Sweep Kick-Up** | Brush the cursor across the bottom snow ridge | Lifts a delicate puff of snow grains along your cursor direction |
| **Gather & Roll Snowball** | **Hold Left-Click** on the snow ridge (drag to roll) | Packs a 3D-shaded snowball; dragging along the snow rolls it larger and carves a groove |
| **Flick & Melting Decals** | Flick mouse and release Left-Click | Launches the snowball in a parabolic arc; high-speed edge hits leave melting snow splats |
| **Border Snowplow** | Click the right-edge shovel icon / `Ctrl+Shift+C` | Sweeps the accumulated snowbank back to `0` (supports Manual & Auto modes) |
| **⛄ Mini Snowman** | **Double-click** the snow ridge or drop a snowball gently | Spawns a cute 22px seasonal ornament that wobbles on gentle sweeps and bursts on fast sweeps |
| **🧊 Icicle Target** | Flick a snowball at the top edge in Winter | Tiny translucent icicles grow along the top edge and shatter into sparkling ice shards when hit |

---

## 🎛️ Live Settings & Hotkeys

Double-click the tray icon (or right-click → **Settings**) to adjust every parameter in real time and save directly to `config.json`.

| Hotkey | Action |
| :--- | :--- |
| `Ctrl + Shift + S` | Pause / Resume particles |
| `Ctrl + Shift + I` | Toggle mouse interaction |
| `Ctrl + Shift + C` | Trigger snow-clearing sweep immediately |

---

## 🗺️ Roadmap

- [x] **v1.0.0** — Lightweight WPF transparent snowfall overlay, basic sweep & snowball physics
- [x] **v1.1.0** — Time-based snow accumulation (up to 50% height), border snowplow (manual/auto), melting wall decals, rolling snowballs, cursor wake & gusts
- [x] **v1.2.0** — Four-season themes, dark minimalist live settings panel, fullscreen app focus auto-pause
- [x] **v1.3.0** — Rebranded to **SeasonDrift**, universal **Active Window** & **Fullscreen** modes, minimalist snowman & icicle target easter eggs, seasonal tray icons, bilingual docs
- [ ] **v1.4.0** — One-click "Launch at Windows Startup" toggle in settings, battery/power-saver auto frame-rate scaling
- [ ] **v1.5.0** — Multi-monitor selection, optional live local weather & day/night auto-sync

---

## 📄 License

Licensed under the [MIT License](LICENSE). Stars, forks, and PRs are always welcome!
