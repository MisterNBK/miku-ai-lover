using System.Collections;
using System.Threading;
using MikuAssistant.AI;
using UnityEngine;
using UnityEngine.EventSystems;
using U = UnityEngine.UI;
using MikuAssistant.Interaction;
using MikuAssistant.Behaviour;

namespace MikuAssistant.UI
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public partial class AvatarChatUI : MonoBehaviour
    {
        [SerializeField] private AvatarInteractionController interaction;
        [SerializeField] private AvatarNeedsController needs;
        [SerializeField] private MikuAssistant.Animation.AvatarActionController chatActions;
        [SerializeField] private MikuAssistant.Avatar.ChatVoice voice;
        private U.Text voiceLabel;
        private bool voiceOn;
        [SerializeField] private AIContextBuilder contextBuilder = new();
        [SerializeField] private Camera mainCamera;
        [SerializeField] private Transform avatar;

        private const float Width = 372, Height = 464;
        private const int MaxMessages = 60;
        private RectTransform root, panel, content, compact;
        private U.GraphicRaycaster raycaster;
        private U.ScrollRect scroll;
        private U.InputField input;
        private U.Text status, sendLabel, compactLabel;
        private U.Button send;
        private Font font;
        private Sprite round;
        private CancellationTokenSource pending;
        private readonly AIClient client = new();
        private string connection = "Qwen3 4B local";
        private bool pinBottom, placeLeft, focusNextFrame;
        private float top;
        private static readonly Color32 Mint = new(101, 235, 211, 255);
        private static readonly Color32 Ink = new(20, 26, 39, 255);
        private static readonly Color32 Surface = new(37, 46, 63, 255);
        private static readonly Color32 Muted = new(177, 191, 212, 255);

        public bool IsOpen => panel && panel.gameObject.activeInHierarchy;
        public bool Contains(Vector2 cursor) => isActiveAndEnabled &&
            ((IsOpen && RectTransformUtility.RectangleContainsScreenPoint(panel, cursor)) ||
             (compact && compact.gameObject.activeInHierarchy &&
              RectTransformUtility.RectangleContainsScreenPoint(compact, cursor)));

        public void Open()
        {
            if (!isActiveAndEnabled || !interaction) return;
            if (!root) Build();
            Vector3 pos = mainCamera && avatar ? mainCamera.WorldToScreenPoint(avatar.position)
                : new Vector3(Screen.width * 0.5f, 0, 0);
            placeLeft = pos.x > Screen.width * 0.5f;
            top = Screen.height * 0.5f;
            Restore();
        }

        private void Restore()
        {
            compact.gameObject.SetActive(false);
            panel.gameObject.SetActive(true);
            Position();
            if (content.childCount == 0)
                Message("Oi! Que bom te ver por aqui. Vamos falar de música ou de como foi seu dia?", false);
            pinBottom = focusNextFrame = true;
            Refresh();
        }

        private void Position()
        {
            float scale = Mathf.Clamp(Mathf.Min((Screen.width - 24) / Width,
                (Screen.height - 24) / Height), 0.01f, 1);
            var box = IsOpen ? panel : compact;
            box.localScale = Vector3.one * scale;
            float h = box.rect.height * scale;
            float w = box.rect.width * scale;
            box.anchoredPosition = new Vector2(placeLeft ? 12 : Screen.width - w - 12,
                Mathf.Clamp(top + Height * scale / 2, h + 12, Screen.height - 12));
        }

        private void Hide(bool minimize)
        {
            if (continuous || confirming) StopLoop();
            CancelDictation();
            if (!root) return;
            if (interaction) interaction.BlockThroughFrame = Time.frameCount;
            Blur();
            if (!minimize) { CancelReply(); DismissChoice(); if (voice) voice.StopVoice(); }
            panel.gameObject.SetActive(false);
            compact.gameObject.SetActive(minimize);
            if (minimize) Position();
        }

        private void Blur()
        {
            focusNextFrame = false;
            var system = EventSystem.current;
            if (system && system.currentSelectedGameObject &&
                system.currentSelectedGameObject.transform.IsChildOf(root))
                system.SetSelectedGameObject(null);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && root) { StopLoop(); CancelDictation(); Blur(); }
        }

        private void OnDisable() => Hide(false);

        private void OnDestroy()
        {
            if (root) Destroy(root.gameObject);
            if (round)
            {
                Destroy(round.texture);
                Destroy(round);
            }
        }

        private void Update()
        {
            if (!root || (!IsOpen && !compact.gameObject.activeSelf)) return;
            Position();
            bool blocked = interaction.MenuOpen || interaction.HoldingAvatar ||
                Time.frameCount <= interaction.BlockThroughFrame;
            raycaster.enabled = !blocked;
            if (blocked)
            {
                if (interaction.MenuOpen || interaction.HoldingAvatar)
                {
                    if (continuous || confirming) StopLoop();
                    CancelDictation();
                    Blur();
                }
                return;
            }
            if (!IsOpen) return;
            TickLoop();
            TickDictation();
            if (voiceOn && voice)
                voiceLabel.text = voice.Unavailable ? "Sem voz" : voice.Busy ? "Silenciar" : "Voz ativa";
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Hide(false);
                return;
            }

            if (focusNextFrame && Application.isFocused && !continuous)
            {
                focusNextFrame = false;
                input.Select();
                input.ActivateInputField();
            }
        }

        private void LateUpdate()
        {
            if (!pinBottom || !IsOpen) return;
            Canvas.ForceUpdateCanvases();
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 0;
            pinBottom = false;
        }

        private void Send()
        {
            if (!IsOpen || interaction.MenuOpen || pending != null || Dictating) return;
            string message = input.text.Trim();
            focusNextFrame = !continuous;
            if (message.Length == 0) return;
            if (voice) voice.StopVoice();
            input.text = "";
            DismissChoice();
            Message(message, true);
            if (!continuous && MemoryCommand(message)) { Refresh(); return; }
            pending = new CancellationTokenSource();
            StartCoroutine(RequestReply(message, pending));
            if (needs) needs.RegisterActivity();
            Refresh();
        }

        private IEnumerator RequestReply(string message, CancellationTokenSource request)
        {
            // Captura antes de RegisterActivity reduzir o tédio desta interação.
            var task = client.SendAsync(message, request.Token, contextBuilder.Capture(needs), ReadFacts());
            while (!task.IsCompleted) yield return null;
            var error = task.Exception?.GetBaseException();
            if (pending != request) yield break;
            pending = null;
            request.Dispose();
            string tone = null;
            string reply = error == null && !task.IsCanceled ? client.Accept(message, task.Result, out tone) : null;
            connection = reply != null ? "Qwen3 4B local" :
                error is System.TimeoutException ? "Tempo esgotado" : "IA local indisponível";
            if (reply != null)
            {
                Message(reply, false);
                SuggestFact(message);
                if (continuous && choice) StopLoop();
                resumeAt = Time.realtimeSinceStartup + 0.45f;
                if (IsOpen && chatActions) chatActions.ReactToReply(tone, needs && needs.Energy > 25f);
                if (IsOpen && voiceOn && voice) voice.Speak(reply);
            }
            else
            {
                if (continuous) StopLoop();
                if (input.text.Length == 0) input.text = message;
                Message("Não consegui responder. Verifique o serviço local e tente de novo.", false);
            }
            Refresh();
        }

        private void CancelReply()
        {
            if (pending == null) return;
            pending.Cancel();
            pending.Dispose();
            pending = null;
            Refresh();
        }

        private void Refresh()
        {
            bool busy = pending != null;
            status.text = busy ? "Pensando..." : connection;
            sendLabel.text = busy ? "Parar" : "Enviar";
            send.interactable = busy || !string.IsNullOrWhiteSpace(input.text);
            RefreshDictation();
            RefreshLoop();
            compactLabel.text = busy ? "Miku  •  Digitando..." : "Miku  •  Abrir chat";
        }

        private void Message(string value, bool user)
        {
            if (content.childCount >= MaxMessages)
            {
                var first = content.GetChild(0);
                first.SetParent(root, false);
                first.gameObject.SetActive(false);
                Destroy(first.gameObject);
            }
            var row = Box(content, user ? "Você" : "Miku", 0, 0, 336, 0);
            var bubble = Card(row, "Mensagem", 0, 0, 284, 40,
                user ? new Color32(31, 84, 87, 255) : Surface);
            var text = Label(bubble, value, 14, 11, 256, 20, 16, Color.white);
            text.alignment = TextAnchor.UpperLeft;
            float width = Mathf.Clamp(Mathf.Ceil(text.preferredWidth), 36, 256);
            text.rectTransform.sizeDelta = new Vector2(width, 20);
            float height = Mathf.Ceil(text.preferredHeight);
            text.rectTransform.sizeDelta = new Vector2(width, height + 2);
            bubble.sizeDelta = new Vector2(width + 28, height + 24);
            bubble.anchoredPosition = new Vector2(user ? 336 - width - 28 : 0, 0);
            row.gameObject.AddComponent<U.LayoutElement>().preferredHeight = height + 24;
            pinBottom = true;
        }

        private static RectTransform Box(Transform parent, string title, float x, float y, float w, float h)
        {
            var r = new GameObject(title, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        private RectTransform Card(Transform parent, string title, float x, float y, float w, float h, Color color)
        {
            var r = Box(parent, title, x, y, w, h);
            var image = r.gameObject.AddComponent<U.Image>();
            image.color = color;
            image.sprite = round;
            image.type = U.Image.Type.Sliced;
            return r;
        }

        private U.Text Label(Transform parent, string value, float x, float y, float w, float h,
            int size, Color color, bool bold = false)
        {
            var t = Box(parent, "Texto", x, y, w, h).gameObject.AddComponent<U.Text>();
            t.font = font;
            t.supportRichText = false;
            t.raycastTarget = false;
            t.fontSize = size;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = TextAnchor.MiddleLeft;
            t.text = value;
            t.color = color;
            return t;
        }

        private U.Button Button(RectTransform rect, string caption, int size, Color color,
            UnityEngine.Events.UnityAction action, out U.Text label)
        {
            var b = rect.gameObject.AddComponent<U.Button>();
            b.targetGraphic = rect.GetComponent<U.Image>();
            b.navigation = new U.Navigation { mode = U.Navigation.Mode.None };
            var colors = b.colors;
            colors.highlightedColor = new Color(1.3f, 1.3f, 1.3f);
            colors.pressedColor = new Color(0.7f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.5f, 0.62f, 0.65f);
            b.colors = colors;
            label = Label(rect, caption, 0, 0, rect.rect.width, rect.rect.height, size, color, true);
            label.alignment = TextAnchor.MiddleCenter;
            b.onClick.AddListener(action);
            return b;
        }

        private static Sprite RoundedSprite()
        {
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - Mathf.Clamp(x, 11, 20);
                float dy = y - Mathf.Clamp(y, 11, 20);
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(12 - Mathf.Sqrt(dx * dx + dy * dy))));
            }
            tex.Apply(false, true);
            return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f,
                100, 0, SpriteMeshType.FullRect, Vector4.one * 12);
        }

        private void Build()
        {
            if (!EventSystem.current)
                new GameObject("Chat EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            round = RoundedSprite();
            root = Box(null, "Miku Chat", 0, 0, 0, 0);
            var canvas = root.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 450;
            raycaster = root.gameObject.AddComponent<U.GraphicRaycaster>();

            compact = Card(root, "Reabrir", 0, 0, 174, 44, Ink);
            compact.anchorMin = compact.anchorMax = Vector2.zero;
            Button(compact, "", 15, Mint, Restore, out compactLabel);
            panel = Card(root, "Conversa", 0, 0, Width, Height, Ink);
            panel.anchorMin = panel.anchorMax = Vector2.zero;

            var mark = Card(panel, "Som", 18, 15, 40, 40, Mint);
            int[] bars = { 8, 18, 26, 14, 8 };
            for (int i = 0; i < bars.Length; i++)
                Box(mark, "Barra", 8 + i * 5, (40 - bars[i]) / 2, 3, bars[i])
                    .gameObject.AddComponent<U.Image>().color = Ink;
            Label(panel, "Miku", 70, 11, 180, 25, 20, Mint, true);
            status = Label(panel, "", 70, 36, 194, 20, 13, Muted);
            Button(Card(panel, "Voz", 181, 8, 89, 28, Surface), "Só texto", 13, Mint,
                () =>
                {
                    if (!voice) return;
                    voiceOn = !voiceOn;
                    if (!voiceOn) voice.StopVoice();
                    voiceLabel.text = voiceOn ? "Voz ativa" : "Só texto";
                }, out voiceLabel);
            Button(Card(panel, "Minimizar", 278, 17, 34, 34, Surface),
                "−", 20, Color.white, () => Hide(true), out _);
            Button(Card(panel, "Fechar", 320, 17, 34, 34, Surface),
                "×", 21, Color.white, () => Hide(false), out _);
            Box(panel, "Divisão", 18, 68, 336, 1).gameObject.AddComponent<U.Image>().color = Surface;

            scroll = Box(panel, "Histórico", 18, 82, 336, 270).gameObject.AddComponent<U.ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = U.ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 35;
            var viewport = Box(scroll.transform, "Recorte", 0, 0, 336, 270);
            viewport.gameObject.AddComponent<U.Image>().color = Color.clear;
            viewport.gameObject.AddComponent<U.RectMask2D>();
            scroll.viewport = viewport;
            content = Box(viewport, "Mensagens", 0, 0, 336, 0);
            scroll.content = content;
            var layout = content.gameObject.AddComponent<U.VerticalLayoutGroup>();
            layout.spacing = 10;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<U.ContentSizeFitter>().verticalFit =
                U.ContentSizeFitter.FitMode.PreferredSize;

            var field = Card(panel, "Entrada", 18, 365, 336, 62, Surface);
            var text = Label(field, "", 12, 10, 224, 42, 16, Color.white);
            var hint = Label(field, "Digite uma mensagem...", 12, 10, 224, 42, 16, Muted);
            text.alignment = hint.alignment = TextAnchor.UpperLeft;
            input = field.gameObject.AddComponent<ChatInputField>();
            input.targetGraphic = field.GetComponent<U.Image>();
            input.textComponent = text;
            input.placeholder = hint;
            input.lineType = U.InputField.LineType.MultiLineNewline;
            input.characterLimit = 1000;
            input.customCaretColor = true;
            input.caretColor = Mint;
            input.navigation = new U.Navigation { mode = U.Navigation.Mode.None };
            send = Button(Card(field, "Enviar", 246, 10, 80, 42, Mint), "Enviar", 15, Ink,
                () => { if (continuous) StopLoop(); else if (Dictating) CancelDictation(); else if (pending != null) CancelReply(); else Send(); }, out sendLabel);
            input.onSubmit.AddListener(_ => Send());
            input.onValueChanged.AddListener(_ => Refresh());
            talk = Button(Card(panel, "Falar", 18, 430, 82, 28, Mint), "Falar", 14, Ink,
                () => { if (confirming) StopLoop(); else ToggleDictation(); }, out talkLabel);
            loopButton = Button(Card(panel, "Contínuo", 108, 430, 149, 28, Surface),
                "Modo contínuo", 13, Mint, ToggleLoop, out loopLabel);
            Button(Card(panel, "Memórias", 265, 430, 89, 27, Surface), "Memórias", 13, Mint,
                () => { if (pending == null) { if (continuous || confirming) StopLoop(); DismissChoice(); ListFacts(); Refresh(); } }, out _);
        }
    }
}
