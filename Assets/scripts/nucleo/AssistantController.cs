using System;
using UnityEngine;

namespace MikuAssistant.Core
{
    public class AssistantController : MonoBehaviour
    {
        public AssistantState CurrentState
        {
            get;
            private set;
        } = AssistantState.Idle;

        public event Action<AssistantState>
            OnStateChanged;

        private void Start()
        {
            Application.targetFrameRate = 30;
            Application.runInBackground = true;

            Debug.Log("Assistente inicializada!");
        }

        public void SetState(AssistantState newState)
        {
            if (CurrentState == newState)
                return;

            CurrentState = newState;

            Debug.Log(
                $"Novo estado: {CurrentState}"
            );

            OnStateChanged?.Invoke(newState);
        }

        public void ReturnToIdle()
        {
            SetState(AssistantState.Idle);
        }
    }
}