using UnityEngine;
using System;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MikuAssistant.Interaction
{
    public class AvatarInteractionController : MonoBehaviour
    {
        [SerializeField]
        private Camera mainCamera;

        [SerializeField]
        private AvatarDragController dragController;

        [SerializeField]
        private float holdDuration = 0.25f;

        [SerializeField]
        private LayerMask interactionLayer = ~0;

        private AvatarHitbox selectedHitbox;
        private float pressTime;
        private bool isHolding;
        public bool HoldingAvatar => isHolding;
        public int BlockThroughFrame { get; set; } = -1;
        public bool MenuOpen { get; set; }
        [SerializeField] private MikuAssistant.UI.AvatarChatUI chat;
        public bool IsOverChat(Vector2 position) => chat && chat.Contains(position);
        private bool dragStarted;

        // Necessidades consultam o histórico antes de a reação registrar o clique atual.
        internal event Action<AvatarBodyPart> BeforeAvatarClicked;
        public event Action<AvatarBodyPart> OnAvatarClicked;
        public event Action OnDragStarted;
        public event Action OnDragEnded;
        public event Action OnContextMenuRequested;

        private void Awake()
        {
            if (mainCamera == null)
                mainCamera = Camera.main;
        }

        private void Update()
        {
            if (MenuOpen || Time.frameCount <= BlockThroughFrame || mainCamera == null || dragController == null)
                return;

#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;

            if (mouse == null)
                return;

            Vector2 position = mouse.position.ReadValue();

            bool pressed = mouse.leftButton.wasPressedThisFrame;
            bool held = mouse.leftButton.isPressed;
            bool released = mouse.leftButton.wasReleasedThisFrame;
            bool rightPressed = mouse.rightButton.wasPressedThisFrame;
#else
            Vector2 position = Input.mousePosition;

            bool pressed = Input.GetMouseButtonDown(0);
            bool held = Input.GetMouseButton(0);
            bool released = Input.GetMouseButtonUp(0);
            bool rightPressed = Input.GetMouseButtonDown(1);
#endif

            // Um arraste iniciado no avatar continua mesmo ao atravessar o painel.
            if (!isHolding && IsOverChat(position)) return;

            if (pressed)
            {
                selectedHitbox = GetHitbox(position);

                if (selectedHitbox != null)
                {
                    pressTime = Time.unscaledTime;
                    isHolding = true;
                    dragStarted = false;
                }
            }

            if (held && isHolding)
            {
                if (!dragStarted &&
                    Time.unscaledTime - pressTime >= holdDuration)
                {
                    dragController.BeginDrag(position);
                    dragStarted = dragController.IsDragging;

                    if (dragStarted)
                    {
                        OnDragStarted?.Invoke();
                        Debug.Log("[Interaction] Dragging iniciado");
                    }
                }

                if (dragStarted)
                    dragController.UpdateDrag(position);
            }

            if (released && isHolding)
            {
                if (dragStarted)
                {
                    dragController.EndDrag();
                    OnDragEnded?.Invoke();

                    Debug.Log("[Interaction] Dragging encerrado");
                }
                else if (selectedHitbox != null)
                {
                    BeforeAvatarClicked?.Invoke(selectedHitbox.BodyPart);
                    OnAvatarClicked?.Invoke(
                        selectedHitbox.BodyPart
                    );

                    Debug.Log(
                        "[Interaction] Clique: " +
                        selectedHitbox.BodyPart
                    );
                }

                isHolding = false;
                dragStarted = false;
                selectedHitbox = null;
            }

            if (!isHolding && rightPressed && GetHitbox(position) != null)
            {
                OnContextMenuRequested?.Invoke();

                Debug.Log("[Interaction] Menu solicitado");
            }
        }

        public bool IsOverAvatar(Vector2 position)
        {
            return mainCamera && mainCamera.pixelRect.Contains(position) && GetHitbox(position) != null;
        }

        private AvatarHitbox GetHitbox(Vector2 position)
        {
            Ray ray = mainCamera.ScreenPointToRay(position);

            if (Physics.Raycast(
                ray,
                out RaycastHit hit,
                1000f,
                interactionLayer,
                QueryTriggerInteraction.Collide))
            {
                return hit.collider.GetComponent<AvatarHitbox>();
            }

            return null;
        }
    }
}
