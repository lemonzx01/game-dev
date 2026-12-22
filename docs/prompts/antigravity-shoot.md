# Antigravity: task P5, shoot while playing a guard (2026-12-22)

You are one of three equal developers. Read `AGENTS.md` first and follow it. The owner asked for this work to be shared with
you. Answer the owner in Thai; code, handoff and commit messages are in English.

Work ONLY in this worktree: `F:\Code\game-dev\worktrees\P5-antigravity`, branch `feat/P5-shoot-key` (cut from main 9a48e38).
Claim it first: write `docs/handoffs/P5.md` with state IN_PROGRESS and the files you will touch.

## Goal
KNOWN_ISSUES P5: ranged guards exist in the simulation, but a player who plays as one has no key for `PlayerVerb.Shoot`,
and the event feed has no line for `EventKinds.Shot`. Add both. The simulation is finished: change nothing in `Simulation/`.

## What to do
1. `Game/Presentation/PossessionController.cs`: add a key that calls `Act(PlayerVerb.Shoot)`. `V` is free (check it is not
   used in any other file of `Game/Presentation/`). `Shoot` needs a target like `Attack` does: today `Act` would send 0.
   Update the comment at the top and the help line under the player's label. Show the key there only when the played body
   can shoot, if what the game can already read tells you so; otherwise always show it, and say so in the handoff.
2. `Game/Presentation/EventFeed.cs`: a Thai line for `EventKinds.Shot`. `Reason` is the weapon (see the enum at the top of
   `Simulation/SimulationWorld.Ranged.cs`), `Amount` is the distance. For example: "<who> ยิงธนูใส่ <whom>", and
   "<who> ยิงหน้าไม้ใส่ <whom>" for a crossbow. Use the helpers the other lines use. Check which other events one shot
   raises, so that one shot does not become two lines, and that a long fight does not flood the feed.
3. What the player reads when a shot is refused must be clear Thai: no target in range, target at arm's length, still
   loading, a body with no bow. See `Names.Of(CommandReason)` in `Game/Presentation/Names.cs`.
4. `Game/Tests/PossessionAcceptance.cs`: play a guard with a bow or a crossbow, press the key with an enemy in range, and
   check that the shot happened, the feed names it and the target lost health; press it again at once (still loading); and
   press it as a body with no bow. Try several seeds if the opening world has no ranged guard. Break your own change once
   to see that the test fails, then put it back.
5. `docs/PLAYING.md`: add the key.

## Do not touch
Other agents are working at the same time.
- `Simulation/` and `Tests/` (two chats: INT11 and SIZE).
- `Game/Presentation/MapRenderer.cs`, `ObserverController.cs`, `CameraController.cs`, `EffectsLayer.cs`, `Iso.cs`,
  `LightingTowns.cs`, `Shaders/`, `Game/Integration/SimulationBridge.cs`, `Game/Tests/ArtAcceptance.*`,
  `EffectsAcceptance.cs`, `SettlementAcceptance.cs`, `Game/Assets/`, `Assets/`, `tools/art/` (ISO2). The flying arrow is
  drawn there already; do not draw another.
- `docs/design/` (FUN), `TASKS.md`, `PROGRESS.md`, `docs/KNOWN_ISSUES.md`.
If you need a change in one of these, write it in the handoff instead.

No merge, no push, no destructive git, no `git stash`, no downloads, and leave other branches and worktrees alone. Four other
chats share this computer: run one dotnet or Godot process at a time.

## How to test
- Build: `dotnet build Game/Game.csproj`
- Godot: `C:\Users\mw064\scoop\apps\godot-mono\current\godot-mono.console.exe`. Once in this new worktree:
  `--headless --path Game --import`. Then `--headless --path Game res://Tests/PossessionAcceptance.tscn`, and the same for
  `PresentationAcceptance`, `ObserverAcceptance` and `GodToolsAcceptance`. Each prints a line with PASS.
- `.import` files that differ only by line endings after the import are not part of your change: leave them out of the commit.

## Done means
Those four acceptances pass with real output, `docs/handoffs/P5.md` has state REVIEW with the files, the commands and their
results, and what is unresolved, and everything is committed on `feat/P5-shoot-key` (this prompt file included). Then tell the
owner in Thai, in a few lines: which key, what they will see, and what was not tested. Stop there; do not start another task.
