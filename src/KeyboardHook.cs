using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;

namespace KidNotepad
{
    /// <summary>
    /// Low-level keyboard hook (WH_KEYBOARD_LL). Sees every key before Windows does.
    /// Every key is swallowed: Windows, other apps and even our own text box never
    /// receive it. Instead the key is reported through the KeyEvent callback, and
    /// the app decides what to do with it.
    ///
    /// Must be created on the UI thread: the callback then runs on the UI thread,
    /// so handlers may touch controls directly (no delay, no thread switching).
    /// Handlers must be quick: Windows drops a hook that is too slow.
    /// </summary>
    internal sealed class KeyboardHook : IDisposable
    {
        private readonly Native.LowLevelKeyboardProc _proc; // kept alive so the GC can't collect it
        private IntPtr _hook = IntPtr.Zero;
        private SynchronizationContext _sync;

        // Tag on key events we inject ourselves ("KNPD"), so we can recognize them.
        private static readonly IntPtr OwnMarker = new IntPtr(0x4B4E5044);
        private static readonly UIntPtr OwnMarkerU = new UIntPtr(0x4B4E5044);

        // Keys that get an immediate fake "release" (see HookCallback).
        private static readonly HashSet<int> NeutralizedKeys = new HashSet<int>
        {
            0x5B, // left Windows key
            0x5C, // right Windows key
        };

        /// <summary>Raised for every key down/up. Arguments: raw key info.</summary>
        public event Action<RawKey> KeyEvent;

        public KeyboardHook()
        {
            _proc = HookCallback;
        }

        public void Install()
        {
            if (_hook != IntPtr.Zero) return;
            _sync = SynchronizationContext.Current;
            _hook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, _proc, Native.GetModuleHandle(null), 0);
            if (_hook == IntPtr.Zero)
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not install keyboard hook");
        }

        public void Dispose()
        {
            if (_hook != IntPtr.Zero)
            {
                Native.UnhookWindowsHookEx(_hook);
                _hook = IntPtr.Zero;
            }
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode < 0)
                return Native.CallNextHookEx(_hook, nCode, wParam, lParam);

            var data = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.KBDLLHOOKSTRUCT));
            int msg = wParam.ToInt32();
            bool isUp = msg == Native.WM_KEYUP || msg == Native.WM_SYSKEYUP || (data.flags & Native.LLKHF_UP) != 0;

            // Our own fake "release" events: swallow silently, don't report.
            if (data.dwExtraInfo == OwnMarker)
                return new IntPtr(1);

            // Some shortcuts (Win+Alt+B = HDR, Win+Ctrl+Shift+B, Win+L ...) are checked by
            // Windows against the *physical* key state, before this hook can stop them.
            // Trick: the moment a Windows key goes down, tell Windows it was released.
            // Windows then never sees "Win is held", so those shortcuts can't match.
            if (!isUp && NeutralizedKeys.Contains(data.vkCode) && _sync != null)
            {
                byte vk = (byte)data.vkCode;
                byte scan = (byte)data.scanCode;
                uint flags = Native.KEYEVENTF_KEYUP |
                    ((data.flags & Native.LLKHF_EXTENDED) != 0 ? Native.KEYEVENTF_EXTENDEDKEY : 0);
                _sync.Post(delegate { Native.keybd_event(vk, scan, flags, OwnMarkerU); }, null);
            }

            var handler = KeyEvent;
            if (handler != null)
            {
                try
                {
                    handler(new RawKey(data.vkCode, data.scanCode, !isUp,
                        (data.flags & Native.LLKHF_EXTENDED) != 0,
                        (data.flags & Native.LLKHF_INJECTED) != 0));
                }
                catch
                {
                    // Never let an error escape the hook: the key is still swallowed.
                }
            }

            // Non-zero = swallow the key. Nothing gets through.
            return new IntPtr(1);
        }
    }

    /// <summary>One raw key event as delivered by the hook.</summary>
    internal struct RawKey
    {
        public readonly int VirtualKey;
        public readonly int ScanCode;
        public readonly bool IsDown;
        public readonly bool IsExtended;
        public readonly bool IsInjected;

        public RawKey(int vk, int scan, bool isDown, bool isExtended, bool isInjected)
        {
            VirtualKey = vk;
            ScanCode = scan;
            IsDown = isDown;
            IsExtended = isExtended;
            IsInjected = isInjected;
        }
    }
}
