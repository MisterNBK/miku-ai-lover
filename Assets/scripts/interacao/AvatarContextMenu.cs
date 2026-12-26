using UnityEngine;
using UnityEngine.UI;
using MikuAssistant.Core;
using MikuAssistant.Avatar;
using MikuAssistant.Desktop;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MikuAssistant.Interaction
{
    [DisallowMultipleComponent]
    public class AvatarContextMenu : MonoBehaviour
    {
        [SerializeField] AvatarInteractionController interaction;
        [SerializeField] AssistantController assistant;
        [SerializeField] AvatarLookController look;
        [SerializeField] DesktopWindowController window;
        [SerializeField] Transform avatarRoot;
        [SerializeField] MikuAssistant.UI.AvatarChatUI chat;

        RectTransform canvasRoot, panel;
        CanvasGroup fade;
        Font font;
        Text status;
        readonly Text[] labels = new Text[10];
        readonly Image[] rows = new Image[10];
        Vector3 originalScale;
        Vector2 anchor;
        int pressed = -1, opened;
        float size = 1;
        bool visible, settings;
        const float W = 272, H = 462;
        static readonly Color32 Mint = new Color32(98,237,211,255);
        static readonly Color32 Pink = new Color32(255,149,186,255);

        void Awake()
        {
            if (!interaction) interaction = GetComponent<AvatarInteractionController>();
            if (!assistant || !interaction || !look || !window || !avatarRoot)
            {
                Debug.LogError("[Menu] Confira os cinco campos do Inspector.", this);
                enabled = false;
                return;
            }
            originalScale = avatarRoot.localScale;
            Build();
        }

        void OnEnable()
        {
            if (interaction) interaction.OnContextMenuRequested += Open;
        }

        void OnDisable()
        {
            if (interaction) interaction.OnContextMenuRequested -= Open;
            Close();
            if (panel) panel.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (canvasRoot) Destroy(canvasRoot.gameObject);
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) Close();
        }

        void Open()
        {
            if (!isActiveAndEnabled || interaction.HoldingAvatar) return;
            anchor = Pointer();
            settings = false;
            visible = interaction.MenuOpen = true;
            opened = Time.frameCount;
            pressed = -1;
            panel.gameObject.SetActive(true);
            Position();
            Refresh();
        }

        void Close()
        {
            if (!visible) return;
            visible = false;
            pressed = -1;
            if (interaction)
            {
                interaction.MenuOpen = false;
                // O clique que fechou o menu não pode atingir a personagem.
                interaction.BlockThroughFrame = Time.frameCount;
            }
        }

        static Vector2 Pointer()
        {
#if ENABLE_INPUT_SYSTEM
            return Mouse.current == null ? Vector2.zero : Mouse.current.position.ReadValue();
#else
            return Input.mousePosition;
#endif
        }

        void Position()
        {
            float scale = Mathf.Clamp(Mathf.Min((Screen.width-12)/W,
                (Screen.height-12)/H), 0.01f, 1f);
            panel.localScale = Vector3.one * scale;
            panel.anchoredPosition = new Vector2(
                Mathf.Clamp(anchor.x + 6, 6, Screen.width-W*scale-6),
                Mathf.Clamp(anchor.y - 6, H*scale+6, Screen.height-6));
        }

        // O Canvas desenha a interface. A leitura direta dispensa EventSystem.
        void Update()
        {
            if (!panel.gameObject.activeSelf) return;
            fade.alpha = Mathf.MoveTowards(fade.alpha, visible ? 1 : 0,
                Time.unscaledDeltaTime * 10);
            if (!visible)
            {
                if (fade.alpha <= 0) panel.gameObject.SetActive(false);
                return;
            }
            Position();
            if (opened == Time.frameCount) return;
#if ENABLE_INPUT_SYSTEM
            var m = Mouse.current;
            if (m == null) { Close(); return; }
            bool cancel = m.rightButton.wasPressedThisFrame ||
                (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame);
            bool down = m.leftButton.wasPressedThisFrame;
            bool up = m.leftButton.wasReleasedThisFrame;
#else
            bool cancel = Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Escape);
            bool down = Input.GetMouseButtonDown(0);
            bool up = Input.GetMouseButtonUp(0);
#endif
            Vector2 p = Pointer();
            if (cancel || (down && !RectTransformUtility.RectangleContainsScreenPoint(panel,p)))
            {
                Close();
                return;
            }
            int hover = -1;
            for (int i=0; i<rows.Length; i++)
            {
                bool over = (i >= 2 || (i == 0 && chat)) &&
                    RectTransformUtility.RectangleContainsScreenPoint(rows[i].rectTransform,p);
                if (over) hover = i;
                rows[i].color = over ? new Color32(36,83,85,255) : new Color32(37,45,59,255);
            }
            if (down) pressed = hover;
            if (up)
            {
                if (pressed >= 0 && hover == pressed) SelectRow(hover);
                pressed = -1;
            }
        }

        void SelectRow(int index)
        {
            switch (index)
            {
                case 0:
                    Close();
                    if (chat) chat.Open();
                    return;
                case 2:
                    assistant.SetState(assistant.CurrentState == AssistantState.Dancing
                        ? AssistantState.Idle : AssistantState.Dancing);
                    Close(); return;
                case 3:
                    assistant.SetState(assistant.CurrentState == AssistantState.Sleeping
                        ? AssistantState.Idle : AssistantState.Sleeping);
                    Close(); return;
                case 4: Resize(size - .1f); break;
                case 5: Resize(size + .1f); break;
                case 6: look.ToggleFollowCursor(); break;
                case 7: window.ToggleAlwaysOnTop(); break;
                case 8:
                    if (settings)
                    {
                        Resize(1);
                        look.SetFollowCursor(true);
                        window.SetAlwaysOnTop(true);
                    }
                    settings = !settings;
                    break;
                case 9:
                    Close();
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit();
#endif
                    return;
            }
            Refresh();
        }

        void Resize(float value)
        {
            size = Mathf.Clamp(value,.5f,1.5f);
            avatarRoot.localScale = originalScale * size;
        }

        void Refresh()
        {
            status.text = assistant.CurrentState + "   /   Tamanho " + Mathf.RoundToInt(size*100) + "%";
            labels[0].text = chat ? "Conversar" : "Conversar (indisponível)";
            labels[1].text = chat ? "Ditado: Conversar > Falar" : "Ditado indisponível";
            labels[2].text = assistant.CurrentState == AssistantState.Dancing ? "Parar de dançar" : "Dançar";
            labels[3].text = assistant.CurrentState == AssistantState.Sleeping ? "Acordar" : "Dormir";
            labels[4].text = "Diminuir tamanho    -10%";
            labels[5].text = "Aumentar tamanho    +10%";
            labels[6].text = "Seguir cursor     " + (look.FollowCursorEnabled ? "Sim" : "Não");
            labels[7].text = "Sempre no topo     " + (window.AlwaysOnTopEnabled ? "Sim" : "Não");
            labels[8].text = settings ? "Confirmar restauração" : "Restaurar ajustes";
            labels[9].text = "Sair";
        }

        RectTransform Box(string title, Transform parent,float x,float y,float w,float h)
        {
            var r = new GameObject(title,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);
            r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
            r.sizeDelta = new Vector2(w,h);
            r.anchoredPosition = new Vector2(x,-y);
            return r;
        }

        Text Label(Transform parent, string title, int y, int pixels, Color color)
        {
            var t = Box("Texto",parent,12,y,232,32).gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = pixels;
            t.alignment = TextAnchor.MiddleLeft;
            t.color = color;
            t.text = title;
            t.raycastTarget = false;
            return t;
        }

        void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            canvasRoot = Box("AssistantCanvas",null,0,0,0,0);
            var canvas = canvasRoot.gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            panel = Box("ContextMenu",canvasRoot,0,0,W,H);
            panel.anchorMin = panel.anchorMax = Vector2.zero;
            panel.gameObject.AddComponent<Image>().color = new Color32(21,26,38,255);
            fade = panel.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = 0;
            Box("Destaque",panel,0,0,W,4).gameObject.AddComponent<Image>().color = Mint;
            Label(panel,"MIKU   /   ASSISTENTE",7,17,Mint).fontStyle = FontStyle.Bold;
            status = Label(panel,"",31,14,Color.white);
            for (int i=0;i<rows.Length;i++)
            {
                var r = Box("Item "+i,panel,8,66+i*39,256,35);
                rows[i] = r.gameObject.AddComponent<Image>();
                rows[i].color = new Color32(37,45,59,255);
                Color tone = Color.white;
                if (i==1) tone = new Color32(154,167,183,255);
                if (i==0) tone = Mint;
                if (i==9) tone = Pink;
                labels[i] = Label(r,"",1,15,tone);
            }
            panel.gameObject.SetActive(false);
        }
    }
}
