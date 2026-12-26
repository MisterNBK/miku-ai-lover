using UnityEngine;
using U = UnityEngine.UI;

namespace MikuAssistant.UI
{
    // Janelas de 20 ms. Exige fala sustentada antes de aceitar uma pausa.
    public sealed class SpeechBoundary
    {
        public const int Frames = 320;
        private float floor = 0.0004f;
        private float peak;
        private float smoothed, speechLevel;
        private int belowSpeech;
        private int active, quiet, recentLoud;
        public bool Speaking { get; private set; }

        public bool Push(float[] block)
        {
            float power = 0;
            foreach (float x in block) power += x * x;
            float level = Mathf.Sqrt(power / block.Length);
            // Acompanhe o ruído de fundo, sem exigir nove blocos altos consecutivos.
            // A queda relativa após uma vogal permite detectar pausas em ambientes ruidosos.
            float threshold = Mathf.Max(0.0012f, floor * 2.3f);
            if (Speaking) threshold = Mathf.Max(threshold, peak * 0.12f);
            bool loud = level > threshold;
            if (!Speaking)
            {
                if (!loud) floor = Mathf.Lerp(floor, level, 0.08f);
                active = loud ? active + 2 : Mathf.Max(0, active - 1);
                Speaking = active >= 12;
            }
            peak = Mathf.Max(level, peak * 0.985f);
            recentLoud = loud ? recentLoud + 1 : 0;
            quiet = recentLoud >= 2 ? 0 : quiet + 1;
            // Ruído constante pode superar o limiar absoluto durante toda a pausa.
            // Compare a média de 100 ms com a fala sustentada, ignorando picos isolados.
            smoothed = Mathf.Lerp(smoothed, Mathf.Min(level, 3f * smoothed + 0.0012f), 0.2f);
            speechLevel = Mathf.Max(smoothed, speechLevel * 0.998f);
            belowSpeech = smoothed < speechLevel * 0.45f ? belowSpeech + 1 : 0;
            return Speaking && (quiet >= 55 || belowSpeech >= 55);
        }
    }

    public partial class AvatarChatUI
    {
        private bool continuous, confirming;
        private U.Button loopButton;
        private U.Text loopLabel;
        private float resumeAt;
        private SpeechBoundary boundary;
        private float[] block;
        private int processed;

        private bool CanListen => IsOpen && Application.isFocused && !interaction.MenuOpen &&
            !interaction.HoldingAvatar && !choice && input.text.Length == 0;

        private void ToggleLoop()
        {
            if (continuous) { StopLoop(); return; }
            if (pending != null || Dictating || !CanListen) return;
            if (!confirming)
            {
                confirming = true;
                Message("Ativar o microfone e enviar a fala após uma pausa ou em 20 segundos? " +
                        "A escuta volta após a resposta. Concluir envia agora. Encerrar cancela.", false);
                Refresh();
                return;
            }
            confirming = false;
            continuous = true;
            if (voice) voice.StopVoice();
            Blur();
            resumeAt = Time.realtimeSinceStartup + 0.35f;
            Refresh();
        }

        private void StopLoop(string reason = null, [System.Runtime.CompilerServices.CallerMemberName] string source = "")
        {
            bool wasActive = continuous;
            continuous = confirming = false;
            if (wasActive)
            {
                Debug.Log($"[Conversa] Encerrada em {source}");
                CancelDictation();
                CancelReply();
                if (voice) voice.StopVoice();
            }
            if (loopButton) Refresh();
            if (reason != null) status.text = reason;
        }

        private void TickLoop()
        {
            if (!continuous) return;
            if (!CanListen || (voice && voice.Sleeping)) { StopLoop(); return; }
            if (Dictating || pending != null) return;
            if (voice && voice.Busy)
            {
                status.text = "Respondendo • mic desligado";
                resumeAt = Time.realtimeSinceStartup + 0.45f;
                return;
            }
            if (Time.realtimeSinceStartup < resumeAt) return;
            ToggleDictation();
            if (recording) Debug.Log("[Conversa] Escuta iniciada");
            if (!recording) StopLoop(status.text);
        }

        private void CheckPause()
        {
            int end = capture.Position;
            while (processed + SpeechBoundary.Frames <= end)
            {
                if (!recording.GetData(block, processed)) { StopLoop("Falha no áudio"); return; }
                processed += SpeechBoundary.Frames;
                if (boundary.Push(block)) { FinishRecording("pausa"); return; }
            }
        }

        private void RefreshLoop()
        {
            if (!loopButton) return;
            if (input.text.Length != 0 || choice) confirming = false;
            loopButton.interactable = continuous || (!Dictating && pending == null && !choice && input.text.Length == 0);
            loopLabel.text = continuous ? "Encerrar" : confirming ? "Ativar e enviar" : "Modo contínuo";
            loopButton.image.color = continuous ? new Color32(255, 150, 137, 255) : Surface;
            loopLabel.color = continuous ? Ink : Mint;
            if (confirming) { talkLabel.text = "Cancelar"; return; }
            if (!continuous) return;
            input.interactable = false;
            talk.interactable = recording;
            talkLabel.text = recording ? "Concluir" : "Mic off";
            sendLabel.text = "Parar";
            send.interactable = true;
            if (!Dictating && pending == null) status.text = "Preparando • mic desligado";
        }
    }
}
