# Kid Notepad

A full-screen notepad for a small child who presses every key. Letters and numbers
appear in big, calm text. Shortcuts and special keys do nothing, so the child can't
close the app, switch windows or open the Start menu.

## How to run

Double-click **`KidNotepad.exe`** in this folder.
Nothing needs to be installed: it uses .NET Framework 4.8, which is already part of Windows 10/11.

Or from PowerShell:

```powershell
& "C:\Software\Notepad kid\KidNotepad.exe"
```

## How to exit

Press **Esc three times quickly** (all three within 1.5 seconds).
Any other key in between starts the count over.

Backup exit: **Ctrl+Alt+Delete** → **Task Manager** → end "KidNotepad".
(While the app is open the keyboard is locked for every program, so use the mouse in Task Manager.)

## What it does

| Key | Result |
|---|---|
| A–Z | types the letter (Shift or Caps Lock = capital) |
| 0–9, number pad 0–9 | types the digit |
| Space, Enter, Backspace | as in a normal notepad |
| **Everything else** | nothing. This includes Windows key, Alt, Alt+Tab, Alt+F4, Ctrl+anything, F1–F12, a single Esc, Tab, arrows, the Copilot key, media/volume keys, and language-switch shortcuts |

- Left click puts the cursor where you click. Right click opens a menu with one item, **Clear**.
- The text is never saved; it is gone when the app closes.
- Letters are always English A–Z, whatever keyboard language is active.
- Only one copy can run at a time.

## How to rebuild after changing the code

Double-click **`build.cmd`**, or run:

```powershell
cmd /c "C:\Software\Notepad kid\build.cmd"
```

It uses the C# compiler that ships with Windows, so no tools need installing.
The new `KidNotepad.exe` appears in this folder (close the app first, or the old file is locked).

## Keys and actions that can't be blocked

Windows doesn't let any normal program block these:

- **Ctrl+Alt+Delete.** Windows handles it before any program sees it, on purpose, so you always have a way out.
- **Win+L (lock the PC).** Windows handles it itself. The app blocks the Windows key, which usually stops it, but this isn't guaranteed.
- **The Fn key and Fn combinations** (brightness, Wi-Fi/airplane mode, touchpad on/off, keyboard backlight, often volume on laptops). The laptop's own chip and drivers handle them, and they never reach Windows as key presses.
- **Power, sleep and lid buttons.** These are hardware buttons, not keyboard keys. To make the power button do nothing, set it in Windows: *Settings → System → Power → Lid & power button controls*.
- **Touchpad and touchscreen gestures** (three- or four-finger swipes, swiping in from the screen edge). These are mouse/touch input, not keys. The app pulls itself back to the front within about a second if something takes its place.

## How the code is organized (for later: the synthesizer)

All source code is in `src\`:

| File | Job |
|---|---|
| `KeyboardHook.cs` | low-level keyboard hook: catches every key before Windows and stops it |
| `KeyRouter.cs` | tracks held keys (Shift/Ctrl/repeat) and sends each press to every "reactor" |
| `KeyReactor.cs` | the `IKeyReactor` interface (`OnKeyDown` / `OnKeyUp`) and the `KeyPress` info |
| `TypingReactor.cs` | the reactor that types into the text box |
| `TripleEscapeExit.cs` | the Esc ×3 exit |
| `MainForm.cs` | the window, colors, font, right-click menu |
| `Program.cs` | starts the app |

To add sound later, write a new class (for example `SynthReactor`) that implements
`IKeyReactor`, and add one line in `MainForm.cs`:
`_router.AddReactor(new SynthReactor());`. Key up/down and "is this a held-key repeat"
are already provided, which a synthesizer needs (note on / note off).
