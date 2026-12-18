using System;
using UnityEngine;

namespace MikuAssistant.Core
{
    public class AssistantDebug : MonoBehaviour
    {
        [SerializeField]
        private AssistantController assistant;

        private void Awake()
        {
            if (assistant == null)
            {
                assistant = GetComponent<AssistantController>();
            }

            Debug.Log("[DEBUG] Awake executado!");
        }

        private void Start()
        {
            Debug.Log("[DEBUG] Menu inicializado!");

            if (assistant == null)
            {
                Debug.LogError(
                    "[DEBUG] AssistantController nao encontrado!"
                );
            }
        }

        private void OnGUI()
        {
            GUI.depth = -100;
            GUI.color = Color.white;
            GUI.enabled = true;

            GUI.Box(
                new Rect(20, 20, 260, 380),
                "Assistant Debug"
            );

            if (assistant == null)
            {
                GUI.Label(
                    new Rect(30, 55, 240, 30),
                    "Assistant nao encontrado!"
                );

                return;
            }

            GUI.Label(
                new Rect(30, 55, 240, 30),
                "Estado: " + assistant.CurrentState
            );

            int y = 90;

            foreach (AssistantState state in
                Enum.GetValues(typeof(AssistantState)))
            {
                if (GUI.Button(
                    new Rect(30, y, 240, 32),
                    state.ToString()))
                {
                    assistant.SetState(state);

                    Debug.Log(
                        "[DEBUG] Estado selecionado: " + state
                    );
                }

                y += 38;
            }
        }
    }
}