using System;
using UnityEngine;

namespace MikuAssistant.Personality
{
    [Serializable]
    public class AvatarPersonality
    {
        public int version = 1;

        public string characterName = "Miku";
        public string language = "pt-BR";

        [Range(0f, 100f)]
        public float charisma = 90f;

        [Range(0f, 100f)]
        public float affection = 85f;

        [Range(0f, 100f)]
        public float curiosity = 80f;

        [Range(0f, 100f)]
        public float playfulness = 85f;

        [Range(0f, 100f)]
        public float sociability = 75f;

        [Range(0f, 100f)]
        public float patience = 65f;

        [Range(0f, 100f)]
        public float sensitivity = 70f;

        [Range(0f, 100f)]
        public float independence = 40f;

        [TextArea(3, 6)]
        public string description =
            "Alegre, carinhosa, curiosa e brincalhona. " +
            "Gosta de música, tecnologia e de conversar. " +
            "Respeita o espaço e a privacidade do usuário.";
    }
}