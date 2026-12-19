using System;
using UnityEngine;

namespace MikuAssistant.Behaviour
{
    public enum AvatarMood
    {
        Neutral,
        Happy,
        Excited,
        Bored,
        Annoyed,
        Sleepy,
        Curious
    }

    public class AvatarMoodController : MonoBehaviour
    {
        [SerializeField]
        private AvatarNeedsController needs;

        public AvatarMood CurrentMood
        {
            get;
            private set;
        } = AvatarMood.Neutral;

        public event Action<AvatarMood> OnMoodChanged;

        private void Update()
        {
            if (needs == null)
                return;

            SetMood(EvaluateMood());
        }

        private AvatarMood EvaluateMood()
        {
            if (needs.Irritation >= 60f)
                return AvatarMood.Annoyed;

            if (needs.Energy <= 25f)
                return AvatarMood.Sleepy;

            if (needs.Boredom >= 65f)
                return AvatarMood.Bored;

            if (needs.Happiness >= 95f)
                return AvatarMood.Excited;

            if (needs.Happiness >= 75f)
                return AvatarMood.Happy;

            if (needs.Curiosity >= 85f)
                return AvatarMood.Curious;

            return AvatarMood.Neutral;
        }

        private void SetMood(AvatarMood mood)
        {
            if (CurrentMood == mood)
                return;

            CurrentMood = mood;

            Debug.Log("[Mood] Novo humor: " + mood);

            OnMoodChanged?.Invoke(mood);
        }
    }
}