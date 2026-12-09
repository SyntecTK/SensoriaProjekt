using UnityEngine;

public class PoliceLightStarter : MonoBehaviour
{
    [SerializeField] private Light light01;
    [SerializeField] private Light light02;

    private Coroutine sirenRoutine;

    private void OnEnable()
    {
        EventManager.OnSirenStart += HandleSirenStart;
        EventManager.OnGameEnd += HandleGameEnd;
    }

    private void OnDisable()
    {
        EventManager.OnSirenStart -= HandleSirenStart;
        EventManager.OnGameEnd -= HandleGameEnd;

        if (sirenRoutine != null)
        {
            StopCoroutine(sirenRoutine);
            sirenRoutine = null;
        }
    }

    private void HandleSirenStart()
    {
        if (light01 == null || light02 == null)
        {
            Debug.LogWarning("Both police lights must be assigned.", this);
            return;
        }

        if (sirenRoutine != null)
        {
            StopCoroutine(sirenRoutine);
        }

        sirenRoutine = StartCoroutine(RunSirenRoutine());
    }

    private void HandleGameEnd()
    {
        if (sirenRoutine != null)
        {
            StopCoroutine(sirenRoutine);
            sirenRoutine = null;
        }
    }

    private System.Collections.IEnumerator RunSirenRoutine()
    {
        const float holdDuration = 1f;
        const float fadeDuration = 1f;

        float light01Intensity = light01.intensity;
        float light02Intensity = light02.intensity;

        light01.enabled = true;
        light02.enabled = true;
        light01.color = Color.red;
        light02.color = Color.blue;

        while (true)
        {
            yield return SetSirenPhase(
                light01, light02,
                light01Intensity, 0f,
                holdDuration);

            yield return FadeSirenPhase(
                light01, light02,
                light01Intensity, light02Intensity,
                fadeDuration);

            yield return SetSirenPhase(
                light02, light01,
                light02Intensity, 0f,
                holdDuration);

            yield return FadeSirenPhase(
                light02, light01,
                light02Intensity, light01Intensity,
                fadeDuration);
        }
    }

    private System.Collections.IEnumerator SetSirenPhase(
        Light activeLight,
        Light inactiveLight,
        float activeIntensity,
        float inactiveIntensity,
        float duration)
    {
        activeLight.intensity = activeIntensity;
        inactiveLight.intensity = inactiveIntensity;

        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    private System.Collections.IEnumerator FadeSirenPhase(
        Light fadingOutLight,
        Light fadingInLight,
        float fadingOutIntensity,
        float fadingInIntensity,
        float duration)
    {
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsedTime / duration);
            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

            fadingOutLight.intensity = Mathf.Lerp(fadingOutIntensity, 0f, smoothProgress);
            fadingInLight.intensity = Mathf.Lerp(0f, fadingInIntensity, smoothProgress);
            yield return null;
        }

        fadingOutLight.intensity = 0f;
        fadingInLight.intensity = fadingInIntensity;
    }
}
