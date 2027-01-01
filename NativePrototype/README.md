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
the threshold and wait for Buddy to open it, then cross. Use `buddy_wait` to pause and `buddy_follow`
to resume. The loader stores Buddy's position, facing and wait state in the game save. On a
station floor it stores the station ID and the pose relative to the station.

The native mod reads the older `.buddy-native` pose and can import the pose of one
living, awake, unsuited Buddy on the ship or a stationary world floor from a legacy `.buddy`.
Embedded Buddy data takes precedence after you resave. The source sidecar stays available to
the legacy plugin.

Buddy can follow through an open docking passage and suspends with streamed station content.
Buddy waits in the chamber during a stock airlock exit and resumes after entry. The legacy
build supports multiple Buddies, equipment, EVA movement, dialogue, autonomous errands and anomalies.
