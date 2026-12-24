<p align="center">
  <a href="README.md"><img alt="한국어" src="https://img.shields.io/badge/%ED%95%9C%EA%B5%AD%EC%96%B4-%ED%95%9C%EA%B5%AD%EC%96%B4%EB%A1%9C%20%EB%B3%B4%EA%B8%B0-6e7681?style=for-the-badge"></a>
  <a href="README.en.md"><img alt="English (this page)" src="https://img.shields.io/badge/English-This%20page-1f6feb?style=for-the-badge"></a>
</p>

# SPT-DynamicMap-zzap--bootleg-

---

### ⚠️ IMPORTANT NOTICE / DISCLAIMER

- **Original Author:** Michael P. Starkweather (mpstark) — 1.2.x maintained by acidphantasm
- **Original Repository:** SPT-DynamicMaps
- **Original Link:** https://github.com/mpstark/SPT-DynamicMaps
- **License:** MIT (code) · map images: see each map folder (CC BY-NC-SA 4.0 / MIT data)

1. **Reflection & Take-Downs:** I deeply reflect on the ECOT incident. As an AI-assisted "vibe coder," I will immediately delete files if the original authors ask.
2. **No Re-Distribution:** These ported builds are unverified, temporary fixes. Please do NOT re-upload or share them anywhere else.
3. **Do Not Pester Original Authors:** Never report bugs or pester original modders regarding issues from my unofficial ports.
4. **Full Credit & Respect:** I will always credit original creators on GitHub and prioritize their decisions above all else.
5. **Support Original Creators:** Instead of using my ports, please visit the original authors' Forge pages to leave kind words or tips.

---

## Changelog

The full changelog (4 entries) is in the [`changelog/`](changelog/) folder, 10 per file (higher number = newer, latest: [`CHANGELOG-001.md`](changelog/CHANGELOG-001.md)). Per-release summaries: [Releases](../../releases).

## What's different

DynamicMaps for SPT 5.0, the mod that replaces the in-game map screen with a usable map.

On SPT 4.1, use the [previous release (v2)](https://github.com/danyhappy564-cmyk/SPT-DynamicMap-zzap--bootleg-/releases/tag/v2). Its source is on the [`4.1` branch](https://github.com/danyhappy564-cmyk/SPT-DynamicMap-zzap--bootleg-/tree/refs/heads/4.1).

- **13 maps**: Factory, Customs, Woods, Shoreline, Interchange, Reserve, Lighthouse, Streets of Tarkov, Ground Zero, Labs, Labyrinth, Icebreaker and Terminal. Includes labels, extractions, transit points, locked doors, and switches. Interchange, Lighthouse and Labs ship only the art that matches the current game terrain.
- **Danger areas**: Interchange, Lighthouse and Terminal show minefields (red), sniper zones (orange hatching), and inaccessible areas (darkened), positioned from game data.
- **Labs**: includes the first-floor Secret Lab and the second-floor office above the boiler room. The dark Labs raid uses the same map.
- **Icebreaker**: included in the release ZIP (map art by 파인애플애호가), but not uploaded to this repository.
- **Korean**: BepInEx Configuration Manager (F12) settings and map text (locations, extractions, doors, floor names). F12 언어 (Language) = 자동 (Auto) / 한국어 (Korean) / English.
- **Bot colors by faction**: RUAF, Black Division, Raiders, Rogues, Cultists, boss followers, and Terminal civilians each get their own colors instead of the Scav color. Change them in F12's 6. 마커 색 (6. Marker Colors), or disable 세력별 색 구분 (Color bots by faction) to restore Scav colors.
- **Maps ready up front**: map art is prepared in the background while the menu loads, so opening the map for the first time does not freeze the game.
- **Quest pins**: the quest name is shown under each pin (story quests show the chapter name), and a pin disappears as soon as its objective is done.
- **Reduced minimap stutter**: avoids recalculating on the same floor, saves zoom only once after adjustment ends, and draws markers separately from map art. Added a minimap update interval setting in F12.
- Original feature documentation: [`Plugin/README.md`](Plugin/README.md).

### Known limits

- A few Labs areas are not drawn yet (end of the lower corridor, the lower-left room, part of upper floor 2). Your position marker is still correct there.
- Terminal and Labyrinth raids may be disabled in SPT. Their maps can still be opened from the menu.

## Installation

- Extract the release's `DynamicMaps-2.0.1.zip` into the SPT folder. The client (`BepInEx/plugins/mpstark-dynamicmaps`) and server (`SPT_Runtime/user/mods/mpstark-dynamicmaps`) parts belong together.
- **Do not install alongside DynamicMaps-Extended** (a different edited version of the same mod; they conflict).

## Building

```
dotnet build Server/mpstark-dynamicmaps.csproj -c Release
```

This also builds the client and writes `release/DynamicMaps-<version>.zip`. No game install is needed.

## Original authors / Licenses

- Plugin code: Michael P. Starkweather (mpstark)'s [SPT-DynamicMaps](https://github.com/mpstark/SPT-DynamicMaps), MIT ©2024 — [`Plugin/LICENSE`](Plugin/LICENSE). maintained by acidphantasm since 1.2.x. Some 2.0.1 features (quest pins that disappear as soon as the objective is done, door markers that react to your keys, hiding the map behind the ESC menu) and the new Shoreline, Interchange and Lighthouse markers come from acidphantasm's [SPT-DynamicMaps](https://github.com/acidphantasm/SPT-DynamicMaps) 1.3.1 to 1.4.0. Code changes in this build are also MIT.
- Original maps/data: TarkovData (TarkovTracker), TarkovDev (MIT ©2019 Oskar Risberg), and Shebuka map art (CC BY-NC-SA 4.0) — [`map_and_data_credits.txt`](Plugin/Resources/Maps/map_and_data_credits.txt) and each map folder's LICENSE.
- Marker icons: [`marker_credits.txt`](Plugin/Resources/Markers/marker_credits.txt) (BTR icon by Kuromi).
- Lighthouse and Interchange use the original DynamicMaps art (Shebuka), changing only reworked areas with data taken from game terrain; Terminal was drawn directly from the installed game's terrain. All use CC BY-NC-SA 4.0 (each folder's `LICENSE-MODIFIED BY ZZAP.md` and `zzap-LICENSE.md`). Game assets belong to their original rights holders.
- Labs expands the original Labs art (Shebuka), adding the first-floor Secret Lab and second-floor office under the same CC BY-NC-SA 4.0 (`Labs_Rework/Layers/zzap-CHANGES.md`).
- Drawing the SVG map art uses code from Unity's Vector Graphics and LibTessDotNet — license texts in [`Plugin/VectorGraphics/NOTICES.md`](Plugin/VectorGraphics/NOTICES.md).
