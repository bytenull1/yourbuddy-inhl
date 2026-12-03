# Local game asset exports

Export assets from your own game installation. Git ignores generated files in this directory.

## UnityPy exports

Run these commands from the YourBuddy checkout. Install the decoder with
`python -m pip install UnityPy==1.25.3`. Replace `<game-data>` with the Unity data directory
for the game you are inspecting and choose an output folder under the ignored `assetripper/`
directory. Use separate output folders when comparing builds.

| Asset | Tool | Output |
| --- | --- | --- |
| Scene hierarchy, attached scripts and references | `tools/unityscene.py` | Terminal |
| Textures and the English text table | `tools/export_unity_assets.py images` | PNG files and `English.json` |
| Static meshes with a MeshRenderer | `tools/export_unity_assets.py model` | OBJ, MTL and any base-color PNGs |
| Individual serialized records and field inspection | UABEA or UABEANext | Tool-specific |

```powershell
python tools/export_unity_assets.py images "<game-data>" assetripper/unitypy
python tools/export_unity_assets.py model "<game-data>/level1" "<game-object-path-id>" "assetripper/unitypy/models/<name>"
```

Use the GameObject path ID from the serialized file you pass to the model command. Import
the OBJ in Blender with Y up and scale 1. Keep the MTL and PNG beside it. The OBJ stores
mesh-local geometry and material slots. Scene transforms, rigging and shader properties
beyond base color and its texture require a separate export.

Keep the YourBuddy and NPC.Core copies of `unityscene.py` in sync when updating the reader.

## Existing AssetRipper exports

Older checkouts may have AssetRipper exports under `assetripper/unity/` or
`assetripper/primary/`. For those existing exports, `python tools/cleanexports.py`
previews moves and duplicate cleanup. Add `--apply` to apply the changes.
