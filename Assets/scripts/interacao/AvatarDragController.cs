using UnityEngine;

namespace MikuAssistant.Interaction
{
    public class AvatarDragController : MonoBehaviour
    {
        [SerializeField]
        private Transform avatarRoot;

        [SerializeField]
        private Camera mainCamera;

        private bool isDragging;
        private Vector3 offset;
        private Plane dragPlane;

        public bool IsDragging => isDragging;

        private void Awake()
        {
            if (mainCamera == null)
                mainCamera = Camera.main;
        }

        public void BeginDrag(Vector2 mousePosition)
        {
            if (avatarRoot == null || mainCamera == null)
                return;

            dragPlane = new Plane(
                mainCamera.transform.forward,
                avatarRoot.position
            );

            Ray ray = mainCamera.ScreenPointToRay(
                mousePosition
            );

            if (dragPlane.Raycast(ray, out float distance))
            {
                offset = avatarRoot.position
                    - ray.GetPoint(distance);

                isDragging = true;
            }
        }

        public void UpdateDrag(Vector2 mousePosition)
        {
            if (!isDragging)
                return;

            Ray ray = mainCamera.ScreenPointToRay(
                mousePosition
            );

            if (dragPlane.Raycast(ray, out float distance))
            {
                avatarRoot.position =
                    ray.GetPoint(distance) + offset;
            }
        }

        public void EndDrag()
        {
            isDragging = false;
        }
    }
}