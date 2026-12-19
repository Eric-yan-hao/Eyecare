using System;
using System.Collections.Generic;
using System.Windows.Input;
using System.Windows.Interop;
using EyeCare.Interop;
using EyeCare.Models;

namespace EyeCare.Services
{
    public class HotkeyService : IDisposable
    {
        private HwndSource _source;
        private readonly Dictionary<int, Action> _handlers = new Dictionary<int, Action>();
        private int _nextId = 1000;

        public void Initialize(IntPtr windowHandle)
        {
            _source = HwndSource.FromHwnd(windowHandle);
            if (_source != null) _source.AddHook(WndProc);
        }

        public void RegisterAll(AppConfig config, Action onBrightUp, Action onBrightDown, Action onTempUp, Action onTempDown, Action onFocusRuler, Action onBreakNow)
        {
            UnregisterAll();
            TryRegister(config.HotkeyBrightnessUp, onBrightUp);
            TryRegister(config.HotkeyBrightnessDown, onBrightDown);
            TryRegister(config.HotkeyTempUp, onTempUp);
            TryRegister(config.HotkeyTempDown, onTempDown);
            TryRegister(config.HotkeyFocusRuler, onFocusRuler);
            TryRegister(config.HotkeyBreakNow, onBreakNow);
        }

        private void TryRegister(string shortcut, Action callback)
        {
            if (_source == null || string.IsNullOrWhiteSpace(shortcut)) return;
            uint modifiers, vk;
            if (!TryParseHotkey(shortcut, out modifiers, out vk)) return;

            int id = _nextId++;
            if (NativeMethods.RegisterHotKey(_source.Handle, id, modifiers, vk))
            {
                _handlers[id] = callback;
            }
        }

        public void UnregisterAll()
        {
            if (_source == null) return;
            foreach (var id in _handlers.Keys)
            {
                NativeMethods.UnregisterHotKey(_source.Handle, id);
            }
            _handlers.Clear();
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == NativeMethods.WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                Action action;
                if (_handlers.TryGetValue(id, out action))
                {
                    if (action != null) action();
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        public static bool TryParseHotkey(string text, out uint modifiers, out uint vk)
        {
            modifiers = 0;
            vk = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;

            var parts = text.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var raw in parts)
            {
                string token = raw.Trim().ToLowerInvariant();
                switch (token)
                {
                    case "alt":
                        modifiers |= 0x0001;
                        break;
                    case "ctrl":
                    case "control":
                        modifiers |= 0x0002;
                        break;
                    case "shift":
                        modifiers |= 0x0004;
                        break;
                    case "win":
                        modifiers |= 0x0008;
                        break;
                    default:
                        Key key;
                        if (Enum.TryParse<Key>(raw.Trim(), true, out key))
                        {
                            vk = (uint)KeyInterop.VirtualKeyFromKey(key);
                        }
                        break;
                }
            }
            return vk != 0;
        }

        public void Dispose()
        {
            UnregisterAll();
            if (_source != null) _source.RemoveHook(WndProc);
        }
    }
}
