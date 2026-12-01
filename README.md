# Erasers Against Pencils (working title)

A single-player, third-person Unity (URP) game for IT 201. You play a pink eraser fighting AI pencils across a giant desk to save the homework.

- **Unity:** 6000.6.0f1 (Unity 6.6), Universal Render Pipeline, Input System Package (New)
- **Main scene:** `Assets/_Project/Scenes/Desk.unity` (first in Build Settings)

## How to play

The night before finals, the No. 2 pencils have revolted and are scribbling wrong answers over the homework. The tone is dry and deadpan: tired office supplies doing their jobs. Push from the Homework Margin across the Coffee-Stained Desk to the Pencil Case and snap General Click's lead.

- **Clear a zone:** smash its pencil cup, snap its Captain and erase every leftover scribble. Mrs. Ruler then lowers her ruler into a bridge to the next zone.
- **Win:** clear all three zones and snap General Click's lead three times.
- **Lose:** your Rubber reaches zero, or the current zone's Scribble Meter fills.

| Input | Action |
|---|---|
| WASD | Move (push your grippy body; hard turns and brakes tip you) |
| Mouse | Orbit the camera |
| Space | Tumble Dash: flip end over end, ram hard, erase scribbles you cross |
| Shift | Brake / skid: erases scribbles, costs Rubber |
| Left click | Crumb Shot (fixed Z-distance instantiation), costs 1 Rubber |
| Right click | Place a Tape Trap (raycast + LayerMask instantiation on the Ground layer) |
| Q | Launch Grinder at the pencil under the crosshair |
| E | Talk, shop, pull out pushpins |
| R | Allies: toggle follow / hold (restart after win or loss) |
| Tab (hold) | Show every control |
| 1–5 | Pick dialogue choices, shop items and upgrades |
| Esc | Free the cursor (click to lock it again) |

**Allies.** Pinned erasers (Kneaded, Art Gum, Vinyl, Pink Pearl) are freed by ramming their pushpin or pressing E. Up to three follow you. They ram pencils that come close and, when no pencil is near, erase scribbles around you for free, which keeps the Scribble Meter down. Pencils may target them instead of you. R tells them to hold (a HOLD label shows above them) or follow again.

**Surfaces.** Glue, graphite, scribbles and sandpaper only apply when the eraser's center is over the drawn patch, not when its edge brushes one.

## WebGL build

**Tools > Erasers Against Pencils > Build WebGL** (`WebGLBuild`) builds `Desk.unity` into `Builds/WebGL` (gitignored) with Gzip and a decompression fallback, so it runs on Unity Play without server setup. Zip the contents of that folder and upload it at play.unity.com. In the browser, click the game once to lock the cursor; Esc releases it.

## The 15 features

| # | Mechanic | Feature | Main scripts |
|---|---|---|---|
| 1 | Physics (core) | Grip-and-tip movement | `EraserPlayerController` |
| 2 | Physics (core) | Tumble Dash and ram damage, tip snap then full snap | `TumbleDash`, `EraserCombat`, `PencilEnemy` |
| 3 | Physics (additional) | Graphite slicks and glue puddles | `SurfaceResponse`, `SurfaceZone`, `GraphitePatch` |
| 4 | Tactical (core) | Hit the side, not the point | `EraserCombat.ClassifyHit` |
| 5 | Tactical (core) | Impale and break free (FixedJoint) | `StabberAI` |
| 6 | Tactical (additional) | Downhill rams, sandpaper shortcut, Tape Traps | `EraserCombat`, `SurfaceResponse`, `TapeTrap`, `ClickSpawner` |
| 7 | Progression (core) | Lock-and-key zones and ruler bridges | `Zone`, `RulerBridge` |
| 8 | Progression (core) | Escalating enemy roster | `JabberAI`, `StabberAI`, `GeneralClick`, `PencilCup` |
| 9 | Progression (additional) | Report card and Gold Star upgrades | `ReportCard` |
| 10 | Economy (core) | Rubber (health, size and ammo) | `EraserRubber`, `RubberPickup`, `SupplyDrawer` |
| 11 | Economy (core) | Shavings and Grinder | `GrinderPet`, `ShopKeeper` |
| 12 | Economy (additional) | Scribble Meter | `PencilScribbler`, `GraphitePatch`, `Zone` |
| 13 | Social (core) | Scripted NPC dialogue | `DialogueData`, `DialogueRunner`, `NPC`, `ShopKeeper` |
| 14 | Social (core) | Rescue and recruit | `PushPin`, `AllyEraser` |
| 15 | Social (additional) | Highlighter trust | `HighlighterCamp`, `Highlighter` |

### Phase 0 (initial minimum)

| # | Requirement | Where |
|---|---|---|
| 1 | New URP project in its own GitHub repo, Unity `.gitignore` | this repo |
| 2 | Terrain on the **Ground** layer, textured | `Desk Terrain` (250 × 60 × 250, paper Terrain Layer) |
| 3 | Third-person controller as the main camera | `Player` + `EraserPlayerController`, Main Camera + `ThirdPersonOrbitCamera` |
| 4 | Fixed Z-distance instantiation (left click) | `ClickSpawner` → `RubberCrumb`, 12 units in front of the camera, removed after 10 s |
| 5 | Raycast + LayerMask instantiation (right click) | `ClickSpawner` → `TapeTrap` (was `PencilStake` in Phase 0), Spawn Layers = Ground only; the Player layer blocks the click |
| 6 | Free asset links | [Credits](#credits) below |

## Project layout

```
Assets/_Project/
  Art/Models      eraser, pencil and sharpener FBX (scaled on import)
  Art/Textures    eraser, pencil, paper and wood textures
  Dialogue        DialogueData assets (Mrs. Ruler, Stapleton, Highlighter Twins)
  Materials       URP/Lit materials
  Prefabs         Player, pencils, cups, pickups, traps, Grinder, markers...
  Scenes          Desk.unity
  Scripts/Core    GameManager, ReportCard, IRammable
  Scripts/Player  eraser controller, dash, combat, surfaces, camera, click spawner
  Scripts/Enemies pencils, AI, cups, scribblers
  Scripts/World   zones, ruler bridges, graphite patches, surfaces, tape traps
  Scripts/Economy Rubber pickups, Supply Drawers, inventory, Grinder
  Scripts/Social  dialogue, NPCs, shop, allies, Highlighter trust
  Scripts/UI      code-built HUD
  Scripts/Editor  DeskSceneBuilder (one partial file per feature group)
  Settings        terrain data, NavMesh, physic materials
```

**Tools > Erasers Against Pencils > Build Desk Scene** (`DeskSceneBuilder`) rebuilds the whole level from the source assets: layers, import scale, materials, terrain, zones, bridges, NavMesh, enemies, NPCs, pickups, prefabs and `Desk.unity`. It **overwrites** `Desk.unity`, so tune values in the scripts and rebuild rather than hand-editing the scene.

## Credits

Unity packages that ship with the editor (URP, Input System, uGUI, AI Navigation) need no link.

| Asset | Used for | Source | License |
|---|---|---|---|
| Paper004 (1K JPG) | Desk terrain layer | [ambientCG: Paper004](https://ambientcg.com/view?id=Paper004) | CC0 1.0 |
| Wood049 (1K JPG) | Supply Drawers | [ambientCG: Wood049](https://ambientcg.com/view?id=Wood049) | CC0 1.0 |
| `eraser1_Low.fbx` + textures | Player eraser, rescued allies | **TODO: add the original download page** (carried over from the Roll-a-Ball project) | **TODO** |
| `Pencil.fbx` ("pencil-with-eraser") + textures | Every pencil | **TODO: add the original download page** (carried over from the Roll-a-Ball project) | **TODO** |
| `PencilSharpener.fbx` | Grinder | **TODO: add the original download page** (carried over from the Roll-a-Ball project) | **TODO** |

Everything else (rulers, stapler, highlighters, cups, tape, pushpins, drawers, terrain shape) is built from Unity primitives by `DeskSceneBuilder`.
