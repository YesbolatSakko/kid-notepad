using System;
using Microsoft.Win32;

namespace KidNotepad
{
    /// <summary>
    /// While the app is open, stops the "hold a key" accessibility shortcuts:
    ///   Sticky Keys (Shift pressed 5 times), Filter Keys (right Shift held 8 s),
    ///   Toggle Keys (Num Lock held 5 s).
    /// 1. Their keyboard shortcuts are switched off.
    /// 2. If Sticky Keys or Filter Keys gets turned on anyway, it is turned off again (Watch()).
    ///
    /// Only the live settings are changed, never the saved ones (Windows is told not to
    /// save). On exit everything goes back to how it was. If the app is killed, the
    /// user's saved settings come back at the next sign-in.
    /// </summary>
    internal sealed class AccessibilityGuard : IDisposable
    {
        private const uint FlagOn = 0x1;            // the feature itself is on
        private const uint FlagHotkeyActive = 0x4;  // its keyboard shortcut is enabled

        private sealed class Feature
        {
            public string Name;
            public uint GetSpi, SetSpi;
            public int Size;            // struct size in bytes (cbSize, dwFlags, ...)
            public string RegistryKey;  // where Windows saves the user's real setting
            public bool WasOn, HadHotkey;
        }

        private readonly Feature[] _features =
        {
            new Feature { Name = "StickyKeys", GetSpi = 0x3A, SetSpi = 0x3B, Size = 8,  RegistryKey = @"Control Panel\Accessibility\StickyKeys" },
            new Feature { Name = "FilterKeys", GetSpi = 0x32, SetSpi = 0x33, Size = 24, RegistryKey = @"Control Panel\Accessibility\Keyboard Response" },
            new Feature { Name = "ToggleKeys", GetSpi = 0x34, SetSpi = 0x35, Size = 8,  RegistryKey = @"Control Panel\Accessibility\ToggleKeys" },
        };

        private bool _started;

        public void Start()
        {
            foreach (var f in _features)
            {
                uint[] s = Get(f);
                if (s == null) continue;
                f.WasOn = (s[1] & FlagOn) != 0;
                // The saved setting is the truth (the live one may still be changed by a
                // previous run of the app that was killed).
                f.HadHotkey = (SavedFlags(f, s[1]) & FlagHotkeyActive) != 0;

                s[1] &= ~FlagHotkeyActive;
                Set(f, s);
            }
            _started = true;
        }

        /// <summary>Call regularly: turns Sticky/Filter Keys off again if something turned them on.</summary>
        public void Watch()
        {
            if (!_started) return;
            foreach (var f in _features)
            {
                if (f.WasOn || f.Name == "ToggleKeys") continue; // Toggle Keys only beeps; harmless
                uint[] s = Get(f);
                if (s == null) continue;
                if ((s[1] & (FlagOn | FlagHotkeyActive)) != 0)
                {
                    s[1] &= ~(FlagOn | FlagHotkeyActive);
                    Set(f, s);
                }
            }
        }

        public void Dispose()
        {
            if (!_started) return;
            _started = false;
            foreach (var f in _features)
            {
                uint[] s = Get(f);
                if (s == null) continue;
                s[1] &= ~(FlagOn | FlagHotkeyActive);
                if (f.WasOn) s[1] |= FlagOn;
                if (f.HadHotkey) s[1] |= FlagHotkeyActive;
                Set(f, s);
            }
        }

        private static uint[] Get(Feature f)
        {
            var s = new uint[f.Size / 4];
            s[0] = (uint)f.Size;
            return Native.SystemParametersInfo(f.GetSpi, (uint)f.Size, s, 0) ? s : null;
        }

        private static void Set(Feature f, uint[] s)
        {
            Native.SystemParametersInfo(f.SetSpi, (uint)f.Size, s, 0); // 0 = live only, don't save
        }

        private static uint SavedFlags(Feature f, uint fallback)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(f.RegistryKey))
                {
                    uint value;
                    if (key != null && uint.TryParse(Convert.ToString(key.GetValue("Flags")), out value))
                        return value;
                }
            }
            catch { }
            return fallback;
        }
    }
}
