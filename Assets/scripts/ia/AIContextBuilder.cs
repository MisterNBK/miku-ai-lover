using System;
using System.Globalization;
using MikuAssistant.Behaviour;
using MikuAssistant.Personality;
using UnityEngine;

namespace MikuAssistant.AI
{
    [Serializable]
    public sealed class AIContextBuilder
    {
        [SerializeField] private AvatarPersonalityController personality;
        [SerializeField] private AvatarMoodController mood;
        [SerializeField] private AvatarAffinityController affinity;

        [Serializable]
        public sealed class Context
        {
            public string name, language, description, mood, relationship, period, localTime;
            public int charisma, affection, curiosity, playfulness, sociability, patience,
                sensitivity, independence;
            public int happiness, energy, boredom, currentCuriosity, irritation, sleepiness;
        }

        private static int Score(float n) => Mathf.RoundToInt(Mathf.Clamp(n, 0, 100));

        private static string Short(string value, int limit, string fallback)
        {
            if (string.IsNullOrWhiteSpace(value)) return fallback;
            value = value.Trim();
            if (value.Length <= limit) return value;
            return value.Substring(0, char.IsHighSurrogate(value[limit - 1]) ? limit - 1 : limit);
        }

        public Context Capture(AvatarNeedsController needs)
        {
            var p = personality && personality.CurrentPersonality != null
                ? personality.CurrentPersonality : new AvatarPersonality();
            var now = DateTime.Now;
            return new Context
            {
                name = Short(p.characterName, 48, "Miku"),
                language = Short(p.language, 16, "pt-BR"),
                description = Short(p.description, 480, ""),
                charisma = Score(p.charisma), affection = Score(p.affection),
                curiosity = Score(p.curiosity), playfulness = Score(p.playfulness),
                sociability = Score(p.sociability), patience = Score(p.patience),
                sensitivity = Score(p.sensitivity), independence = Score(p.independence),
                mood = mood ? mood.CurrentMood.ToString() : "Neutral",
                relationship = affinity ? affinity.CurrentLevel.ToString() : "Stranger",
                happiness = needs ? Score(needs.Happiness) : 80,
                energy = needs ? Score(needs.Energy) : 100,
                boredom = needs ? Score(needs.Boredom) : 0,
                currentCuriosity = needs ? Score(needs.Curiosity) : 70,
                irritation = needs ? Score(needs.Irritation) : 0,
                sleepiness = needs ? Score(needs.Sleepiness) : 0,
                period = AvatarTimeController.At(now).ToString(),
                localTime = now.ToString("HH:mm", CultureInfo.InvariantCulture)
            };
        }
    }
}
