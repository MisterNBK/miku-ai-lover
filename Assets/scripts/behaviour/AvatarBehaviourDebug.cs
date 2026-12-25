using UnityEngine;
using MikuAssistant.Core;


namespace MikuAssistant.Behaviour
{
    public class AvatarBehaviourDebug : MonoBehaviour
    {   
        [SerializeField]
        private AssistantController assistant;

        [SerializeField]
        private AvatarNeedsController needs;

        [SerializeField]
        private AvatarMoodController mood;

        [SerializeField]
        private bool showDebug = true;

        private void OnGUI()
        {
#if UNITY_EDITOR

            if (!showDebug ||
                needs == null ||
                mood == null)
                return;

            GUILayout.BeginArea(
                new Rect(Mathf.Max(0, (Screen.width - 280) / 2), 10, 280, 440),
                GUI.skin.box
            );

            GUILayout.Label("MIKU - BEHAVIOUR DEBUG");

            GUILayout.Space(10);

            GUILayout.Label("Humor: " + mood.CurrentMood);
            
            if (assistant != null)
{
    GUILayout.Label(
        "Estado: " + assistant.CurrentState
    );
}

            DrawBar("Felicidade", needs.Happiness);
            DrawBar("Energia", needs.Energy);
            DrawBar("Tédio", needs.Boredom);
            DrawBar("Curiosidade", needs.Curiosity);
            DrawBar("Irritação", needs.Irritation);
            DrawBar("Sonolência", needs.Sleepiness);

            GUILayout.Space(10);

            GUILayout.Label(
                $"Inatividade: {needs.IdleTime:F1}s"
            );

            var behaviour = GetComponent<AvatarBehaviourController>();
            var clock = GetComponent<AvatarTimeController>();
            if (clock) GUILayout.Label($"{System.DateTime.Now:HH:mm} • {clock.Current}");
            if (behaviour && behaviour.Actions)
            {
                var actions = behaviour.Actions;
                GUILayout.Label($"Decisão em {behaviour.NextDecisionIn:F0}s • {actions.CurrentAction ?? "Livre"} {actions.Remaining:F1}s");
                GUILayout.BeginHorizontal();
                foreach (var id in new[] { "Reflect", "MusicIdle", "ShortDance" })
                    if (GUILayout.Button(id)) actions.PlayAction(id);
                GUILayout.EndHorizontal();
            }
            GUILayout.EndArea();

#endif
        }

        private void DrawBar(string label, float value)
        {
            GUILayout.Label($"{label}: {value:F1}%");

            Rect rect = GUILayoutUtility.GetRect(
                250f,
                10f
            );

            GUI.Box(rect, "");

            Rect fill = new Rect(
                rect.x,
                rect.y,
                rect.width * Mathf.Clamp01(value / 100f),
                rect.height
            );

            Color previousColor = GUI.color;

            GUI.color = Color.Lerp(
                Color.red,
                Color.cyan,
                value / 100f
            );

            GUI.DrawTexture(
                fill,
                Texture2D.whiteTexture
            );

            GUI.color = previousColor;
        }
    }
}
