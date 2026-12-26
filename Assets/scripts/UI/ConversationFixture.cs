#if UNITY_EDITOR || MIKU_SYNTHETIC_TEST
using UnityEngine;

namespace MikuAssistant.UI
{
    public partial class AvatarChatUI
    {
        // Play Mode: substitui o microfone até sair da sessão. Um turno PCM16 mono
        // a 16 kHz seguido de silêncio. Nunca acessa o dispositivo do usuário.
        private sealed class FixtureCapture : ICapture
        {
            private readonly byte[] pcm;
            public int Starts { get; private set; }
            public int Ends { get; private set; }
            public bool Available => true;
            public int Position { get; private set; }
            public FixtureCapture(byte[] pcm) => this.pcm = pcm;
            public AudioClip Start()
            {
                Starts++;
                Position = pcm.Length / 2 + Rate * 2;
                var clip = AudioClip.Create("Synthetic", Position, 1, Rate, false);
                var data = new float[Position];
                if (Starts == 1)
                    for (int i = 0; i < pcm.Length / 2; i++)
                        data[i] = System.BitConverter.ToInt16(pcm, i * 2) / 32768f;
                clip.SetData(data, 0);
                return clip;
            }
            public void End() { Ends++; Position = 0; }
        }

        private void UseTestAudio(byte[] pcm)
        {
            if (!Dictating && !continuous) capture = new FixtureCapture(pcm);
        }
#if MIKU_SYNTHETIC_TEST && !UNITY_EDITOR
        private void Awake()
        {
            capture = new FixtureCapture(System.IO.File.ReadAllBytes("../LocalAI/stt-check.pcm"));
        }
#endif
    }
}
#endif
