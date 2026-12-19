using System;
using System.Collections;
using UnityEngine;

namespace MikuAssistant.Desktop
{
    public class DesktopTransparencyController : MonoBehaviour
    {
        [Header("Referências")]

        [SerializeField]
        private DesktopWindowController windowController;

        [SerializeField]
        private Camera mainCamera;

        [Header("Transparência")]

        [SerializeField]
        private bool transparencyEnabled = true;

        private Color originalColor;
        private CameraClearFlags originalClearFlags;

        private IEnumerator Start()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR

            if (windowController == null || mainCamera == null)
            {
                Debug.LogError(
                    "[Desktop] Referências não configuradas."
                );

                yield break;
            }

            float timeout = Time.realtimeSinceStartup + 10f;

            while (!windowController.IsReady)
            {
                if (Time.realtimeSinceStartup > timeout)
                {
                    Debug.LogError(
                        "[Desktop] Janela não inicializada."
                    );

                    yield break;
                }

                yield return null;
            }

            originalColor = mainCamera.backgroundColor;
            originalClearFlags = mainCamera.clearFlags;

            SetTransparency(transparencyEnabled);

#else

            yield break;

#endif
        }

        public void SetTransparency(bool enabled)
        {
            transparencyEnabled = enabled;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR

            if (windowController == null ||
                !windowController.IsReady ||
                mainCamera == null)
                return;

            IntPtr hwnd = windowController.WindowHandle;

            int style = WindowsNative.GetWindowLong(
                    hwnd,
                WindowsNative.GWL_EXSTYLE
            );

            // Remove o estilo utilizado pelo Color Key.
            if (enabled)
{
    style |= WindowsNative.WS_EX_LAYERED;
}
else
{
    style &= ~WindowsNative.WS_EX_LAYERED;
}

WindowsNative.SetWindowLong(
    hwnd,
    WindowsNative.GWL_EXSTYLE,
    style
);

            WindowsNative.MARGINS margins =
                new WindowsNative.MARGINS
                {
                    Left = enabled ? -1 : 0,
                    Right = enabled ? -1 : 0,
                    Top = enabled ? -1 : 0,
                    Bottom = enabled ? -1 : 0
                };

            int result =
                WindowsNative.DwmExtendFrameIntoClientArea(
                    hwnd,
                    ref margins
                );

            if (result != 0)
            {
                Debug.LogError(
                    $"[Desktop] Falha no DWM: 0x{result:X8}"
                );

                return;
            }

            if (enabled)
            {
                mainCamera.clearFlags =
                    CameraClearFlags.SolidColor;

                mainCamera.backgroundColor =
                    new Color(0f, 0f, 0f, 0f);

                mainCamera.allowHDR = false;
                mainCamera.allowMSAA = false;

                Debug.Log(
                    "[Desktop] Transparência DWM solicitada!"
                );
            }
            else
            {
                mainCamera.clearFlags = originalClearFlags;
                mainCamera.backgroundColor = originalColor;

                Debug.Log(
                    "[Desktop] Transparência desativada!"
                );
            }

#endif
        }
    }
}