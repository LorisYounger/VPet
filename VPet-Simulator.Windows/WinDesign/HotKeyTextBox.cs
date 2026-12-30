using LinePutScript.Localization.WPF;
using Panuon.WPF.UI;
using System;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace VPet_Simulator.Windows
{
    /// <summary>
    /// 全局快捷键录入框：聚焦时暂停全局热键，按下组合键录入，失焦时提交生效。
    /// </summary>
    public class HotKeyTextBox : TextBox
    {
        private string _valueOnFocus = "";
        public Action? RecordingStarted { get; set; }
        public event Action<HotKeyTextBox, bool>? HotKeyCommitted;

        public HotKeyTextBox()
        {
            IsReadOnly = true;
            IsUndoEnabled = false;
            Cursor = Cursors.Hand;
            HorizontalContentAlignment = HorizontalAlignment.Center;
            InputMethod.SetIsInputMethodEnabled(this, false);
            TextBoxHelper.SetWatermark(this, "未设置".Translate());
        }

        protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            base.OnGotKeyboardFocus(e);
            _valueOnFocus = Text;
            TextBoxHelper.SetWatermark(this, "请按下快捷键...".Translate());
            RecordingStarted?.Invoke();
        }

        protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            base.OnLostKeyboardFocus(e);
            TextBoxHelper.SetWatermark(this, "未设置".Translate());
            HotKeyCommitted?.Invoke(this, !string.Equals(_valueOnFocus, Text, StringComparison.Ordinal));
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            e.Handled = true;
            Key key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (IsModifierOrIgnored(key))
                return;

            ModifierKeys mods = Keyboard.Modifiers;
            if (Keyboard.IsKeyDown(Key.LWin) || Keyboard.IsKeyDown(Key.RWin))
                mods |= ModifierKeys.Windows;

            if (mods == ModifierKeys.None && key is Key.Back or Key.Delete or Key.Escape)
            {
                if (key == Key.Escape && string.IsNullOrEmpty(Text))
                    Keyboard.ClearFocus();
                else
                    Text = "";
                return;
            }

            if (mods == ModifierKeys.None && !IsAllowedSingleKey(key))
                return;

            if (KeyInterop.VirtualKeyFromKey(key) == 0)
                return;

            Text = Format(mods, key);
        }

        private static bool IsModifierOrIgnored(Key key) => key is
            Key.None or Key.LeftCtrl or Key.RightCtrl or
            Key.LeftAlt or Key.RightAlt or
            Key.LeftShift or Key.RightShift or
            Key.LWin or Key.RWin or
            Key.DeadCharProcessed or Key.ImeProcessed or Key.System;

        private static bool IsAllowedSingleKey(Key key) => key is >= Key.F1 and <= Key.F12;

        public static string Format(ModifierKeys mods, Key key)
        {
            var sb = new StringBuilder();
            if (mods.HasFlag(ModifierKeys.Control)) sb.Append("Ctrl+");
            if (mods.HasFlag(ModifierKeys.Alt)) sb.Append("Alt+");
            if (mods.HasFlag(ModifierKeys.Shift)) sb.Append("Shift+");
            if (mods.HasFlag(ModifierKeys.Windows)) sb.Append("Win+");
            sb.Append(FormatKeyName(key));
            return sb.ToString();
        }

        public static bool TryParse(string? text, out uint modifiers, out uint virtualKey)
        {
            modifiers = 0;
            virtualKey = 0;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            string[] parts = text.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 0)
                return false;

            uint mods = 0;
            for (int i = 0; i < parts.Length - 1; i++)
            {
                switch (parts[i].ToUpperInvariant())
                {
                    case "CTRL":
                        mods |= Win32.User32.MOD_CONTROL;
                        break;
                    case "ALT":
                        mods |= Win32.User32.MOD_ALT;
                        break;
                    case "SHIFT":
                        mods |= Win32.User32.MOD_SHIFT;
                        break;
                    case "WIN":
                        mods |= Win32.User32.MOD_WIN;
                        break;
                    default:
                        return false;
                }
            }

            if (!TryParseKeyName(parts[^1], out Key key) || IsModifierOrIgnored(key))
                return false;
            if (mods == 0 && !IsAllowedSingleKey(key))
                return false;

            int vk = KeyInterop.VirtualKeyFromKey(key);
            if (vk == 0)
                return false;

            modifiers = mods | Win32.User32.MOD_NOREPEAT;
            virtualKey = (uint)vk;
            return true;
        }

        private static string FormatKeyName(Key key) => key switch
        {
            >= Key.D0 and <= Key.D9 => ((char)('0' + (key - Key.D0))).ToString(),
            Key.Return => "Enter",
            Key.Prior => "PageUp",
            Key.Next => "PageDown",
            Key.Snapshot => "PrintScreen",
            Key.Oem3 => "`",
            Key.OemMinus => "-",
            Key.OemPlus => "=",
            Key.OemOpenBrackets => "[",
            Key.Oem6 => "]",
            Key.Oem5 => "\\",
            Key.Oem1 => ";",
            Key.OemQuotes => "'",
            Key.OemComma => ",",
            Key.OemPeriod => ".",
            Key.OemQuestion => "/",
            _ => key.ToString()
        };

        private static bool TryParseKeyName(string name, out Key key)
        {
            if (name.Length == 1 && name[0] >= '0' && name[0] <= '9')
            {
                key = Key.D0 + (name[0] - '0');
                return true;
            }
            switch (name)
            {
                case "`": key = Key.Oem3; return true;
                case "-": key = Key.OemMinus; return true;
                case "=": key = Key.OemPlus; return true;
                case "[": key = Key.OemOpenBrackets; return true;
                case "]": key = Key.Oem6; return true;
                case "\\": key = Key.Oem5; return true;
                case ";": key = Key.Oem1; return true;
                case "'": key = Key.OemQuotes; return true;
                case ",": key = Key.OemComma; return true;
                case ".": key = Key.OemPeriod; return true;
                case "/": key = Key.OemQuestion; return true;
            }
            return Enum.TryParse(name, ignoreCase: true, out key);
        }
    }
}
