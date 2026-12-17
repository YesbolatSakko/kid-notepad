# Kid Notepad 🧸

A full-screen notepad and drawing sheet **that blocks hotkeys** for a small child who presses every key.
Letters and numbers appear in big, calm, rounded text; drawing uses soft pastel colors.
Shortcuts and special keys do nothing, so the child can't close the app, switch windows,
open the Start menu or change screen settings.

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
| Ctrl+Z / Ctrl+Y (or Ctrl+Shift+Z) | **while drawing**: undo / redo the last strokes (also undoes **Clear**). Holding repeats. |
| **Everything else** | nothing. This includes Windows key, Alt, Alt+Tab, Alt+F4, Ctrl+anything, F1–F12, a single Esc, Tab, arrows, punctuation, Print Screen, the Copilot key, media/volume/launch keys, and Win+Alt+B (HDR) |

- Left click puts the cursor where you click.
- **Right click** opens a small soft menu:
  - **Draw** / **Write**: switch between the drawing sheet and the notepad (each keeps its content).
  - **Clear**: empties the current page.
  - **Save picture**: saves what is on the page as a PNG in *Pictures\Kid Notepad*
    ("Saved to Pictures" shows briefly in the bottom-right corner).
  - A thin row of language pills at the bottom (**EN · KZ · RU**) changes the menu's language.
    The app starts in the Windows display language if it has a translation, otherwise in English.
    Other languages of the installed keyboards appear there too, greyed out ("No translation yet").
- The language switch works only inside the app; the Windows language setting isn't changed.
- Nothing is saved unless you choose **Save picture**; text and drawings are gone when the app closes.
- Only one copy can run at a time.

### Drawing

Right click → **Draw**. At the bottom is a tray with:

- **8 pastel colors**: cocoa brown, rose, peach, butter yellow, sage green, sky blue, lavender, blossom pink;
- an **eraser** (click it again, or pick a color, to go back to the brush);
- a **size slider**, with a dot on the right showing the brush size.

The mouse pointer becomes a ring the size of the brush. Works with mouse, touchpad, touch screen and pen.
Keys don't type anything while drawing.

**Undo:** Ctrl+Z undoes the last stroke, Ctrl+Y (or Ctrl+Shift+Z) brings it back. About 60 steps are kept
(fewer if they are very large, so memory stays under ~200 MB). Only the parts of the sheet a stroke touched
are remembered, so drawing stays instant.

### Look

- Font: **Nunito** (rounded, friendly, very readable, with all Russian and Kazakh letters), built into the exe.
  The text uses a medium weight so letters are clear for small eyes.
- Colors: warm paper background, dark brown text (contrast about 10:1, which is very easy to read).
- The app follows the screen's real scale (100%, 150%, 175% …), even if Windows scaling was changed without signing out.

## Translations (help welcome)

All words the app shows are in one table in [`src/Strings.cs`](src/Strings.cs). The same list is here:

| Key | English | Қазақша | Русский |
|---|---|---|---|
| `Draw` | Draw | Сурет салу | Рисовать |
| `Write` | Write | Жазу | Писать |
| `Clear` | Clear | Тазалау | Очистить |
| `SavePicture` | Save picture | Суретті сақтау | Сохранить рисунок |
| `Saved` | Saved to Pictures | «Суреттер» қалтасына сақталды | Сохранено в «Изображения» |
| `SavedShort` | Saved | Сақталды | Сохранено |
| `NotSaved` | Couldn't save the picture | Суретті сақтау мүмкін болмады | Не удалось сохранить рисунок |
| `NotSavedShort` | Not saved | Сақталмады | Не сохранено |
| `NoTranslation` | No translation yet | Әзірге аудармасы жоқ | Перевода пока нет |
| `LanguageName` | English | Қазақша | Русский |

`SavedShort` / `NotSavedShort` are used when the long text doesn't fit. `LanguageName` shows briefly
after picking the language. The typing-language name in the corner comes from Windows, not from this table.

**To add a language:** add its two-letter code (ISO 639-1, e.g. `de`) to `Translated` in `Strings.cs`,
add one column with the translations to every row, rebuild, and send a pull request.
Keep words short: the menu is meant to be calm and small. A missing word falls back to English.

How the language row is built: at start-up the app reads the list of installed keyboards once (Windows
already has it in memory, so this takes well under a millisecond). Layouts of the same language are merged
(English US + English UK = one **EN**), at most 64 layouts are looked at and at most 8 pills are shown.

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
python "C:\Software\Notepad kid\tools\make-fonts.py"
```
makes the two fixed-weight fonts from `assets\fonts\Nunito.ttf` (needs `pip install fonttools`; only
needed if you want different font weights).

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
| `Theme.cs` | colors, pastel palette, fonts, sizes, rounded shapes and soft shadows |
| `SoftMenu.cs` | the right-click menu, drawn in the app's own style (with the language pill row) |
| `Strings.cs` | every word the app shows, in all languages |
| `UndoReactor.cs` | Ctrl+Z / Ctrl+Y for the drawing sheet |
| `DrawingCanvas.cs` | the drawing sheet (brush, eraser, ring-shaped pointer, undo history) |
| `BottomBar.cs` | the tool tray (colors, eraser, size slider) and the quiet status text |
| `PictureSaver.cs` | saves pictures to *Pictures\Kid Notepad* |
| `MainForm.cs` | the window: Write and Draw pages, menu actions |
| `Program.cs` | starts the app |
| `Native.cs` | Windows functions the app calls |

To add sound later, write a new class (for example `SynthReactor`) that implements
`IKeyReactor`, and add one line in `MainForm.cs`:
`_router.AddReactor(new SynthReactor());`. Key up/down and "is this a held-key repeat"
are already provided, which a synthesizer needs (note on / note off).

## Credits

Font: [Nunito](https://github.com/googlefonts/nunito) by The Nunito Project Authors,
SIL Open Font License 1.1 (see `assets/fonts/OFL.txt`). The embedded fixed-weight copies are renamed
"Nunito Kid Text" and "Nunito Kid UI".
