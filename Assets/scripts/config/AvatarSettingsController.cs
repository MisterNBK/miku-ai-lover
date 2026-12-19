using UnityEngine;
using MikuAssistant.Avatar;
using MikuAssistant.Desktop;

namespace MikuAssistant.Settings
{
    public class AvatarSettingsController : MonoBehaviour
    {
        [Header("Referências")]

        [SerializeField]
        private SettingsManager settingsManager;

        [SerializeField]
        private Transform positionRoot;

        [SerializeField]
        private Transform modelRoot;

        [SerializeField]
        private AvatarLookController lookController;

        [SerializeField]
        private DesktopWindowController windowController;

        [Header("Salvamento automático")]

        [SerializeField]
        private float autoSaveInterval = 3f;

        private float saveTimer;
        private bool initialized;

        private Vector3 defaultPosition;
        private Vector3 defaultScale;
        private Quaternion defaultRotation;

        private bool defaultFollowCursor;
        private bool defaultAlwaysOnTop;

        private void Start()
        {
            if (settingsManager == null)
                settingsManager = SettingsManager.Instance;

            if (settingsManager == null ||
                positionRoot == null ||
                modelRoot == null ||
                lookController == null ||
                windowController == null)
            {
                Debug.LogError(
                    "[Settings] Referências não configuradas."
                );

                enabled = false;
                return;
            }

            defaultPosition = positionRoot.position;
            defaultScale = modelRoot.localScale;
            defaultRotation = modelRoot.localRotation;

            defaultFollowCursor =
                lookController.FollowCursorEnabled;

            defaultAlwaysOnTop =
                windowController.AlwaysOnTopEnabled;

            if (settingsManager.HasSavedSettings)
            {
                ApplySettings();
            }
            else
            {
                CaptureSettings();
                settingsManager.SaveSettings();
            }

            initialized = true;
        }

        private void Update()
        {
            if (!initialized)
                return;

            saveTimer += Time.unscaledDeltaTime;

            if (saveTimer >= autoSaveInterval)
            {
                saveTimer = 0f;

                SaveIfChanged();
            }
        }

        public void ApplySettings()
        {
            AssistantSettings settings =
                settingsManager.CurrentSettings;

            positionRoot.position =
                settings.avatar.position;

            modelRoot.localScale =
                settings.avatar.scale;

            modelRoot.localRotation =
                Quaternion.Euler(
                    settings.avatar.rotation
                );

            lookController.SetFollowCursor(
                settings.avatar.followCursor
            );

            windowController.SetAlwaysOnTop(
                settings.desktop.alwaysOnTop
            );

            Debug.Log(
                "[Settings] Preferências aplicadas."
            );
        }

        public void CaptureSettings()
        {
            AssistantSettings settings =
                settingsManager.CurrentSettings;

            settings.avatar.position =
                positionRoot.position;

            settings.avatar.scale =
                modelRoot.localScale;

            settings.avatar.rotation =
                modelRoot.localEulerAngles;

            settings.avatar.followCursor =
                lookController.FollowCursorEnabled;

            settings.desktop.alwaysOnTop =
                windowController.AlwaysOnTopEnabled;
        }

        private bool HasChanged()
        {
            AssistantSettings settings =
                settingsManager.CurrentSettings;

            return
                Vector3.Distance(
                    settings.avatar.position,
                    positionRoot.position
                ) > 0.001f ||

                Vector3.Distance(
                    settings.avatar.scale,
                    modelRoot.localScale
                ) > 0.001f ||

                Quaternion.Angle(
                    Quaternion.Euler(
                        settings.avatar.rotation
                    ),
                    modelRoot.localRotation
                ) > 0.1f ||

                settings.avatar.followCursor !=
                    lookController.FollowCursorEnabled ||

                settings.desktop.alwaysOnTop !=
                    windowController.AlwaysOnTopEnabled;
        }

        public void SaveIfChanged()
        {
            if (!initialized || !HasChanged())
                return;

            SaveNow();
        }

        public void SaveNow()
        {
            if (settingsManager == null)
                return;

            CaptureSettings();
            settingsManager.SaveSettings();
        }

        public void ResetSettings()
        {
            if (!initialized)
                return;

            positionRoot.position = defaultPosition;
            modelRoot.localScale = defaultScale;
            modelRoot.localRotation = defaultRotation;

            lookController.SetFollowCursor(
                defaultFollowCursor
            );

            windowController.SetAlwaysOnTop(
                defaultAlwaysOnTop
            );

            SaveNow();

            Debug.Log(
                "[Settings] Preferências restauradas."
            );
        }

        private void OnApplicationQuit()
        {
            SaveIfChanged();
        }
    }
}