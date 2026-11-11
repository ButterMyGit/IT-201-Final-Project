# Erasers Against Pencils (working title)

A single-player, third-person Unity (URP) game for IT 201. You play a pink eraser fighting AI pencils across a giant desk to save the homework.

- **Unity:** 6000.6.0f1 (Unity 6.6), Universal Render Pipeline, Input System Package (New)
- **Main scene:** `Assets/_Project/Scenes/Desk.unity` (first in Build Settings)

## Phase 0 (initial minimum)

| # | Requirement | Where |
|---|---|---|
| 1 | New URP project in its own GitHub repo, Unity `.gitignore` | this repo |
| 2 | Terrain on the **Ground** layer, textured | `Desk Terrain` (250 × 60 × 250, paper Terrain Layer, crumpled-paper hills) |
| 3 | Third-person controller as the main camera | `Player` + `EraserPlayerController`, Main Camera + `ThirdPersonOrbitCamera` |
| 4 | Fixed Z-distance instantiation (left click) | `ClickSpawner` → `RubberCrumb` prefab, 12 units in front of the camera, removed after 10 s |
| 5 | Raycast + LayerMask instantiation (right click) | `ClickSpawner` → `PencilStake` prefab, Spawn Layers = Ground only; the Player layer blocks the click |
| 6 | Free asset links | [Credits](#credits) below |

### Controls

| Input | Action |
|---|---|
| WASD | Move the eraser (relative to the camera) |
| Mouse | Orbit the camera |
| Left click | Spawn a rubber crumb 12 units ahead at the crosshair and launch it |
| Right click | Stab a pencil into the desk where the crosshair points (tilted to the slope). Clicking the eraser does nothing. |
| Esc | Free the cursor (click to lock it again) |

### Project layout

```
Assets/_Project/
  Art/Models      eraser and pencil FBX (scaled on import: eraser ~2 units, pencil ~7.5 units)
  Art/Textures    eraser, pencil, paper and wood textures
  Audio           (Week 6)
  Materials       URP/Lit materials
  Prefabs         Player, RubberCrumb, PencilStake
  Scenes          Desk.unity
  Scripts         EraserPlayerController, ThirdPersonOrbitCamera, ClickSpawner
  Scripts/Editor  Phase0SceneBuilder (Tools > Erasers Against Pencils > Build Phase 0 Scene)
  Settings        terrain data
```

`Phase0SceneBuilder` rebuilds the whole Phase 0 setup (layers, import scale, materials, terrain, player, camera, crosshair, prefabs and `Desk.unity`) from the source assets. It **overwrites** `Desk.unity`, so only run it to reset the scene.

## Credits

Unity packages that ship with the editor (URP, Input System, uGUI) need no link.

| Asset | Used for | Source | License |
|---|---|---|---|
| Paper004 (1K JPG) | Desk terrain layer | [ambientCG: Paper004](https://ambientcg.com/view?id=Paper004) | CC0 1.0 |
| Wood049 (1K JPG) | Imported for later desk surfaces | [ambientCG: Wood049](https://ambientcg.com/view?id=Wood049) | CC0 1.0 |
| `eraser1_Low.fbx` + textures | Player eraser | **TODO: add the original download page** (carried over from the Roll-a-Ball project) | **TODO** |
| `Pencil.fbx` ("pencil-with-eraser") + textures | PencilStake (later: enemy pencils) | **TODO: add the original download page** (carried over from the Roll-a-Ball project) | **TODO** |
