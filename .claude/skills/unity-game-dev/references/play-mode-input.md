# Simulate keyboard input in Play mode

Checked on Unity 6000.6.12f1 with Input System 1.20.1. The agent drives the Editor while its window
is in the background, and by default the Input System drops keyboard events that arrive then, so
a queued key press never reaches the game. Use this recipe to prove input works through the real
input path, after the setup steps of playmode-verification-loop.md (auto tick, Run In Background,
Play mode confirmed advancing).

## The recipe

Put the check in a file outside `Assets/`, for example `AgentScripts/PressKeys.cs`, and run it
with `unity command script eval --file AgentScripts/PressKeys.cs --timeout 60` while Play mode runs.

```csharp
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

var settings = InputSystem.settings;
var oldEditorBehavior = settings.editorInputBehaviorInPlayMode;
var oldBackgroundBehavior = settings.backgroundBehavior;
settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
try
{
    var keyboard = Keyboard.current;
    InputSystem.EnableDevice(keyboard);
    var player = GameObject.Find("Player").transform;
    var start = player.position;

    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
    InputSystem.Update();
    var t0 = Time.time;
    await Wait.Until(() => Time.time - t0 > 0.4f);

    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
    InputSystem.Update();
    return $"D moved the player by {player.position - start}";
}
finally
{
    settings.editorInputBehaviorInPlayMode = oldEditorBehavior;
    settings.backgroundBehavior = oldBackgroundBehavior;
}
```

To steer to a target, queue a new `KeyboardState` with the keys for the current direction each
frame (`await Task.Yield()` between frames), and release all keys when done.

## Rules

- Change the two settings on `InputSystem.settings` in place and restore them in `finally`. Never
  assign a new settings object to `InputSystem.settings`: it breaks the Input System for the rest
  of the session, with "InputSettings has lost its native object" errors, until a script reload.
- Call `InputSystem.Update()` after each `QueueStateEvent`, or the state can be dropped before the
  game reads it.
- Release every key at the end. A key left down keeps moving the player after the check returns.
- Drive the game only through input. Do not add public setters or test hooks to game code so a
  check can move the player: that is verification code left in the user's scripts.
