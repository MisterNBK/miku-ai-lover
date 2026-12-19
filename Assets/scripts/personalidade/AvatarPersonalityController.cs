using System;
using System.IO;
using UnityEngine;

namespace MikuAssistant.Personality
{
    public class AvatarPersonalityController : MonoBehaviour
    {
        [SerializeField]
        private AvatarPersonality personality =
            new AvatarPersonality();

        public AvatarPersonality CurrentPersonality =>
            personality;

        public string FilePath =>
            Path.Combine(
                Application.persistentDataPath,
                "personality.json"
            );

        private void Awake()
        {
            LoadPersonality();
        }

        public void LoadPersonality()
        {
            try
            {
                if (!File.Exists(FilePath))
                {
                    SavePersonality();
                    return;
                }

                AvatarPersonality loaded =
                    new AvatarPersonality();

                JsonUtility.FromJsonOverwrite(
                    File.ReadAllText(FilePath),
                    loaded
                );

                personality = loaded;

                Debug.Log(
                    "[Personality] Personalidade carregada."
                );
            }
            catch (Exception exception)
            {
                Debug.LogWarning(
                    "[Personality] Erro ao carregar: " +
                    exception.Message
                );

                personality = new AvatarPersonality();
            }
        }

        public void SavePersonality()
        {
            try
            {
                Directory.CreateDirectory(
                    Application.persistentDataPath
                );

                string json = JsonUtility.ToJson(
                    personality,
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
                    File.Move(temporaryPath, FilePath);
                }

                Debug.Log(
                    "[Personality] Personalidade salva."
                );
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "[Personality] Erro ao salvar: " +
                    exception.Message
                );
            }
        }

        public void ResetPersonality()
        {
            personality = new AvatarPersonality();

            SavePersonality();
        }

        public float GetAffectionMultiplier()
        {
            return Mathf.Lerp(
                0.5f,
                1.5f,
                Mathf.Clamp01(personality.affection / 100f)
            );
        }

        public float GetPatienceMultiplier()
        {
            return Mathf.Lerp(
                0.5f,
                1.5f,
                Mathf.Clamp01(personality.patience / 100f)
            );
        }

        public float GetPlayfulnessMultiplier()
        {
            return Mathf.Lerp(
                0.5f,
                1.5f,
                Mathf.Clamp01(personality.playfulness / 100f)
            );
        }

        private void OnApplicationQuit()
        {
            SavePersonality();
        }
    }
}