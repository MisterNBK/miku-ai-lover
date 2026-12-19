using System;
using UnityEngine;

namespace MikuAssistant.Settings
{
    [Serializable]
    public class AssistantSettings
    {
        public int version = 1;

        public AvatarSettings avatar = new AvatarSettings();
        public DesktopSettings desktop = new DesktopSettings();
        public AudioSettings audio = new AudioSettings();
        public PersonalitySettings personality = new PersonalitySettings();
    }

    [Serializable]
    public class AvatarSettings
    {
        public Vector3 position = Vector3.zero;
        public Vector3 scale = Vector3.one;
        public Vector3 rotation = Vector3.zero;

        public bool followCursor = true;
        public float reactionIntensity = 1f;
    }

    [Serializable]
    public class DesktopSettings
    {
        public bool alwaysOnTop = true;
        public bool transparency = true;
    }

    [Serializable]
    public class AudioSettings
    {
        public float volume = 1f;
        public bool voiceEnabled = true;
        public string microphone = "";
    }

    [Serializable]
    public class PersonalitySettings
    {
        public string name = "Miku";
        public string language = "pt-BR";

        public float happiness = 0.8f;
        public float curiosity = 0.7f;
        public float energy = 1f;
    }
}