using UnityEngine;
using VRM;
using MikuAssistant.Core;
using MikuAssistant.Interaction;
using MikuAssistant.Personality;
using MikuAssistant.Animation;
using static MikuAssistant.Animation.AvatarActionLibrary;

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
        [SerializeField] private AvatarActionController actions;
        [SerializeField] private AvatarTimeController clock;
        [SerializeField] private AvatarPersonalityController personality;
        [SerializeField] private AvatarAffinityController affinity;
        public AvatarActionController Actions => actions;
        public float NextDecisionIn => Mathf.Max(0, nextDecisionTime - Time.unscaledTime);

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

            if (assistant.CurrentState != AssistantState.Idle ||
                (interaction && (interaction.MenuOpen || interaction.HoldingAvatar)))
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
            if ((actions && actions.IsPlayingAction) || Time.unscaledTime < nextDecisionTime)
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
            var profile = personality ? personality.CurrentPersonality : null;
            float familiarity = affinity ? Mathf.Clamp01(affinity.Affinity / 100f) : 0f;
            float initiative = profile == null ? 1f :
                Mathf.Clamp(0.7f + (profile.independence + profile.sociability) * 0.003f, 0.7f, 1.3f);
            float affection = personality ? personality.GetAffectionMultiplier() : 1f;
            float warmth = Mathf.Clamp(affection * (0.85f + 0.3f * familiarity), 0.7f, 1.4f);
            float intensity = profile == null ? 1f :
                Mathf.Clamp(0.8f + (profile.charisma + profile.sensitivity) * 0.002f, 0.8f, 1.2f);
            TryMovement(initiative, familiarity, profile);

            switch (mood.CurrentMood)
            {
                case AvatarMood.Happy:

                    if (Random.value <= 0.4f * warmth)
                    {
                        expressions.PlayExpression(
                            BlendShapePreset.Joy,
                            0.5f * intensity,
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

        private void TryMovement(float initiative, float familiarity, AvatarPersonality profile)
        {
            if (!actions || needs.Energy <= 25f) return;
            string id = mood.CurrentMood switch
            {
                AvatarMood.Neutral or AvatarMood.Curious => Reflect,
                AvatarMood.Happy => MusicIdle,
                AvatarMood.Excited => ShortDance,
                AvatarMood.Bored => Random.value < 0.5f ? Reflect : MusicIdle,
                _ => null
            };
            if (id == null) return;
            float trait = id == Reflect ? (profile?.curiosity ?? 50f) : (profile?.playfulness ?? 50f);
            float chance = mood.CurrentMood == AvatarMood.Neutral ? 0.12f : 0.32f;
            chance *= initiative * Mathf.Lerp(0.75f, 1.25f, trait / 100f);
            chance *= (clock ? clock.Activity : 1f) * (1f + familiarity * 0.2f);
            if (Random.value < Mathf.Min(0.65f, chance)) actions.PlayAction(id);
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
            if (!enabled && actions) actions.CancelAction();
        }
    }
}
