using UnityEngine;
using MikuAssistant.Core;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MikuAssistant.Avatar
{
    public class AvatarLookController : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private AssistantController assistant;
        [SerializeField] private Animator animator;
        [SerializeField] private Camera targetCamera;
        [SerializeField] private Transform lookTarget;
        [SerializeField] private MikuAssistant.Desktop.DesktopWindowController desktopWindow;

        [Header("Configuracoes")]
        [SerializeField] private float smoothSpeed = 6f;
        [SerializeField] private float maxYaw = 25f;
        [SerializeField] private float maxPitch = 15f;
        [SerializeField] private float targetDistance = 2f;

        [Range(0f, 1f)]
        [SerializeField] private float headWeight = 0.5f;

        [Header("Preferências")]
[SerializeField]
private bool followCursor = true;

public bool FollowCursorEnabled => followCursor;

public void SetFollowCursor(bool enabled)
{
    followCursor = enabled;
}

public void ToggleFollowCursor()
{
    SetFollowCursor(!followCursor);
}

        private Transform head;
        private float currentYaw;
        private float currentPitch;

        private void Start()
        {
            if (targetCamera == null)
                targetCamera = Camera.main;

            if (animator != null && animator.isHuman)
                head = animator.GetBoneTransform(
                    HumanBodyBones.Head
                );

            if (head == null || targetCamera == null ||
                lookTarget == null)
            {
                Debug.LogError(
                    "[Look] Referencias invalidas."
                );

                enabled = false;
                return;
            }

            lookTarget.position = head.position
                + targetCamera.transform.forward
                * -targetDistance;
        }

        private void LateUpdate()
        {
            bool canLook = CanFollowCursor();

            float yaw = 0f;
            float pitch = 0f;

            if (canLook)
            {
                Vector3 mouse = GetMousePosition();

                Vector3 viewport =
                    targetCamera.ScreenToViewportPoint(mouse);

                float x = Mathf.Clamp(
                    viewport.x * 2f - 1f, -1f, 1f
                );

                float y = Mathf.Clamp(
                    viewport.y * 2f - 1f, -1f, 1f
                );

                yaw = x * maxYaw;
                pitch = y * maxPitch;
            }

            float t = 1f - Mathf.Exp(
                -smoothSpeed * Time.deltaTime
            );

            currentYaw = Mathf.Lerp(
                currentYaw, yaw, t
            );

            currentPitch = Mathf.Lerp(
                currentPitch, pitch, t
            );

            Vector3 direction =
                -targetCamera.transform.forward
                + targetCamera.transform.right
                * Mathf.Tan(currentYaw * Mathf.Deg2Rad)
                + targetCamera.transform.up
                * Mathf.Tan(currentPitch * Mathf.Deg2Rad);

            lookTarget.position = head.position
                + direction.normalized * targetDistance;
        }

        private Vector3 GetMousePosition()
        {
            if (desktopWindow && desktopWindow.TryGetCursorPosition(out var cursor))
                return cursor;

#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null)
                return Mouse.current.position.ReadValue();

            return new Vector3(
                Screen.width / 2f,
                Screen.height / 2f,
                0f
            );
#else
            return Input.mousePosition;
#endif
        }

        private bool CanFollowCursor()
{
    if (!followCursor)
        return false;

    if (assistant == null)
        return true;

    switch (assistant.CurrentState)
    {
        case AssistantState.Sleeping:
        case AssistantState.Dancing:
        case AssistantState.Dragging:
            return false;

        default:
            return true;
    }
}

        private void OnAnimatorIK(int layerIndex)
        {
            if (animator == null || lookTarget == null)
                return;

            float weight = CanFollowCursor() ? 1f : 0f;

            animator.SetLookAtWeight(
                weight,
                0f,
                headWeight,
                0f,
                0.5f
            );

            animator.SetLookAtPosition(
                lookTarget.position
            );
        }
    }
}
