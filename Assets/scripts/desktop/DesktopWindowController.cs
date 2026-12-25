using System;
using System.Collections;
using UnityEngine;

namespace MikuAssistant.Desktop
{
    public class DesktopWindowController : MonoBehaviour
    {
        [Header("Configuração da janela")]

        [SerializeField]
        private bool borderless = true;

        [SerializeField]
        private bool alwaysOnTop = true;

        [SerializeField]
        private int windowWidth = 1280;

        [SerializeField]
        private int windowHeight = 720;

        public IntPtr WindowHandle { get; private set; }

        public bool IsReady { get; private set; }

        public bool AlwaysOnTopEnabled => alwaysOnTop;

        // O player pode deixar de receber WM_MOUSEMOVE quando o clique atravessa a janela.
        public bool TryGetCursorPosition(out Vector2 position)
        {
            position = default;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            if (!IsReady || !WindowsNative.GetCursorPos(out var point) ||
                !WindowsNative.ScreenToClient(WindowHandle, ref point) ||
                !WindowsNative.GetClientRect(WindowHandle, out var rect) ||
                rect.Right <= 0 || rect.Bottom <= 0)
                return false;

            position = new Vector2(
                point.X * (float)Screen.width / rect.Right,
                (rect.Bottom - 1 - point.Y) * (float)Screen.height / rect.Bottom);
            return true;
#else
            return false;
#endif
        }

public void ToggleAlwaysOnTop()
{
    SetAlwaysOnTop(!alwaysOnTop);
}
        private IEnumerator Start()
        {
            Application.runInBackground = true;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR

            Screen.SetResolution(
                windowWidth,
                windowHeight,
                FullScreenMode.Windowed
            );

            yield return new WaitForSecondsRealtime(0.5f);

            for (int i = 0; i < 120; i++)
            {
                WindowHandle = WindowsNative.GetActiveWindow();

                if (WindowHandle != IntPtr.Zero)
                    break;

                yield return null;
            }

            if (WindowHandle == IntPtr.Zero)
            {
                Debug.LogError(
                    "[Desktop] Janela não encontrada."
                );

                yield break;
            }

            ApplyWindowStyle();
            SetAlwaysOnTop(alwaysOnTop);

            IsReady = true;

            Debug.Log("[Desktop] Janela inicializada!");

#else

            Debug.Log(
                "[Desktop] Integração nativa desativada no Editor."
            );

            yield break;

#endif
        }

        private void ApplyWindowStyle()
        {
            if (!borderless)
                return;

            int style = WindowsNative.GetWindowLong(
                WindowHandle,
                WindowsNative.GWL_STYLE
            );

            style &= ~WindowsNative.WS_CAPTION;
            style &= ~WindowsNative.WS_THICKFRAME;

            WindowsNative.SetWindowLong(
                WindowHandle,
                WindowsNative.GWL_STYLE,
                style
            );

            WindowsNative.SetWindowPos(
                WindowHandle,
                IntPtr.Zero,
                0, 0, 0, 0,
                WindowsNative.SWP_NOMOVE |
                WindowsNative.SWP_NOSIZE |
                WindowsNative.SWP_NOZORDER |
                WindowsNative.SWP_NOACTIVATE |
                WindowsNative.SWP_FRAMECHANGED
            );
        }

        public void SetAlwaysOnTop(bool enabled)
        {
            alwaysOnTop = enabled;

            if (WindowHandle == IntPtr.Zero)
                return;

            WindowsNative.SetWindowPos(
                WindowHandle,
                enabled
                    ? WindowsNative.HWND_TOPMOST
                    : WindowsNative.HWND_NOTOPMOST,
                0, 0, 0, 0,
                WindowsNative.SWP_NOMOVE |
                WindowsNative.SWP_NOSIZE |
                WindowsNative.SWP_NOACTIVATE
            );
        }
    }
}
