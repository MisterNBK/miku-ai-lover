using UnityEngine;
using System.Collections.Generic;

namespace MikuAssistant.Interaction
{
    public class AvatarInteractionHistory : MonoBehaviour
    {
        [Header("Configuração")]
        [SerializeField]
        private float historyDuration = 5f;

        private struct InteractionRecord
        {
            public AvatarBodyPart bodyPart;
            public float time;
        }

        private readonly List<InteractionRecord> history =
            new List<InteractionRecord>();

        public float LastInteractionTime
        {
            get;
            private set;
        }

        public int TotalInteractions
        {
            get;
            private set;
        }

        private void Awake()
        {
            LastInteractionTime = Time.unscaledTime;
        }

        public void RegisterInteraction(AvatarBodyPart part)
        {
            LastInteractionTime = Time.unscaledTime;

            TotalInteractions++;

            history.Add(new InteractionRecord
            {
                bodyPart = part,
                time = Time.unscaledTime
            });

            ClearExpired();
        }

        public int GetRecentInteractionCount()
        {
            ClearExpired();

            return history.Count;
        }

        public int GetRecentInteractionCount(
            AvatarBodyPart part)
        {
            ClearExpired();

            int count = 0;

            foreach (InteractionRecord record in history)
            {
                if (record.bodyPart == part)
                    count++;
            }

            return count;
        }

        public float GetIdleTime()
        {
            return Time.unscaledTime - LastInteractionTime;
        }

        public void ClearHistory()
        {
            history.Clear();
        }

        private void ClearExpired()
        {
            float limit =
                Time.unscaledTime - historyDuration;

            history.RemoveAll(
                record => record.time < limit
            );
        }
    }
}