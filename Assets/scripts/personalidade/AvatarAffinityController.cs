using UnityEngine;
using MikuAssistant.Memory;

namespace MikuAssistant.Personality
{
    public enum AffinityLevel
    {
        Stranger,
        Acquaintance,
        Friendly,
        Close,
        Companion
    }

    public class AvatarAffinityController : MonoBehaviour
    {
        [Header("Referências")]

        [SerializeField]
        private AvatarMemoryManager memory;

        [SerializeField]
        private AvatarPersonalityController personality;

        [Header("Configurações")]

        [SerializeField]
        private float interactionGain = 0.15f;

        [SerializeField]
        private float interactionCooldown = 3f;

        private float lastGainTime =
            float.NegativeInfinity;

        public float Affinity =>
            memory != null && memory.Data != null
                ? memory.Data.affinity
                : 0f;

        public AffinityLevel CurrentLevel
        {
            get
            {
                if (Affinity >= 80f)
                    return AffinityLevel.Companion;

                if (Affinity >= 60f)
                    return AffinityLevel.Close;

                if (Affinity >= 40f)
                    return AffinityLevel.Friendly;

                if (Affinity >= 20f)
                    return AffinityLevel.Acquaintance;

                return AffinityLevel.Stranger;
            }
        }

        public void RegisterPositiveInteraction(
            float intensity = 1f)
        {
            if (memory == null || memory.Data == null)
                return;

            if (Time.unscaledTime - lastGainTime <
                interactionCooldown)
                return;

            lastGainTime = Time.unscaledTime;

            float multiplier = personality != null
                ? personality.GetAffectionMultiplier()
                : 1f;

            float amount =
                interactionGain *
                Mathf.Clamp01(intensity) *
                multiplier;

            AddAffinity(amount);
        }

        public void AddAffinity(float amount)
        {
            if (memory == null || memory.Data == null)
                return;

            AffinityLevel previousLevel = CurrentLevel;

            memory.Data.affinity = Mathf.Clamp(
                memory.Data.affinity + amount,
                0f,
                100f
            );

            memory.MarkDirty();

            if (previousLevel != CurrentLevel)
            {
                memory.AddMemory(
                    "affinity",
                    "Novo nível de afinidade: " +
                    CurrentLevel,
                    memory.Data.affinity
                );

                Debug.Log(
                    "[Affinity] Novo nível: " +
                    CurrentLevel
                );
            }
        }
    }
}