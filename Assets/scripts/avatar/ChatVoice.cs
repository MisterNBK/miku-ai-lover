using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using VRM;
using MikuAssistant.Core;

namespace MikuAssistant.Avatar
{
    [DisallowMultipleComponent]
    public sealed class ChatVoice : MonoBehaviour
    {
        [SerializeField] private AvatarFaceController face;
        [SerializeField] private AssistantController assistant;
        [SerializeField] private AudioSource speaker;
        [Serializable] private class Request { public string text; }
        private const int Rate = 22050;
        private static readonly BlendShapePreset[] Vowels = {
            BlendShapePreset.A, BlendShapePreset.I, BlendShapePreset.U,
            BlendShapePreset.E, BlendShapePreset.O };
        private readonly float[] weights = new float[5];
        private UnityWebRequest request;
        private AudioClip clip;
        public bool Unavailable { get; private set; }
        public bool Busy => request != null || clip;
        public bool Sleeping => assistant && assistant.CurrentState == AssistantState.Sleeping;

        public void Speak(string text)
        {
            StopVoice();
            Unavailable = false;
            if (!isActiveAndEnabled || !speaker || !face || !assistant ||
                assistant.CurrentState == AssistantState.Sleeping) return;
            StartCoroutine(Play(text));
        }

        private void Update()
        {
            if (Busy && assistant.CurrentState == AssistantState.Sleeping) StopVoice();
        }

        private IEnumerator Play(string text)
        {
            request = new UnityWebRequest("http://127.0.0.1:17861/speech", "POST");
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(
                JsonUtility.ToJson(new Request { text = text })));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = 30;
            request.redirectLimit = 0;
            yield return request.SendWebRequest();
            var data = request.result == UnityWebRequest.Result.Success ? request.downloadHandler.data : null;
            request.Dispose();
            request = null;
            // Int32 little endian: quantidade, pares (amostra, visema), depois PCM16 mono.
            int count = data != null && data.Length >= 4 ? BitConverter.ToInt32(data, 0) : -1;
            if (count < 0 || count > 20000 || data.Length <= 4 + count * 8 || data.Length % 2 != 0)
            {
                Unavailable = true;
                yield break;
            }
            int offset = 4 + count * 8;
            var samples = new float[(data.Length - offset) / 2];
            for (int i = 0; i < samples.Length; i++)
                samples[i] = BitConverter.ToInt16(data, offset + i * 2) / 32768f;
            clip = AudioClip.Create("Fala local", samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            speaker.clip = clip;
            speaker.Play();
            int next = 0, vowel = -1;
            float peak = 0;
            while (speaker.isPlaying)
            {
                int pos = speaker.timeSamples;
                while (next < count && BitConverter.ToInt32(data, 4 + next * 8) <= pos)
                    vowel = Vowel(BitConverter.ToInt32(data, 8 + next++ * 8));
                float level = 0;
                for (int i = pos; i < Mathf.Min(samples.Length, pos + 660); i += 3)
                    level = Mathf.Max(level, Mathf.Abs(samples[i]));
                if (count == 0) vowel = 0;
                for (int i = 0; i < weights.Length; i++)
                {
                    float target = i == vowel ? Mathf.Min(0.72f, level * 3f) : 0;
                    float w = Mathf.MoveTowards(weights[i], target, Time.unscaledDeltaTime * 8);
                    if (w == weights[i]) continue;
                    face.SetExpression(Vowels[i], weights[i] = w);
                    peak = Mathf.Max(peak, w);
                }
                yield return null;
            }
            Debug.Log($"[Voz] Reprodução concluída. Visemas: {count}, abertura máxima: {peak:F2}");
            Release();
        }

        private static int Vowel(int id) => id switch
        {
            1 or 2 or 9 or 11 => 0,
            6 => 1,
            7 => 2,
            4 or 5 => 3,
            3 or 8 or 10 => 4,
            _ => -1
        };

        private void OnDisable() => StopVoice();
        public void StopVoice()
        {
            StopAllCoroutines();
            request?.Abort();
            request?.Dispose();
            request = null;
            Release();
        }

        private void Release()
        {
            if (clip && speaker) { speaker.Stop(); speaker.clip = null; }
            if (clip) Destroy(clip);
            clip = null;
            for (int i = 0; i < weights.Length; i++)
            {
                if (face && weights[i] > 0) face.SetExpression(Vowels[i], 0);
                weights[i] = 0;
            }
        }
    }
}
