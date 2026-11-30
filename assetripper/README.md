# Local game asset exports

**This folder contains only documentation in Git.** The legacy layout holds AssetRipper exports of
the game's data - the developer's copyrighted assets, not ours to redistribute. Everything
here except this file is gitignored. What each export answers: [docs/game-sources.md](../docs/game-sources.md).

| Folder | AssetRipper export mode | Holds |
| --- | --- | --- |
| `unity/` | Unity project | scenes, prefabs and ScriptableObjects as Unity YAML with every field named |
| `primary/` | Primary content | meshes as `.glb`, textures as `.png` |

## Generating it

1. Open `<game folder>/Isolated Inhale_Data` in AssetRipper.
2. Export as a Unity project into `assetripper/unity/`.
3. Export primary content into `assetripper/primary/`.
4. Run `python tools/cleanexports.py --apply`.

The cleanup deletes what the exports duplicate (about 160 MB): the copies of the game's
DLLs, both exports' decompiled scripts and the primary export's shader dumps. It keeps the
`.cs.meta` files, which carry the script GUIDs the scene references. It also moves an old
`assetripper_unity/` or `assetripper_primary/` folder, or an export dropped straight into
`assetripper/`, into this layout. Without `--apply` it only prints what it would do.

Re-export after a game update, the same as the decompile.

## Viewing the models

Open the `primary/` `.glb` files in Blockbench with the glTF Importer plugin
(File > Plugins, search "glTF Importer"; needs Blockbench 4.12.6 or newer).

- The plugin adds a glTF / GLB import to Blockbench's Generic Model format.
- It imports meshes, textures, groups and animations, but not armatures, so skinned models
  come in unrigged.
- Single models: `primary/Assets/Resources/models/<name>/`.

## Reading the Unity export

```yaml
# unity/ExportedProject/Assets/Scenes/GameScene.unity - the OxygenStation SpaceObject
  m_GameObject: {fileID: 427}
  m_Script: {fileID: 11500000, guid: 9fac49c410e1d08befe20f3cb1f4715b, type: 3}
  richPresenceName: Oxygen station
  contentParent: {fileID: 725}
  rooms:
  - {fileID: 89168}
```

- Scenes: `unity/ExportedProject/Assets/Scenes/GameScene.unity` (the `level1` scene,
  ~69 MB) and `MainMenu.unity`. Also: prefabs (`Assets/GameObject`), ScriptableObject data
  (`Assets/MonoBehaviour`), materials, `ProjectSettings/` (tags, layers, physics).
- `{fileID: N}` is another object in the same file: search for `--- !u!<classID> &N`.
- A `guid` points at an asset; `grep -rl <guid> --include=*.meta assetripper/unity` names it.
  Script GUIDs resolve to `Assets/Scripts/Assembly-CSharp/<Class>.cs.meta`; read the class
  itself in [`decompiled/`](../decompiled/README.md).

## Build 6 Mono (Unity 6000.6.5f1)

Run the export tool from the YourBuddy checkout. Install the tested decoder with
`python -m pip install UnityPy==1.25.3`. Write all outputs under the ignored, versioned
`assetripper/0.9.0_v6/` tree. The folder retains its historical name so existing exports
and tools keep their paths.

| Asset | Tool | Output |
| --- | --- | --- |
| Scene paths, attached scripts and local references | `tools/unityscene.py` | Terminal |
| Texture2D data and the English TextAsset | `tools/export_unity_assets.py images` | `UnityPy/*.png` and `UnityPy/English.json` |
| Static meshes with a MeshRenderer | `tools/export_unity_assets.py model` | `UnityPy/models/<name>/` with OBJ, MTL and any base-color PNGs |
| Individual serialized records and field inspection | UABEA or UABEANext | Tool-specific folder beside `UnityPy/` |
| Older supported builds, full Unity project or primary content | AssetRipper | See the legacy layout above |

```powershell
python tools/export_unity_assets.py images "<game>/Isolated Inhale_Data" assetripper/0.9.0_v6/UnityPy
python tools/export_unity_assets.py model "<game>/Isolated Inhale_Data/level1" 4555 assetripper/0.9.0_v6/UnityPy/models/LampWhite
```

The model command takes a GameObject path ID within the named serialized file. Import
the OBJ in Blender with Y up and scale 1. Keep the MTL and PNG beside it. The OBJ stores
mesh-local geometry and material slots. Scene transforms, rigging, and Unity shader
properties beyond base color and its texture need a separate workflow.

Keep `unityscene.py` as the hierarchy and reference reader. Update both copies together
if a Unity release changes the serialized layouts it reads. `cleanexports.py` handles the
legacy AssetRipper layout. It leaves versioned UnityPy outputs in place.
