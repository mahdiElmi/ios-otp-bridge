using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;

namespace OtpBridge
{
    public static class InputInjector
    {
        private const uint INPUT_KEYBOARD = 1;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const uint KEYEVENTF_UNICODE = 0x0004;

        private const int VK_SHIFT = 0x10;
        private const int VK_CONTROL = 0x11;
        private const int VK_MENU = 0x12; // Alt
        private const int VK_LWIN = 0x5B;
        private const int VK_RWIN = 0x5C;
        private const ushort VK_V = 0x56;

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public uint type;
            public InputUnion U;
        }

        [StructLayout(LayoutKind.Explicit)]
        private struct InputUnion
        {
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
            [FieldOffset(0)] public HARDWAREINPUT hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct KEYBDINPUT
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct HARDWAREINPUT
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        public static void WaitForModifiersReleased(int maxWaitMs)
        {
            int waited = 0;
            while (waited < maxWaitMs)
            {
                bool anyHeld =
                    (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0 ||
                    (GetAsyncKeyState(VK_MENU) & 0x8000) != 0 ||
                    (GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0 ||
                    (GetAsyncKeyState(VK_LWIN) & 0x8000) != 0 ||
                    (GetAsyncKeyState(VK_RWIN) & 0x8000) != 0;

                if (!anyHeld) break;
                Thread.Sleep(15);
                waited += 15;
            }
        }

        public static bool TypeUnicodeText(string text, int charDelayMs, bool waitModifiers)
        {
            if (string.IsNullOrEmpty(text)) return false;

            if (waitModifiers)
            {
                WaitForModifiersReleased(500);
            }
            else
            {
                Thread.Sleep(25);
            }

            int inputSize = Marshal.SizeOf(typeof(INPUT));
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                INPUT[] pair = new INPUT[2];

                pair[0].type = INPUT_KEYBOARD;
                pair[0].U.ki.wVk = 0;
                pair[0].U.ki.wScan = ch;
                pair[0].U.ki.dwFlags = KEYEVENTF_UNICODE;

                pair[1].type = INPUT_KEYBOARD;
                pair[1].U.ki.wVk = 0;
                pair[1].U.ki.wScan = ch;
                pair[1].U.ki.dwFlags = KEYEVENTF_UNICODE | KEYEVENTF_KEYUP;

                uint sent = SendInput(2, pair, inputSize);
                if (sent != 2) return false;

                if (i < text.Length - 1 && charDelayMs > 0)
                {
                    Thread.Sleep(charDelayMs);
                }
            }
            return true;
        }

        public static void PasteViaClipboardPreserving(string text, System.Windows.Threading.Dispatcher uiDispatcher, bool waitModifiers)
        {
            if (string.IsNullOrEmpty(text)) return;

            if (waitModifiers)
            {
                WaitForModifiersReleased(500);
            }

            string previousText = null;
            bool hadText = false;

            uiDispatcher.Invoke(new Action(delegate
            {
                try
                {
                    if (Clipboard.ContainsText())
                    {
                        previousText = Clipboard.GetText();
                        hadText = true;
                    }
                    Clipboard.SetText(text);
                }
                catch
                {
                }
            }));

            Thread.Sleep(35);
            SendCtrlV();
            Thread.Sleep(220);

            if (hadText && previousText != null)
            {
                uiDispatcher.Invoke(new Action(delegate
                {
                    try
                    {
                        if (Clipboard.ContainsText() && Clipboard.GetText() == text)
                        {
                            Clipboard.SetText(previousText);
                        }
                    }
                    catch
                    {
                    }
                }));
            }
        }

        private static void SendCtrlV()
        {
            int inputSize = Marshal.SizeOf(typeof(INPUT));
            INPUT[] inputs = new INPUT[4];

            inputs[0].type = INPUT_KEYBOARD;
            inputs[0].U.ki.wVk = (ushort)VK_CONTROL;

            inputs[1].type = INPUT_KEYBOARD;
            inputs[1].U.ki.wVk = VK_V;

            inputs[2].type = INPUT_KEYBOARD;
            inputs[2].U.ki.wVk = VK_V;
            inputs[2].U.ki.dwFlags = KEYEVENTF_KEYUP;

            inputs[3].type = INPUT_KEYBOARD;
            inputs[3].U.ki.wVk = (ushort)VK_CONTROL;
            inputs[3].U.ki.dwFlags = KEYEVENTF_KEYUP;

            SendInput(4, inputs, inputSize);
        }
    }
}
