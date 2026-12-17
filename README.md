# Kid Notepad 🧸

A full-screen notepad for a small child who presses every key. Letters and numbers
appear in big, calm text. Shortcuts and special keys do nothing, so the child can't
close the app, switch windows, open the Start menu or change screen settings.

![icon](assets/bear.png)

## How to run

Double-click the **Kid Notepad** shortcut on the desktop (the little bear),
or `KidNotepad.exe` in this folder.
Nothing needs to be installed: it uses .NET Framework 4.8, which is already part of Windows 10/11.

If you downloaded it from GitHub, get `KidNotepad.exe` from the **Releases** page.

## How to exit

Press **Esc three times quickly** (all three within 1.5 seconds).
Any other key in between starts the count over.

Backup exit: **Ctrl+Alt+Delete** → **Task Manager** → end "KidNotepad".
(While the app is open the keyboard is locked for every program, so use the mouse in Task Manager.)

## What it does

| Key | Result |
|---|---|
| Letter keys | type the letter in the chosen keyboard language (Shift or Caps Lock = capital) |
| 0–9, number pad 0–9 | type the digit (on the Kazakh keyboard the top row types ә, і, ң… as usual) |
| Space, Enter, Backspace | as in a normal notepad |
| Alt+Shift, Ctrl+Shift, Win+Space | switch the typing language (the name shows briefly in the bottom-right corner) |
| **Everything else** | nothing. This includes Windows key, Alt, Alt+Tab, Alt+F4, Ctrl+anything, F1–F12, a single Esc, Tab, arrows, punctuation, Print Screen, the Copilot key, media/volume/launch keys, and Win+Alt+B (HDR) |

- Left click puts the cursor where you click.
- Right click opens a small menu: **Clear**, and the installed keyboard languages (the current one is ticked).
- The language switch works only inside the app; the Windows language setting isn't changed.
- The text is never saved; it is gone when the app closes.
- Only one copy can run at a time.

## Tested shortcuts

Automatically tested (all blocked: nothing opened, focus stayed in the app, no text typed, HDR unchanged):
Win+Alt+B (HDR), Win+Ctrl+Shift+B, Ctrl+Shift+Esc, Ctrl+Esc, Win, Win+Tab, Alt+Tab, Ctrl+Alt+Tab,
Alt+Esc, Alt+Space, Alt+F4, Win+D/M/E/R/I/X/A/N/S/W/V/H/K/P/U/G/C, Win+Alt+R, Win+Alt+K,
Win+period (emoji), Win+Shift+S (screenshot), Print Screen, Win+Print Screen, Win+Plus (Magnifier),
Win+Ctrl+Enter (Narrator), Win+Ctrl+O (on-screen keyboard), Win+Ctrl+C (color filters),
Win+Ctrl+D (new desktop), Win+Ctrl+Right, Win+Up/Down, Copilot key, F1, F11, Menu key, Shift+F10,
Ctrl+W/A/Z/V, browser/mail/calculator/"My Computer" keys, volume and play keys, Shift ×5 (Sticky Keys).

## Keys and actions that can't be blocked (or might not be)

- **Ctrl+Alt+Delete.** Windows handles it before any program sees it, on purpose, so you always have a way out.
- **Win+L (lock the PC).** Windows handles it itself. Since version 2 the app uses the same trick that stops
  Win+Alt+B (see below), which may stop Win+L too, but that wasn't tested.
- **The Fn key and Fn combinations** (brightness, Wi-Fi/airplane mode, touchpad on/off, keyboard backlight,
  often volume on laptops). The laptop's own chip and drivers handle them, and they never reach Windows as key presses.
- **Power, sleep and lid buttons.** These are hardware buttons, not keyboard keys. To make the power button do nothing,
  set it in Windows: *Settings → System → Power → Lid & power button controls*.
- **Accessibility shortcuts** (Shift pressed 5 times = Sticky Keys, right Shift held 8 s = Filter Keys,
  Num Lock held 5 s = Toggle Keys) are handled since version 2.1, see below.
- **Touchpad and touchscreen gestures** (three- or four-finger swipes, swiping in from the screen edge). These are
  mouse/touch input, not keys. The app pulls itself back to the front within about a second if something takes its place.

### Sticky Keys, Filter Keys, Toggle Keys

Filter Keys is dangerous for this app's purpose: once on, short key presses are ignored and every key
clicks, so the keyboard seems broken (even after the app is closed). While Kid Notepad is open it:

1. switches off the keyboard shortcuts of Sticky Keys, Filter Keys and Toggle Keys, and
2. checks about once a second and turns Sticky Keys / Filter Keys off again if they got turned on anyway
   (unless they were already on before the app started).

Only the live settings are changed, never the saved ones. Closing with Esc ×3 puts everything back
exactly as it was. If the app is killed (Task Manager), your saved settings come back at the next sign-in.

If Filter Keys ever gets turned on outside the app: *Settings → Accessibility → Keyboard → Filter keys* → off,
or hold right Shift for 8 seconds again.

### How Win+Alt+B is blocked

Some Windows shortcuts (HDR toggle, graphics reset, lock) are checked against Windows' own record of which
keys are physically held, before any program can stop the key. So the app, every time a Windows key goes down,
immediately sends Windows a fake "Windows key released". Windows then never thinks the Windows key is held,
and those shortcuts can't fire.

## How to rebuild after changing the code

Double-click **`build.cmd`**, or run:

```powershell
cmd /c "C:\Software\Notepad kid\build.cmd"
```

It uses the C# compiler that ships with Windows, so no tools need installing.
The new `KidNotepad.exe` appears in this folder (close the app first, or the old file is locked).

Other helpers:

```powershell
powershell -ExecutionPolicy Bypass -File "C:\Software\Notepad kid\tools\make-icon.ps1"
```
draws the bear icon again (`assets\bear.ico`), and

```powershell
powershell -ExecutionPolicy Bypass -File "C:\Software\Notepad kid\tools\make-shortcut.ps1"
```
puts the desktop shortcut back.

## How the code is organized (for later: the synthesizer)

All source code is in `src\`:

| File | Job |
|---|---|
| `KeyboardHook.cs` | low-level keyboard hook: catches every key before Windows and stops it; "releases" the Windows key |
| `KeyRouter.cs` | tracks held keys (Shift/Ctrl/repeat) and sends each press to every "reactor" |
| `KeyReactor.cs` | the `IKeyReactor` interface (`OnKeyDown` / `OnKeyUp`) and the `KeyPress` info |
| `TypingReactor.cs` | the reactor that types into the text box, in the chosen language |
| `KeyboardLanguages.cs` | installed keyboard languages, and the Alt+Shift / Win+Space switching reactor |
| `TripleEscapeExit.cs` | the Esc ×3 exit |
| `AccessibilityGuard.cs` | turns off the Sticky/Filter/Toggle Keys shortcuts while the app is open, restores them on exit |
| `MainForm.cs` | the window, colors, font, right-click menu, language label |
| `Program.cs` | starts the app |
| `Native.cs` | Windows functions the app calls |

To add sound later, write a new class (for example `SynthReactor`) that implements
`IKeyReactor`, and add one line in `MainForm.cs`:
`_router.AddReactor(new SynthReactor());`. Key up/down and "is this a held-key repeat"
are already provided, which a synthesizer needs (note on / note off).
