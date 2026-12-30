# YourBuddy native loader prototype

Use Isolated Inhale v0.9.1.1 and install the
[NPC.Core native prototype](https://github.com/bytenull1/npc-core-inhl/tree/exp/custom-loader/NativePrototype)
as a separate mod. To build, check it out in a sibling directory named `npc-core-inhl`.

```powershell
dotnet build NativePrototype/YourBuddy.NativePrototype.csproj -c Release "-p:GameRoot=C:\Games\Isolated Inhale"
```

Put `NativePrototype/mod.json` and `NativePrototype/bin/Release/net472/YourBuddy.NativePrototype.dll`
in `Mods/YourBuddyNativePrototype/` beside the game. Enable both mods in the game's Mods menu.

In a loaded game, stand on a level floor with room behind you and use `buddy_spawn` in the
game console. Buddy follows you on the same deck. At an ordinary powered, unlocked gate, approach
the threshold and wait for Buddy to open it, then cross. The game save stores Buddy's position and
facing in the loader's mod data. Keep the `.buddy-native` sidecar with an older prototype save
until you load and resave it with this version. Once a save has embedded Buddy data, that data
takes precedence over the old file.

This build supports one Buddy and direct paths on level floors. It has no navigation graph,
airlock controls, dialogue, or autonomous errands. Use a stationary area.
