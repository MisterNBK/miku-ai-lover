using UnityEngine;
using MikuAssistant.Interaction;
using static MikuAssistant.Desktop.WindowsNative;

namespace MikuAssistant.Desktop
{
    [DisallowMultipleComponent]
    public class DesktopClickThroughController : MonoBehaviour
    {
        [SerializeField] private DesktopWindowController window;
        [SerializeField] private AvatarInteractionController interaction;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private bool warned;

        private void LateUpdate()
        {
            if (!window || !window.IsReady) return;

            bool passThrough = interaction && interaction.isActiveAndEnabled &&
                !interaction.HoldingAvatar && !interaction.MenuOpen &&
                Time.frameCount > interaction.BlockThroughFrame &&
                window.TryGetCursorPosition(out var cursor) &&
                !interaction.IsOverChat(cursor) &&
                !interaction.IsOverAvatar(cursor);
            Apply(passThrough);
        }

        private void OnDisable()
        {
            if (window && window.IsReady) Apply(false);
        }

        private void Apply(bool passThrough)
        {
            var handle = window.WindowHandle;
            int style = GetWindowLong(handle, GWL_EXSTYLE);
            // A transparência visual e a ordem das janelas pertencem aos outros controladores.
            int next = passThrough && (style & WS_EX_LAYERED) != 0
                ? style | WS_EX_TRANSPARENT
                : style & ~WS_EX_TRANSPARENT;
            if (next == style) return;

            if (SetWindowLong(handle, GWL_EXSTYLE, next) == 0 && !warned)
            {
                warned = true;
                Debug.LogWarning("[Desktop] Falha ao atualizar click-through: " +
                    System.Runtime.InteropServices.Marshal.GetLastWin32Error());
            }
        }
#endif
    }
}
