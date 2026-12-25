using System.Collections.Generic;
using UnityEngine;
using MikuAssistant.Core;
using MikuAssistant.Interaction;
using VRM;
using static MikuAssistant.Animation.AvatarActionLibrary;

namespace MikuAssistant.Animation
{
    public class AvatarActionController : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private AssistantController assistant;
        [SerializeField] private AvatarInteractionController interaction;
        [SerializeField] private AvatarExpressionController expressions;

        private readonly Dictionary<string, float> readyAt = new();
        private int layer;
        private float start, end;
        public string CurrentAction { get; private set; }
        public bool IsPlayingAction => CurrentAction != null;
        public float Remaining => IsPlayingAction ? Mathf.Max(0, end - Time.unscaledTime) : 0;

        private bool Safe => assistant && assistant.CurrentState == AssistantState.Idle &&
            interaction && !interaction.HoldingAvatar && !interaction.MenuOpen &&
            animator && animator.isActiveAndEnabled && animator.runtimeAnimatorController;

        private void OnEnable()
        {
            if (assistant) assistant.OnStateChanged += StateChanged;
            if (!interaction) return;
            interaction.OnAvatarClicked += Clicked;
            interaction.OnDragStarted += CancelAction;
            interaction.OnContextMenuRequested += CancelAction;
        }

        private void OnDisable()
        {
            CancelAction();
            if (assistant) assistant.OnStateChanged -= StateChanged;
            if (!interaction) return;
            interaction.OnAvatarClicked -= Clicked;
            interaction.OnDragStarted -= CancelAction;
            interaction.OnContextMenuRequested -= CancelAction;
        }

        private void Clicked(AvatarBodyPart part) => CancelAction();
        private void StateChanged(AssistantState state) => CancelAction();

        public void ReactToReply(string tone, bool allowMotion)
        {
            if (!isActiveAndEnabled || !Safe || IsPlayingAction || !expressions ||
                !expressions.isActiveAndEnabled || expressions.CurrentExpression != BlendShapePreset.Neutral)
                return;

            // O corpo precisa começar antes da expressão para respeitar CanPlayAction.
            var (face, strength, motion) = tone switch
            {
                "happy" => (BlendShapePreset.Joy, 0.55f, null),
                "playful" => (BlendShapePreset.Fun, 0.65f, null),
                "empathetic" => (BlendShapePreset.Sorrow, 0.32f, null),
                "thoughtful" => (BlendShapePreset.Fun, 0.18f, Reflect),
                "musical" => (BlendShapePreset.Fun, 0.55f, MusicIdle),
                "celebrate" => (BlendShapePreset.Joy, 0.8f, ShortDance),
                _ => (BlendShapePreset.Neutral, 0f, null)
            };
            if (face == BlendShapePreset.Neutral) return;
            if (allowMotion && motion != null) PlayAction(motion);
            expressions.PlayExpression(face, strength, 1.8f);
            Debug.Log($"[Chat] Expressão {face}, ação {CurrentAction ?? "nenhuma"}");
        }

        public bool CanPlayAction(string id)
        {
            if (!isActiveAndEnabled || !Safe || IsPlayingAction || !expressions ||
                expressions.CurrentExpression != BlendShapePreset.Neutral ||
                Timing(id).duration <= 0 ||
                (readyAt.TryGetValue(id, out float next) && next > Time.unscaledTime))
                return false;

            int index = animator.GetLayerIndex(Layer);
            return index > 0 && animator.HasState(index, Animator.StringToHash(Layer + "." + id));
        }

        public bool PlayAction(string id)
        {
            if (!CanPlayAction(id)) return false;
            var timing = Timing(id);
            layer = animator.GetLayerIndex(Layer);
            start = Time.unscaledTime;
            end = start + timing.duration;
            readyAt[id] = end + timing.cooldown;
            CurrentAction = id;
            animator.SetLayerWeight(layer, 0);
            animator.Play(Layer + "." + id, layer, 0);
            return true;
        }

        private void Update()
        {
            if (!IsPlayingAction) return;
            if (!Safe || Remaining <= 0 || animator.GetLayerIndex(Layer) != layer)
            {
                CancelAction();
                return;
            }

            // Um estado pode existir mesmo quando a referência ao clip foi perdida.
            if (Time.unscaledTime - start > 0.3f && animator.GetLayerWeight(layer) > 0 &&
                animator.GetCurrentAnimatorClipInfoCount(layer) == 0)
            {
                CancelAction();
                return;
            }
            float progress = Mathf.Min(Time.unscaledTime - start, Remaining) / 0.3f;
            animator.SetLayerWeight(layer, Mathf.SmoothStep(0, 1, progress));
        }

        public void CancelAction()
        {
            if (!IsPlayingAction) return;
            if (animator && animator.runtimeAnimatorController &&
                animator.GetLayerIndex(Layer) == layer)
                animator.SetLayerWeight(layer, 0);
            CurrentAction = null;
        }
    }
}
