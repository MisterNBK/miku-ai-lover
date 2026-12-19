using System;
using System.Collections.Generic;

namespace MikuAssistant.Memory
{
    [Serializable]
    public class AvatarMemoryData
    {
        public int version = 1;

        public string firstMeeting = "";
        public string lastInteraction = "";

        public int totalSessions;
        public int totalInteractions;
        public int headPats;
        public int bodyInteractions;
        public int legInteractions;
        public int dragInteractions;
        public int sleepCount;
        public int danceCount;

        public double totalUsageSeconds;

        public float affinity = 0f;

        public List<EmotionalMemoryRecord> recentMemories =
            new List<EmotionalMemoryRecord>();
    }

    [Serializable]
    public class EmotionalMemoryRecord
    {
        public string timestamp;
        public string type;
        public string description;
        public float emotionalValue;
    }
}