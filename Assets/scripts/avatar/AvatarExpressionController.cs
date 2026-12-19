using UnityEngine;
using System.Collections;
using VRM;
using MikuAssistant.Avatar;

public class AvatarExpressionController : MonoBehaviour
{
    [Header("Referências")]
    [SerializeField]
    private AvatarFaceController faceController;

    [Header("Configuração")]
    [SerializeField]
    private float transitionDuration = 0.2f;

    private Coroutine expressionRoutine;

    private BlendShapePreset currentExpression =
        BlendShapePreset.Neutral;

    private float currentWeight;

    public BlendShapePreset CurrentExpression =>
        currentExpression;

    public void PlayExpression(
        BlendShapePreset expression,
        float intensity = 1f,
        float duration = 2f)
    {
        if (faceController == null)
        {
            Debug.LogWarning(
                "[Expression] Face Controller não configurado."
            );

            return;
        }

        StopExpression();

        expressionRoutine = StartCoroutine(
            ExpressionRoutine(
                expression,
                Mathf.Clamp01(intensity),
                Mathf.Max(0f, duration)
            )
        );
    }

    private IEnumerator ExpressionRoutine(
        BlendShapePreset expression,
        float intensity,
        float duration)
    {
        currentExpression = expression;

        yield return Transition(
            expression,
            0f,
            intensity
        );

        yield return new WaitForSecondsRealtime(duration);

        yield return Transition(
            expression,
            intensity,
            0f
        );

        currentExpression = BlendShapePreset.Neutral;
        currentWeight = 0f;
        expressionRoutine = null;
    }

    private IEnumerator Transition(
        BlendShapePreset expression,
        float from,
        float to)
    {
        float elapsed = 0f;
        float time = Mathf.Max(0.01f, transitionDuration);

        while (elapsed < time)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(elapsed / time);

            currentWeight = Mathf.Lerp(
                from,
                to,
                Mathf.SmoothStep(0f, 1f, t)
            );

            faceController.SetExpression(
                expression,
                currentWeight
            );

            yield return null;
        }

        currentWeight = to;

        faceController.SetExpression(expression, to);
    }

    public void StopExpression()
    {
        if (expressionRoutine != null)
        {
            StopCoroutine(expressionRoutine);
            expressionRoutine = null;
        }

        if (faceController != null &&
            currentExpression != BlendShapePreset.Neutral)
        {
            faceController.SetExpression(
                currentExpression,
                0f
            );
        }

        currentExpression = BlendShapePreset.Neutral;
        currentWeight = 0f;
    }

    private void OnDisable()
    {
        StopExpression();
    }
}