using UnityEngine;
using MikuAssistant.Core;

namespace MikuAssistant.Animation
{
    public class AvatarAnimationController
        : MonoBehaviour
    {
        [SerializeField]
        private AssistantController assistant;

        [SerializeField]
        private Animator animator;

        private void OnEnable()
        {
            if (assistant != null)
            {
                assistant.OnStateChanged +=
                    HandleStateChanged;
            }
        }

        private void Start()
        {
            if (assistant != null)
            {
                HandleStateChanged(
                    assistant.CurrentState
                );
            }
        }

        private void OnDisable()
        {
            if (assistant != null)
            {
                assistant.OnStateChanged -=
                    HandleStateChanged;
            }
        }

        private void HandleStateChanged(
            AssistantState state)
        {
            if (animator == null)
                return;

            animator.SetInteger(
                "State",
                (int)state
            );
        }
    }
}