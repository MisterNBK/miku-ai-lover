using UnityEngine;

namespace MikuAssistant.Interaction
{
    public enum AvatarBodyPart
    {
        Head,
        Body,
        Legs
    }

    [RequireComponent(typeof(Collider))]
    public class AvatarHitbox : MonoBehaviour
    {
        [SerializeField]
        private AvatarBodyPart bodyPart;

        public AvatarBodyPart BodyPart => bodyPart;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }
    }
}