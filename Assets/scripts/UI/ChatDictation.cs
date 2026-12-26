using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using U = UnityEngine.UI;

namespace MikuAssistant.UI
{
    public partial class AvatarChatUI
    {
        private interface ICapture
        {
            bool Available { get; }
            AudioClip Start();
            int Position { get; }
            void End();
        }

        private sealed class DefaultCapture : ICapture
        {
            public bool Available => Microphone.devices.Length > 0;
            public AudioClip Start() => Microphone.Start(null, false, Seconds + 1, Rate);
            public int Position => Microphone.IsRecording(null) ? Microphone.GetPosition(null) : 0;
            public void End() => Microphone.End(null);
        }

        private ICapture capture = new DefaultCapture();
        private const int Rate = 16000, Seconds = 20;
        private AudioClip recording;
        private float started;
        private UnityWebRequest recognition;
        private U.Button talk;
        private U.Text talkLabel;
        private bool Dictating => recording || recognition != null;
        [System.Serializable] private class Transcript { public string text; }

        private void ToggleDictation()
        {
            if (recording) { FinishRecording(); return; }
            if (recognition != null) { CancelDictation(); return; }
            if (!IsOpen || pending != null || interaction.MenuOpen || !Application.isFocused) return;
            if (input.text.Length >= input.characterLimit) { status.text = "Campo cheio"; return; }
            if (!capture.Available) { status.text = "Sem microfone"; return; }
            Blur();
            if (voice) voice.StopVoice();
            try { recording = capture.Start(); }
            catch (System.Exception) { recording = null; }
            if (!recording) { status.text = "Verifique o microfone"; return; }
            started = Time.realtimeSinceStartup;
            if (continuous)
            {
                boundary = new SpeechBoundary();
                processed = 0;
                block = new float[SpeechBoundary.Frames * recording.channels];
            }
            Refresh();
            if (!continuous) TickDictation();
        }

        private void TickDictation()
        {
            if (!recording) return;
            float elapsed = Time.realtimeSinceStartup - started;
            string state = continuous && boundary.Speaking ? "Fala detectada" : "Escutando";
            status.text = $"{state} • {Mathf.FloorToInt(elapsed)} / {Seconds} s";
            if (elapsed >= Seconds) FinishRecording("limite");
            else if (elapsed > 2 && capture.Position <= 0)
            {
                if (continuous) StopLoop(); else CancelDictation();
                status.text = "Verifique o microfone";
            }
            else if (continuous) CheckPause();
        }

        private void FinishRecording(string cause = "botão")
        {
            int frames = Mathf.Min(capture.Position, Rate * Seconds);
            capture.End();
            var source = recording;
            recording = null;
            if (frames < Rate / 4 || source.frequency != Rate)
            {
                Destroy(source);
                if (continuous) StopLoop();
                Refresh();
                status.text = "Tente falar novamente";
                return;
            }
            var samples = new float[frames * source.channels];
            int channels = source.channels;
            bool read = source.GetData(samples, 0);
            Destroy(source);
            if (!read) { if (continuous) StopLoop(); Refresh(); status.text = "Falha no áudio"; return; }
            // Reduz a mono e compensa sinais baixos sem amplificar indefinidamente.
            float peak = 0;
            for (int i = 0; i < frames; i++)
            {
                float sum = 0;
                for (int j = 0; j < channels; j++) sum += samples[i * channels + j];
                samples[i] = sum / channels;
                peak = Mathf.Max(peak, Mathf.Abs(samples[i]));
            }
            if (continuous)
            {
                Debug.Log($"[Conversa] Fim por {cause}, atividade detectada: {boundary.Speaking}");
                if (peak < 0.0001f) { StopLoop("Sem sinal no microfone"); return; }
            }
            float gain = continuous ? Mathf.Clamp(0.15f / peak, 1f, 12f) : 1f;
            var pcm = new byte[frames * 2];
            for (int i = 0; i < frames; i++)
            {
                short value = (short)(Mathf.Clamp(samples[i] * gain, -1, 1) * 32767);
                pcm[2 * i] = (byte)value;
                pcm[2 * i + 1] = (byte)(value >> 8);
            }
            StartCoroutine(Transcribe(pcm));
        }

        private IEnumerator Transcribe(byte[] pcm)
        {
            var req = recognition = new UnityWebRequest("http://127.0.0.1:17861/transcribe", "POST");
            req.uploadHandler = new UploadHandlerRaw(pcm);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/octet-stream");
            req.timeout = 30;
            req.redirectLimit = 0;
            Refresh();
            yield return req.SendWebRequest();
            if (recognition != req) yield break;
            string result = null;
            if (req.result == UnityWebRequest.Result.Success)
            {
                try { result = JsonUtility.FromJson<Transcript>(req.downloadHandler.text)?.text; }
                catch (System.ArgumentException) { }
            }
            recognition = null;
            req.Dispose();
            Refresh();
            if (continuous)
            {
                if (!CanListen || (voice && voice.Sleeping)) { StopLoop(); yield break; }
                if (string.IsNullOrWhiteSpace(result) || result.Length > input.characterLimit)
                {
                    StopLoop(result == null ? "Ditado indisponível" : "Não entendi. Tente de novo");
                    yield break;
                }
                Debug.Log("[Conversa] Transcrição recebida");
                input.text = result.Trim();
                Send();
                yield break;
            }
            if (string.IsNullOrWhiteSpace(result))
                status.text = result == null ? "Ditado indisponível" : "Não entendi. Tente de novo";
            else
            {
                string draft = input.text;
                string combined = draft + (draft.Length > 0 ? " " : "") + result.Trim();
                if (combined.Length > input.characterLimit) { status.text = "Texto longo demais"; yield break; }
                input.text = combined;
                status.text = "Revise antes de enviar";
                focusNextFrame = true;
            }
        }

        private void CancelDictation()
        {
            if (!Dictating) return;
            if (recording) { capture.End(); Destroy(recording); recording = null; }
            recognition?.Abort();
            recognition?.Dispose();
            recognition = null;
            Refresh();
        }

        private void RefreshDictation()
        {
            if (!talk) return;
            talk.interactable = pending == null;
            talkLabel.text = recording ? "Concluir" : Dictating ? "Cancelar" : "Falar";
            talk.image.color = recording ? new Color32(255, 150, 137, 255) : Mint;
            status.color = recording ? talk.image.color : Muted;
            input.interactable = !Dictating;
            if (!Dictating) return;
            status.text = recording ? "Escutando..." : "Transcrevendo...";
            send.interactable = true;
            sendLabel.text = "Descartar";
        }
    }
}
