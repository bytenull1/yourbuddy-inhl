# Reference assemblies

Copy the DLLs below from the Isolated Inhale Mono installation you are targeting into this
`lib/` directory. Git ignores these DLLs. The project uses them only for compilation.

The adjacent game installation takes precedence. To use a different installation, set `GameRoot` as described in
[development setup](../../CONTRIBUTING.md#setting-up). Use `GameManagedDir` or `BepInExCoreDir`
to override the individual reference directories.

Keep the game DLLs stock. Builds generate a publicized copy of `Assembly-CSharp.dll` under `obj`
for compilation only; do not replace this reference or any runtime copy with it.

From `BepInEx/core/`:

- `BepInEx.dll`
- `0Harmony.dll`

From `BepInEx/plugins/`, only when [NPC.Core](https://github.com/bytenull1/npc-core-inhl) is not
checked out beside this repository (`../npc-core-inhl`, which the project then builds instead):

- `NPC.Core.dll`

From the game data directory’s `Managed/` folder:

- `Assembly-CSharp.dll`
- `Newtonsoft.Json.dll`
- `FMODUnity.dll`
- `UnityEngine.dll`
- `UnityEngine.CoreModule.dll`
- `UnityEngine.MathematicsModule.dll`
- `UnityEngine.AnimationModule.dll`
- `UnityEngine.PhysicsModule.dll`
- `UnityEngine.IMGUIModule.dll`
- `UnityEngine.ImageConversionModule.dll`
- `UnityEngine.InputLegacyModule.dll`
- `Unity.InputSystem.dll`
- `UnityEngine.TextRenderingModule.dll`
- `UnityEngine.UI.dll`
- `Unity.TextMeshPro.dll`
