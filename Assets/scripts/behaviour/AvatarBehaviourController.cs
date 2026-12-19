using UnityEngine;
using VRM;
using MikuAssistant.Core;
using MikuAssistant.Interaction;

namespace MikuAssistant.Behaviour
{
    public class AvatarBehaviourController : MonoBehaviour
    {
        [Header("Referências")]

        [SerializeField]
        private AssistantController assistant;

        [SerializeField]
        private AvatarNeedsController needs;

        [SerializeField]
        private AvatarMoodController mood;

        [SerializeField]
        private AvatarExpressionController expressions;

        [SerializeField]
        private AvatarInteractionController interaction;

        [Header("Comportamento autônomo")]

        [SerializeField]
        private bool autonomousEnabled = true;

        [SerializeField]
        private float minDecisionInterval = 15f;

        [SerializeField]
        private float maxDecisionInterval = 35f;

        [SerializeField]
        private float minimumIdleTime = 10f;

        [Header("Sono")]

        [SerializeField]
        private float sleepEnergyThreshold = 20f;

        [SerializeField]
        private float wakeEnergyThreshold = 95f;

        [SerializeField]
        private float sleepIdleTime = 300f;

        private float nextDecisionTime;
        private bool automaticSleep;

        private void Start()
        {
            ScheduleDecision();
        }

        private void OnEnable()
        {
            if (interaction != null)
            {
                interaction.OnAvatarClicked += HandleClick;
                interaction.OnDragStarted += WakeUp;
            }
        }

        private void OnDisable()
        {
            if (interaction != null)
            {
                interaction.OnAvatarClicked -= HandleClick;
                interaction.OnDragStarted -= WakeUp;
            }
        }

        private void Update()
        {
            if (!autonomousEnabled ||
                assistant == null ||
                needs == null ||
                mood == null ||
                expressions == null)
                return;

            if (assistant.CurrentState == AssistantState.Sleeping)
            {
                if (automaticSleep &&
                    needs.Energy >= wakeEnergyThreshold)
                {
                    WakeUp();
                }

                return;
            }

            automaticSleep = false;

            if (assistant.CurrentState != AssistantState.Idle)
                return;

            bool exhausted = needs.Energy <= 5f;

bool tiredAndIdle =
    needs.Energy <= sleepEnergyThreshold &&
    needs.IdleTime >= sleepIdleTime;

if (exhausted || tiredAndIdle)
{
    Sleep();
    return;
}
            if (Time.unscaledTime < nextDecisionTime)
                return;

            if (needs.IdleTime < minimumIdleTime)
                return;

            if (expressions.CurrentExpression != BlendShapePreset.Neutral)
                return;

            ExecuteBehaviour();

            ScheduleDecision();
        }

        private void ExecuteBehaviour()
        {
            switch (mood.CurrentMood)
            {
                case AvatarMood.Happy:

                    if (Random.value <= 0.4f)
                    {
                        expressions.PlayExpression(
                            BlendShapePreset.Joy,
                            0.5f,
                            2f
                        );

                        Debug.Log("[Behaviour] Sorriso espontâneo");
                    }

                    break;

                case AvatarMood.Excited:

                    expressions.PlayExpression(
                        BlendShapePreset.Joy,
                        1f,
                        3f
                    );

                    break;

                case AvatarMood.Bored:

                    expressions.PlayExpression(
                        BlendShapePreset.Sorrow,
                        0.5f,
                        3f
                    );

                    Debug.Log("[Behaviour] Miku está entediada");

                    break;

                case AvatarMood.Annoyed:

                    expressions.PlayExpression(
                        BlendShapePreset.Angry,
                        0.6f,
                        2f
                    );

                    break;

                case AvatarMood.Sleepy:

                    expressions.PlayExpression(
                        BlendShapePreset.Sorrow,
                        0.3f,
                        2f
                    );

                    break;

                case AvatarMood.Curious:

                    expressions.PlayExpression(
                        BlendShapePreset.Fun,
                        0.5f,
                        2f
                    );

                    break;
            }
        }

        private void Sleep()
        {
            automaticSleep = true;

            expressions.StopExpression();

            assistant.SetState(AssistantState.Sleeping);

            Debug.Log("[Behaviour] Miku foi dormir");
        }

        private void WakeUp()
        {
            if (assistant == null ||
                assistant.CurrentState != AssistantState.Sleeping)
                return;

            automaticSleep = false;

            assistant.ReturnToIdle();

            if (needs != null)
                needs.RegisterActivity();

            ScheduleDecision();

            Debug.Log("[Behaviour] Miku acordou");
        }

        private void HandleClick(AvatarBodyPart part)
        {
            WakeUp();
        }

        private void ScheduleDecision()
        {
            nextDecisionTime = Time.unscaledTime +
                Random.Range(
                    minDecisionInterval,
                    maxDecisionInterval
                );
        }

        public void SetAutonomousEnabled(bool enabled)
        {
            autonomousEnabled = enabled;
        }
    }
}