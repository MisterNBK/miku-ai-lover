using UnityEngine;
using MikuAssistant.Core;
using MikuAssistant.Interaction;

namespace MikuAssistant.Behaviour
{
    public class AvatarNeedsController : MonoBehaviour
    {
        [Header("Referências")]

        [SerializeField]
        private AssistantController assistant;

        [SerializeField]
        private AvatarInteractionController interaction;

        [SerializeField]
        private AvatarInteractionHistory history;
        [SerializeField] private MikuAssistant.Personality.AvatarPersonalityController personality;

        [Header("Necessidades")]

        [Range(0f, 100f)]
        [SerializeField] private float happiness = 80f;

        [Range(0f, 100f)]
        [SerializeField] private float energy = 100f;

        [Range(0f, 100f)]
        [SerializeField] private float boredom = 0f;

        [Range(0f, 100f)]
        [SerializeField] private float curiosity = 70f;

        [Range(0f, 100f)]
        [SerializeField] private float irritation = 0f;

        [Range(0f, 100f)]
        [SerializeField] private float sleepiness = 0f;

        [Header("Taxas por minuto")]

        [SerializeField] private float energyDecay = 2f;
        [SerializeField] private float energyRecovery = 20f;
        [SerializeField] private float boredomGrowth = 8f;
        [SerializeField] private float happinessDecay = 1f;
        [SerializeField] private float irritationDecay = 10f;

        [Header("Configurações")]

        [SerializeField] private float inactivityDelay = 30f;

        private float lastInteractionTime;

        public float Happiness => happiness;
        public float Energy => energy;
        public float Boredom => boredom;
        public float Curiosity => curiosity;
        public float Irritation => irritation;
        public float Sleepiness => sleepiness;

        public float IdleTime =>
            Time.unscaledTime - lastInteractionTime;

        private void Awake()
        {
            lastInteractionTime = Time.unscaledTime;
        }

        private void OnEnable()
        {
            if (interaction == null)
                return;

            interaction.BeforeAvatarClicked += HandleClick;
            interaction.OnDragStarted += RegisterActivity;
            interaction.OnDragEnded += RegisterActivity;
            interaction.OnContextMenuRequested += RegisterActivity;
        }

        private void OnDisable()
        {
            if (interaction == null)
                return;

            interaction.BeforeAvatarClicked -= HandleClick;
            interaction.OnDragStarted -= RegisterActivity;
            interaction.OnDragEnded -= RegisterActivity;
            interaction.OnContextMenuRequested -= RegisterActivity;
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime / 60f;

            bool sleeping =
                assistant != null &&
                assistant.CurrentState == AssistantState.Sleeping;

            if (sleeping)
            {
                energy += energyRecovery * delta;
                boredom -= boredomGrowth * delta;
            }
            else
            {
                energy -= energyDecay * delta;

                if (IdleTime >= inactivityDelay)
                {
                    boredom += boredomGrowth * delta;
                    happiness -= happinessDecay * delta;
                }
            }

            irritation -= irritationDecay * delta;

            ClampValues();
        }

        private void HandleClick(AvatarBodyPart part)
        {
            RegisterActivity();

            int recentClicks = history != null
                ? history.GetRecentInteractionCount()
                : 0;

            // O clique atual pode ainda não ter sido
            // registrado pelo controlador de reações.
            if (recentClicks >= 7)
            {
                float patience = personality ? personality.GetPatienceMultiplier() : 1f;
                irritation += 15f * Mathf.Clamp(2f - patience, 0.8f, 1.2f);
                happiness -= 5f;

                ClampValues();
                return;
            }

            switch (part)
            {
                case AvatarBodyPart.Head:
                    happiness += 5f;
                    irritation -= 2f;
                    break;

                case AvatarBodyPart.Body:
                    curiosity += 3f;
                    break;

                case AvatarBodyPart.Legs:
                    irritation += 3f;
                    break;
            }

            ClampValues();
        }

        public void RegisterActivity()
        {
            lastInteractionTime = Time.unscaledTime;

            boredom = Mathf.Max(0f, boredom - 8f);
        }

        private void ClampValues()
        {
            happiness = Mathf.Clamp(happiness, 0f, 100f);
            energy = Mathf.Clamp(energy, 0f, 100f);
            boredom = Mathf.Clamp(boredom, 0f, 100f);
            curiosity = Mathf.Clamp(curiosity, 0f, 100f);
            irritation = Mathf.Clamp(irritation, 0f, 100f);

            sleepiness = 100f - energy;
        }
    }
}
