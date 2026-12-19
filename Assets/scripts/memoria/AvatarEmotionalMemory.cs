using UnityEngine;
using MikuAssistant.Core;
using MikuAssistant.Interaction;
using MikuAssistant.Behaviour;
using MikuAssistant.Personality;

namespace MikuAssistant.Memory
{
    public class AvatarEmotionalMemory : MonoBehaviour
    {
        [Header("Referências")]

        [SerializeField]
        private AvatarMemoryManager memory;

        [SerializeField]
        private AvatarAffinityController affinity;

        [SerializeField]
        private AvatarInteractionController interaction;

        [SerializeField]
        private AssistantController assistant;

        [SerializeField]
        private AvatarMoodController mood;

        [SerializeField]
        private AvatarNeedsController needs;

        private void OnEnable()
        {
            if (interaction != null)
            {
                interaction.OnAvatarClicked += HandleClick;
                interaction.OnDragStarted += HandleDrag;
            }

            if (assistant != null)
            {
                assistant.OnStateChanged += HandleState;
            }

            if (mood != null)
            {
                mood.OnMoodChanged += HandleMood;
            }
        }

        private void OnDisable()
        {
            if (interaction != null)
            {
                interaction.OnAvatarClicked -= HandleClick;
                interaction.OnDragStarted -= HandleDrag;
            }

            if (assistant != null)
            {
                assistant.OnStateChanged -= HandleState;
            }

            if (mood != null)
            {
                mood.OnMoodChanged -= HandleMood;
            }
        }

        private void HandleClick(AvatarBodyPart part)
        {
            if (memory == null || memory.Data == null)
                return;

            memory.RegisterInteraction();

            switch (part)
            {
                case AvatarBodyPart.Head:

                    memory.Data.headPats++;

                    if (affinity != null &&
                        (needs == null ||
                         needs.Irritation < 60f))
                    {
                        affinity.RegisterPositiveInteraction();
                    }

                    break;

                case AvatarBodyPart.Body:

                    memory.Data.bodyInteractions++;

                    break;

                case AvatarBodyPart.Legs:

                    memory.Data.legInteractions++;

                    break;
            }

            memory.MarkDirty();
        }

        private void HandleDrag()
        {
            if (memory == null || memory.Data == null)
                return;

            memory.RegisterInteraction();

            memory.Data.dragInteractions++;

            memory.MarkDirty();
        }

        private void HandleState(AssistantState state)
        {
            if (memory == null || memory.Data == null)
                return;

            switch (state)
            {
                case AssistantState.Sleeping:

                    memory.Data.sleepCount++;

                    memory.AddMemory(
                        "sleep",
                        "Miku foi dormir.",
                        0f
                    );

                    break;

                case AssistantState.Dancing:

                    memory.Data.danceCount++;

                    memory.AddMemory(
                        "dance",
                        "Miku começou a dançar.",
                        0.8f
                    );

                    break;
            }
        }

        private void HandleMood(AvatarMood newMood)
        {
            if (memory == null || memory.Data == null)
                return;

            float emotionalValue = 0f;

            switch (newMood)
            {
                case AvatarMood.Happy:
                    emotionalValue = 0.7f;
                    break;

                case AvatarMood.Excited:
                    emotionalValue = 1f;
                    break;

                case AvatarMood.Bored:
                    emotionalValue = -0.3f;
                    break;

                case AvatarMood.Annoyed:
                    emotionalValue = -0.8f;
                    break;

                case AvatarMood.Sleepy:
                    emotionalValue = -0.2f;
                    break;

                case AvatarMood.Curious:
                    emotionalValue = 0.5f;
                    break;
            }

            memory.AddMemory(
                "mood",
                "Mudança de humor: " + newMood,
                emotionalValue
            );
        }
    }
}