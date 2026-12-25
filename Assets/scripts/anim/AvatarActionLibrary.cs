namespace MikuAssistant.Animation
{
    public static class AvatarActionLibrary
    {
        public const string Layer = "Actions";
        public const string Reflect = "Reflect", MusicIdle = "MusicIdle", ShortDance = "ShortDance";

        public static (float duration, float cooldown) Timing(string id) => id switch
        {
            Reflect => (4.23f, 60f),
            MusicIdle => (4.47f, 90f),
            ShortDance => (8f, 180f),
            _ => default
        };
    }
}
