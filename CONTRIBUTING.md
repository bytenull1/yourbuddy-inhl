# Contributing to YourBuddy

Thanks for helping. Bug reports, nav-graph fixes and code changes are all welcome.

---

## Reporting a bug

Open an issue on the [issue tracker](https://github.com/bytenull1/yourbuddy-inhl/issues) with the
bug report form. [docs/troubleshooting.md](docs/troubleshooting.md) may already explain the symptom.
A good report makes the difference between a quick fix and guesswork:

1. **What happened, and where.** Station or ship, room, what the buddy was doing (following,
   tidying, fleeing…). A screenshot with `buddy_dev hud on` helps a lot.
2. **A log.** In the game console:
   ```
   debug_level 2
   ```
   Reproduce the problem, then take `BepInEx/LogOutput.log`. If you can, trim it with NPC.Core's
   [trimlog.py](https://github.com/bytenull1/npc-core-inhl/blob/main/tools/trimlog.py):
   ```bash
   python trimlog.py BepInEx/LogOutput.log --fold > capture.txt
   ```
   Add a plain-text note in the file where things went wrong ("here it walks into the wall").
3. **Positions, if it's about navigation.** Where you stood, where the buddy stood (the HUD shows
   it), and which nav nodes are nearby.

More on logs: [docs/logging.md](docs/logging.md).

---

## Setting up

1. Install the [.NET SDK](https://dotnet.microsoft.com/download) and own a copy of the game with
   [BepInEx 5](https://github.com/BepInEx/BepInEx/releases).
2. Set `GameRoot` to the installation if the checkout is outside the game's `Mods/` folder.
   Without an installation, supply [local reference DLLs](YourBuddy/lib/README.md) for an offline build. YourBuddy is built
   on [NPC.Core](https://github.com/bytenull1/npc-core-inhl): clone it beside this repository
   (`../npc-core-inhl`) and both build together, or put its `NPC.Core.dll` into `YourBuddy/lib/` too.
   Builds restore the pinned `BepInEx.AssemblyPublicizer.MSBuild` package and generate a compile-only
   publicized `Assembly-CSharp.dll` under `YourBuddy/obj`. The generated DLL and package are build-only:
   do not install or package them. The game, plugin output and harnesses use the unchanged stock
   `Assembly-CSharp.dll` from the game installation or `GameManagedDir`.
3. Choose the solution for your dependency setup. Use `dotnet build YourBuddy/YourBuddy.slnx -c Release`
   with the neighboring NPC.Core checkout, or
   `dotnet build YourBuddy/YourBuddy.Standalone.slnx -c Release` with `YourBuddy/lib/NPC.Core.dll`. If both the DLL and the neighboring checkout are present, pass
   `-p:NpcCoreAssembly=<absolute-path-to-NPC.Core.dll>` to select the DLL explicitly.
   Use `-c Debug` for the Debug build.
4. Close the game before building. The build deploys `YourBuddy.dll` to `BepInEx/plugins/`.
   A sibling NPC.Core project build deploys `NPC.Core.dll` there too. When using a prebuilt
   NPC.Core reference, install its plugin from the NPC.Core release. Install the preloader
   patcher from that release or build its patcher project to deploy it to `BepInEx/patchers/`.

```powershell
dotnet build YourBuddy/YourBuddy.slnx -c Release "-p:GameRoot=C:\Games\Isolated Inhale"
```

Set the `GameRoot` environment variable before launching Visual Studio to use it for IDE builds.
A successful build always deploys when `GameRoot` points at an Isolated Inhale installation
with BepInEx. Without an installation, deployment is skipped.

Optional, for reading the game's own code and scene: [docs/game-sources.md](docs/game-sources.md).
The decompile and exports are the game developer's work and must never be committed.

---

## Where to start reading

- [docs/README.md](docs/README.md) - map of all docs.
- [docs/architecture.md](docs/architecture.md) - which file does what.
- [docs/invariants.md](docs/invariants.md) - rules that must not be broken. Each one exists because
  breaking it caused a bug. Navigation especially is full of these; read the relevant ones before
  changing pathfinding, probes or stairs.

---

## Making a change

- **Keep changes small** and focused on one problem.
- **Build clean.** Debug and Release must both build. YourBuddy treats warnings as errors except
  `NU1900`, which remains visible when NuGet cannot fetch vulnerability data. `global.json` asks for
  any .NET 10 SDK; the project file pins the language version.
- **Run the checks** that cover your change. See the [verification rules](AGENTS.md#3-code-conventions)
  for when to run the full suite or Stryker. CI runs `python tools/doccheck.py` and the
  [check harnesses](#check-harnesses).
- **Check formatting before commit.** Enable the tracked hook once with
  `git config core.hooksPath .githooks`; it checks staged C# files with `dotnet format whitespace`.
  Run `git hook run pre-commit` to run it on demand.
- **In-game verification.** Say in the pull request what you tried. For navigation, test stairs and
  doorways on both the ship and a station. Agents need an explicit user request to run in-game checks.
- **Follow the code style** in [AGENTS.md §3](AGENTS.md#3-code-conventions): short comments that
  link to the rule, game-member binding in `GameInternals.cs`, no second raycast outside `NavProbe`.
- **Update the docs** that own the subject, following [AGENTS.md §4](AGENTS.md#4-documentation-rules):
  describe the code as it is, short sentences, no dates or status notes.

### Branches and pull requests

Pull requests are squash-merged: each becomes one new commit on `main`, and the branch's own commits
never reach `main`.

- **Start every branch from an up-to-date `main`**, not from another feature branch:
  ```bash
  git switch main
  git pull
  git switch -c my-fix
  ```
- **One pull request, one problem.** Unrelated fixes go in separate branches.
- **Keep a branch current** with `git rebase origin/main`, not by merging `main` into it.

**A pull request that needs another one** (B needs A's code):

1. Branch B from A's branch and open B with A's branch as its base, so its diff shows only B's
   changes. Say "Depends on #A" in the description.
2. After A is squash-merged, A's commits are still in B's history but not in `main`. Drop them by
   replaying only B's own commits onto `main`:
   ```bash
   git fetch origin
   git rebase --onto origin/main branch-a branch-b
   git push --force-with-lease
   ```
3. Set B's base to `main` (GitHub does this when A's branch is deleted) and check the diff again.

If B does not need A's code, start it from `main` instead. Avoid chains longer than two.

### Versioning and releases

Follow the [shared versioning rules](https://github.com/bytenull1/npc-core-inhl/blob/main/CONTRIBUTING.md#versioning-and-releases).
When YourBuddy starts using a new NPC.Core API, rebuild against the NPC.Core release that introduced
it and verify the minimum version embedded in its `BepInDependency` attribute.

### Saves

Never write mod state into the game's own save - use the `.buddy` sidecar, which NPC.Core writes. Uninstalling the mod must
leave saves intact ([NPC.Core's invariants](https://github.com/bytenull1/npc-core-inhl/blob/main/docs/invariants.md#mod-state-never-enters-the-vanilla-save)).

### Check harnesses

xUnit projects in `tools/` that run production files against hand-written engine stubs. They need no
game assemblies. Run one with `dotnet test tools/<Name>/<Name>.csproj -c Release`.

- `Subject/` compiles the linked production files with the stubs. When production code gains a member
  a linked file uses, add it to the stub file there.
- `Checks.cs` is the check script. It is one fact: the checks share static state and run in order.

| Harness | Covers |
|---|---|
| `CommandChecks` | Dialog command parsing, group orders, conversation status, command lists |
| `ResourceChecks` | Resource settings across save, new game and scene reset; spending rules; report throttling; the Resources page |
| `ResourceJobChecks` | Loader eligibility, cell choice, eject and store, the storage search and delivery, buying, one plan a frame, HUD states, the drain command |
| `ItemPolicyChecks` | Tidy and sell item filters, harvested material eligibility, release-mode selection, quick floor drop clearance and sell-station slot placement |

They do not exercise Unity physics, navigation or game events; those still need a check in the game.
After a game update, NPC.Core's [GameCompat](https://github.com/bytenull1/npc-core-inhl/blob/main/tools/GameCompat/README.md)
checks YourBuddy's compiled game references against the new game.
Direct references are checked at build time; an old plugin DLL meeting a renamed or retyped member
throws `MissingFieldException` at first use instead of warning at load, so rebuild after a game update.

For mutation testing, run `dotnet tool restore` once, then `dotnet stryker` in a harness folder. Stryker
changes the production files in `Subject/` one small edit at a time and reports each edit no check
notices (a surviving mutant) in `StrykerOutput/`. Each survivor is a bug the checks would miss.
Each production file is mutated by the one harness that tests it; others link it only to compile.
Stryker's Buildalyzer step passes `SolutionDir` to MSBuild without escaping commas, so run it from a
comma-free path (on Windows, map a temporary drive with `subst` if a parent folder contains a comma).

---

## Using an AI assistant

Fine, and the docs are written to help one. Point it at [AGENTS.md](AGENTS.md) first. Review what it
writes into docs: remove status notes, dates and long narratives before committing.
