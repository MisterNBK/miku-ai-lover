using System.Collections;
using UnityEngine;

namespace MikuAssistant.Avatar
{
    public class AvatarBlinkController : MonoBehaviour
    {
        [SerializeField]
        private AvatarFaceController face;

        [Header("Intervalo entre piscadas")]
        [SerializeField]
        private float minInterval = 2f;

        [SerializeField]
        private float maxInterval = 6f;

        [Header("Velocidade da piscada")]
        [SerializeField]
        private float closeDuration = 0.08f;

        [SerializeField]
        private float openDuration = 0.12f;

        private Coroutine blinkRoutine;

        private void OnEnable()
        {
            blinkRoutine = StartCoroutine(BlinkLoop());
        }

        private void OnDisable()
        {
            if (blinkRoutine != null)
                StopCoroutine(blinkRoutine);

            if (face != null)
                face.SetBlink(0f);
        }

        private IEnumerator BlinkLoop()
        {
            while (true)
            {
                float interval = Random.Range(
                    minInterval,
                    maxInterval
                );

                yield return new WaitForSeconds(interval);

                if (face != null)
                    yield return Blink();
            }
        }

        private IEnumerator Blink()
        {
            float elapsed = 0f;

            // Fecha os olhos.
            while (elapsed < closeDuration)
            {
                elapsed += Time.deltaTime;

                face.SetBlink(
                    Mathf.Lerp(
                        0f,
                        1f,
                        elapsed / closeDuration
                    )
                );

                yield return null;
            }

            face.SetBlink(1f);

            yield return new WaitForSeconds(0.04f);

            elapsed = 0f;

            // Abre os olhos.
            while (elapsed < openDuration)
            {
                elapsed += Time.deltaTime;

                face.SetBlink(
                    Mathf.Lerp(
                        1f,
                        0f,
                        elapsed / openDuration
                    )
                );

                yield return null;
            }

            face.SetBlink(0f);
        }
    }
}