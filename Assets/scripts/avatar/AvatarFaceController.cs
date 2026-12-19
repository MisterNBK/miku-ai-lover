using UnityEngine;
using VRM;

namespace MikuAssistant.Avatar
{
    public class AvatarFaceController : MonoBehaviour
    {
        [SerializeField]
        private VRMBlendShapeProxy blendShapeProxy;

        public void SetExpression(
            BlendShapePreset preset,
            float weight)
        {
            if (blendShapeProxy == null)
                return;

            BlendShapeKey key =
                BlendShapeKey.CreateFromPreset(preset);

            blendShapeProxy.ImmediatelySetValue(
                key,
                Mathf.Clamp01(weight)
            );
        }

        public void SetBlink(float weight)
        {
            SetExpression(
                BlendShapePreset.Blink,
                weight
            );
        }

        public void ResetExpressions()
        {
            SetExpression(BlendShapePreset.Joy, 0f);
            SetExpression(BlendShapePreset.Angry, 0f);
            SetExpression(BlendShapePreset.Sorrow, 0f);
            SetExpression(BlendShapePreset.Fun, 0f);
        }
    }
}