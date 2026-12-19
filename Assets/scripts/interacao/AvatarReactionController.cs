using UnityEngine;
using VRM;

namespace MikuAssistant.Interaction
{
    public class AvatarReactionController : MonoBehaviour
    {
        [Header("Referências")]

        [SerializeField]
        private AvatarInteractionController interactionController;

        [SerializeField]
        private AvatarInteractionHistory interactionHistory;

        [SerializeField]
        private AvatarExpressionController expressionController;

        [Header("Configuração das reações")]

        [SerializeField]
        private int happyThreshold = 3;

        [SerializeField]
        private int angryThreshold = 8;

        [SerializeField]
        private float reactionDuration = 2f;

        private void OnEnable()
        {
            if (interactionController == null)
                return;

            interactionController.OnAvatarClicked +=
                HandleAvatarClicked;

            interactionController.OnDragStarted +=
                HandleDragStarted;

            interactionController.OnDragEnded +=
                HandleDragEnded;
        }

        private void OnDisable()
        {
            if (interactionController == null)
                return;

            interactionController.OnAvatarClicked -=
                HandleAvatarClicked;

            interactionController.OnDragStarted -=
                HandleDragStarted;

            interactionController.OnDragEnded -=
                HandleDragEnded;
        }

        private void HandleAvatarClicked(AvatarBodyPart part)
        {
            if (interactionHistory == null ||
                expressionController == null)
                return;

            interactionHistory.RegisterInteraction(part);

            int total =
                interactionHistory.GetRecentInteractionCount();

            int headInteractions =
                interactionHistory.GetRecentInteractionCount(
                    AvatarBodyPart.Head
                );

            if (total >= angryThreshold)
            {
                React(
                    BlendShapePreset.Angry,
                    1f,
                    3f
                );

                Debug.Log("[Reaction] Miku ficou irritada");

                return;
            }

            switch (part)
            {
                case AvatarBodyPart.Head:

                    if (headInteractions >= happyThreshold)
                    {
                        React(
                            BlendShapePreset.Joy,
                            1f,
                            3f
                        );

                        Debug.Log(
                            "[Reaction] Miku está muito feliz"
                        );
                    }
                    else
                    {
                        React(
                            BlendShapePreset.Joy,
                            0.7f,
                            reactionDuration
                        );

                        Debug.Log(
                            "[Reaction] Carinho na cabeça"
                        );
                    }

                    break;

                case AvatarBodyPart.Body:

                    React(
                        BlendShapePreset.Fun,
                        0.8f,
                        reactionDuration
                    );

                    Debug.Log("[Reaction] Toque no corpo");

                    break;

                case AvatarBodyPart.Legs:

                    React(
                        BlendShapePreset.Sorrow,
                        0.6f,
                        reactionDuration
                    );

                    Debug.Log("[Reaction] Toque nas pernas");

                    break;
            }
        }

        private void HandleDragStarted()
        {
            React(
                BlendShapePreset.Sorrow,
                0.8f,
                2f
            );

            Debug.Log("[Reaction] Miku foi levantada");
        }

        private void HandleDragEnded()
        {
            React(
                BlendShapePreset.Joy,
                0.5f,
                1.5f
            );

            Debug.Log("[Reaction] Miku foi solta");
        }

        private void React(
            BlendShapePreset expression,
            float intensity,
            float duration)
        {
            if (expressionController == null)
                return;

            expressionController.PlayExpression(
                expression,
                intensity,
                duration
            );
        }
    }
}