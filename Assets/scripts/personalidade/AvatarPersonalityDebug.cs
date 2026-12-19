using System;
using UnityEngine;
using MikuAssistant.Memory;

namespace MikuAssistant.Personality
{
    public class AvatarPersonalityDebug : MonoBehaviour
    {
        [SerializeField]
        private AvatarPersonalityController personality;

        [SerializeField]
        private AvatarAffinityController affinity;

        [SerializeField]
        private AvatarMemoryManager memory;

        [SerializeField]
        private bool showDebug = true;

        private void OnGUI()
        {
#if UNITY_EDITOR

            if (!showDebug ||
                personality == null ||
                affinity == null ||
                memory == null ||
                memory.Data == null)
                return;

            AvatarMemoryData data = memory.Data;

            GUILayout.BeginArea(
                new Rect(
                    Screen.width - 290,
                    10,
                    280,
                    420
                ),
                GUI.skin.box
            );

            GUILayout.Label(
                "MIKU - PERSONALITY DEBUG"
            );

            GUILayout.Space(8);

            GUILayout.Label(
                "Nome: " +
                personality.CurrentPersonality.characterName
            );

            GUILayout.Label(
                $"Afinidade: {affinity.Affinity:F2}%"
            );

            Rect bar = GUILayoutUtility.GetRect(
                250f,
                12f
            );

            GUI.Box(bar, "");

            Color previousColor = GUI.color;

            GUI.color = Color.cyan;

            GUI.DrawTexture(
                new Rect(
                    bar.x,
                    bar.y,
                    bar.width * affinity.Affinity / 100f,
                    bar.height
                ),
                Texture2D.whiteTexture
            );

            GUI.color = previousColor;

            GUILayout.Label(
                "Nível: " + affinity.CurrentLevel
            );

            GUILayout.Space(10);

            GUILayout.Label("MEMÓRIA PERSISTENTE");

            GUILayout.Label(
                "Sessões: " + data.totalSessions
            );

            GUILayout.Label(
                "Interações: " + data.totalInteractions
            );

            GUILayout.Label(
                "Carinhos: " + data.headPats
            );

            GUILayout.Label(
                "Arrastes: " + data.dragInteractions
            );

            GUILayout.Label(
                "Vezes que dormiu: " + data.sleepCount
            );

            GUILayout.Label(
                "Vezes que dançou: " + data.danceCount
            );

            GUILayout.Label(
                "Memórias recentes: " +
                data.recentMemories.Count
            );

            TimeSpan usage = TimeSpan.FromSeconds(
                data.totalUsageSeconds
            );

            GUILayout.Label(
                $"Tempo total: " +
                $"{(int)usage.TotalHours}h " +
                $"{usage.Minutes}m " +
                $"{usage.Seconds}s"
            );

            GUILayout.Space(10);

            if (GUILayout.Button("Salvar memória"))
            {
                memory.SaveMemory();
            }

            if (GUILayout.Button("Salvar personalidade"))
            {
                personality.SavePersonality();
            }

            GUILayout.EndArea();

#endif
        }
    }
}