using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace MikuAssistant.Memory
{
    public class AvatarMemoryManager : MonoBehaviour
    {
        [Header("Configurações")]

        [SerializeField]
        private float autoSaveInterval = 30f;

        [SerializeField]
        private int maxRecentMemories = 100;

        private float saveTimer;
        private bool dirty;

        public AvatarMemoryData Data
        {
            get;
            private set;
        }

        public string FilePath =>
            Path.Combine(
                Application.persistentDataPath,
                "memory.json"
            );

        private void Awake()
        {
            LoadMemory();

            Data.totalSessions++;

            if (string.IsNullOrEmpty(Data.firstMeeting))
            {
                Data.firstMeeting =
                    DateTime.UtcNow.ToString("o");
            }

            SaveMemory();
        }

        private void Update()
        {
            if (Data == null)
                return;

            Data.totalUsageSeconds +=
                Time.unscaledDeltaTime;

            dirty = true;

            saveTimer += Time.unscaledDeltaTime;

            if (saveTimer >= autoSaveInterval)
            {
                saveTimer = 0f;

                if (dirty)
                    SaveMemory();
            }
        }

        public void LoadMemory()
        {
            Data = new AvatarMemoryData();

            try
            {
                if (!File.Exists(FilePath))
                {
                    Debug.Log(
                        "[Memory] Nova memória criada."
                    );

                    return;
                }

                JsonUtility.FromJsonOverwrite(
                    File.ReadAllText(FilePath),
                    Data
                );

                if (Data.recentMemories == null)
                {
                    Data.recentMemories =
                        new List<EmotionalMemoryRecord>();
                }

                Data.affinity =
                    Mathf.Clamp(Data.affinity, 0f, 100f);

                Debug.Log(
                    "[Memory] Memórias carregadas."
                );
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "[Memory] Erro ao carregar: " +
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

                Data = new AvatarMemoryData();
            }
        }

        public void AddMemory(
            string type,
            string description,
            float emotionalValue)
        {
            if (Data == null)
                return;

            Data.recentMemories.Add(
                new EmotionalMemoryRecord
                {
                    timestamp =
                        DateTime.UtcNow.ToString("o"),

                    type = type,
                    description = description,
                    emotionalValue = emotionalValue
                }
            );

            int limit = Mathf.Max(1, maxRecentMemories);

            while (Data.recentMemories.Count > limit)
            {
                Data.recentMemories.RemoveAt(0);
            }

            dirty = true;
        }

        public void RegisterInteraction()
        {
            Data.totalInteractions++;

            Data.lastInteraction =
                DateTime.UtcNow.ToString("o");

            dirty = true;
        }

        public void MarkDirty()
        {
            dirty = true;
        }

        public void SaveMemory()
        {
            if (Data == null)
                return;

            try
            {
                Directory.CreateDirectory(
                    Application.persistentDataPath
                );

                string json =
                    JsonUtility.ToJson(Data, true);

                string temporaryPath = FilePath + ".tmp";

                File.WriteAllText(
                    temporaryPath,
                    json
                );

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

                dirty = false;

                Debug.Log("[Memory] Memórias salvas.");
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "[Memory] Erro ao salvar: " +
                    exception.Message
                );
            }
        }

        private void OnApplicationQuit()
        {
            SaveMemory();
        }
    }
}