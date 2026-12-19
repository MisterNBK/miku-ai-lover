using UnityEngine;
using System;
using System.IO;

namespace MikuAssistant.Settings
{
    public class SettingsManager : MonoBehaviour
    {
        public static SettingsManager Instance
        {
            get;
            private set;
        }

        public AssistantSettings CurrentSettings
        {
            get;
            private set;
        }

        public bool HasSavedSettings
        {
            get;
            private set;
        }

        public event Action OnSettingsLoaded;
        public event Action OnSettingsSaved;

        public string FilePath =>
            Path.Combine(
                Application.persistentDataPath,
                "settings.json"
            );

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            LoadSettings();
        }

        public void LoadSettings()
        {
            HasSavedSettings = false;
            CurrentSettings = new AssistantSettings();

            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath);

                    if (string.IsNullOrWhiteSpace(json))
                        throw new Exception("JSON vazio.");

                    JsonUtility.FromJsonOverwrite(
                        json,
                        CurrentSettings
                    );

                    if (CurrentSettings.avatar == null ||
                        CurrentSettings.desktop == null ||
                        CurrentSettings.audio == null ||
                        CurrentSettings.personality == null)
                    {
                        throw new Exception(
                            "Configurações inválidas."
                        );
                    }

                    HasSavedSettings = true;

                    Debug.Log(
                        "[Settings] Configurações carregadas."
                    );
                }
                else
                {
                    Debug.Log(
                        "[Settings] Primeira execução."
                    );
                }
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "[Settings] Erro ao carregar: " +
                    exception.Message
                );

                try
                {
                    if (File.Exists(FilePath))
                    {
                        File.Copy(
                            FilePath,
                            FilePath + ".corrupted",
                            true
                        );
                    }
                }
                catch (Exception backupException)
                {
                    Debug.LogWarning(
                        backupException.Message
                    );
                }

                CurrentSettings = new AssistantSettings();
                HasSavedSettings = false;
            }

            OnSettingsLoaded?.Invoke();
        }

        public void SaveSettings()
        {
            if (CurrentSettings == null)
                return;

            try
            {
                Directory.CreateDirectory(
                    Application.persistentDataPath
                );

                string json = JsonUtility.ToJson(
                    CurrentSettings,
                    true
                );

                string temporaryPath = FilePath + ".tmp";

                File.WriteAllText(temporaryPath, json);

                if (File.Exists(FilePath))
                {
                    File.Replace(
                        temporaryPath,
                        FilePath,
                        null
                    );
                }
                else
                {
                    File.Move(
                        temporaryPath,
                        FilePath
                    );
                }

                HasSavedSettings = true;

                Debug.Log(
                    "[Settings] Configurações salvas."
                );

                OnSettingsSaved?.Invoke();
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "[Settings] Erro ao salvar: " +
                    exception.Message
                );
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}