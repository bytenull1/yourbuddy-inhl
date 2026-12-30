# YourBuddy native loader prototype

Use stock Isolated Inhale v0.9.1.1. Check out the
[NPC.Core prototype](https://github.com/bytenull1/npc-core-inhl/tree/exp/custom-loader/NativePrototype)
in a sibling directory named `npc-core-inhl` to build, and install it as a separate mod.

```powershell
dotnet build NativePrototype/YourBuddy.NativePrototype.csproj -c Release "-p:GameRoot=C:\Games\Isolated Inhale"
```

Put `NativePrototype/mod.json` and `NativePrototype/bin/Release/net472/YourBuddy.NativePrototype.dll`
in `Mods/YourBuddyNativePrototype/` beside the game. Enable both prototype mods.

In a loaded game, stand within 6 m of a fully open, level doorway and run `buddy_probe_door`
in the game console. The command moves a temporary controller body through the closest open
gate. Check the Unity player log for `Crossed <gate>` or the reason movement stopped. The
body is removed when the walk ends, the game unloads, or the mod is disabled.

The body has no model or AI. The test does not use existing buddy save files.
