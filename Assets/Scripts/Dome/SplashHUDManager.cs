using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SplashHUDManager : MonoBehaviour
{
    [SerializeField] private Canvas hudCanvas;
    [SerializeField] private Sprite splashSprite;
    [SerializeField] private float growDuration = 0.5f;
    [SerializeField] private float fadeDuration = 0.8f;
    [SerializeField] private float minScale = 0.8f;
    [SerializeField] private float maxScale = 1.5f;
    [SerializeField] private Vector2 splashSize = new Vector2(100, 100);

    [Header("Limit")]
    [Tooltip("Maximale Anzahl gleichzeitig sichtbarer Splashes. Bei Überschreitung wird der älteste entfernt.")]
    [SerializeField] private int maxSplashes = 15;

    [Header("Platzierung")]
    [Tooltip("Wie stark Splashes die Bildschirmmitte meiden. 0 = gleichmäßig verteilt, höher = mehr am Rand.")]
    [SerializeField, Range(0f, 5f)] private float centerAvoidance = 1.5f;

    [Header("Fade nach Position")]
    [Tooltip("Faktor auf die Fade-Dauer für Splashes genau in der Mitte (z.B. 0.25 = 4x schneller transparent).")]
    [SerializeField, Range(0.05f, 1f)] private float centerFadeMultiplier = 0.25f;

    private Color currentSplashColor = Color.white;
    private readonly List<GameObject> activeSplashes = new List<GameObject>();

    private void OnEnable()
    {
        EventManager.OnSplashCreated += SetSplashColor;
        EventManager.OnMayhemScoreChanged += CreateSplash;
    }

    private void OnDisable()
    {
        EventManager.OnSplashCreated -= SetSplashColor;
        EventManager.OnMayhemScoreChanged -= CreateSplash;
    }

    private void SetSplashColor(Color color)
    {
        currentSplashColor = color;
    }

    private void CreateSplash()
    {
        if (hudCanvas == null || splashSprite == null)
        {
            Debug.LogWarning("SplashHUDManager: Canvas oder Sprite nicht zugewiesen!");
            return;
        }

        // Limit einhalten: älteste Splashes entfernen
        activeSplashes.RemoveAll(s => s == null);
        while (activeSplashes.Count >= Mathf.Max(1, maxSplashes))
        {
            GameObject oldest = activeSplashes[0];
            activeSplashes.RemoveAt(0);
            if (oldest != null) Destroy(oldest);
        }

        GameObject splashObj = new GameObject("Splash");
        splashObj.transform.SetParent(hudCanvas.transform, false);

        Image splashImage = splashObj.AddComponent<Image>();
        splashImage.sprite = splashSprite;
        splashImage.color = currentSplashColor;
        splashImage.raycastTarget = false;

        float randomScale = Random.Range(minScale, maxScale);

        RectTransform rectTransform = splashObj.GetComponent<RectTransform>();
        rectTransform.sizeDelta = splashSize;
        rectTransform.anchoredPosition = GetRandomScreenPosition(randomScale, out float edgeDistance);
        rectTransform.localRotation = Quaternion.Euler(0, 0, Random.Range(-30f, 30f));

        splashObj.transform.localScale = Vector3.zero;

        // Je näher an der Mitte (edgeDistance -> 0), desto kürzer der Fade
        float fadeTime = fadeDuration * Mathf.Lerp(centerFadeMultiplier, 1f, edgeDistance);

        activeSplashes.Add(splashObj);
        StartCoroutine(AnimateSplash(splashObj, randomScale, fadeTime));
    }

    /// <summary>
    /// Liefert eine zufällige Position, die den Rand bevorzugt.
    /// edgeDistance: 0 = genau in der Mitte, 1 = am Rand.
    /// </summary>
    private Vector2 GetRandomScreenPosition(float scale, out float edgeDistance)
    {
        RectTransform canvasRect = hudCanvas.GetComponent<RectTransform>();

        float maxX = Mathf.Max(0f, (canvasRect.rect.width / 2f) - (splashSize.x * scale / 2f));
        float maxY = Mathf.Max(0f, (canvasRect.rect.height / 2f) - (splashSize.y * scale / 2f));

        Vector2 normalized = Vector2.zero;
        edgeDistance = 0f;

        // Rejection Sampling: Positionen nahe der Mitte werden seltener akzeptiert
        for (int i = 0; i < 10; i++)
        {
            normalized = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f));
            edgeDistance = Mathf.Max(Mathf.Abs(normalized.x), Mathf.Abs(normalized.y));

            if (Random.value <= Mathf.Pow(edgeDistance, centerAvoidance))
                break;
        }

        return new Vector2(normalized.x * maxX, normalized.y * maxY);
    }

    private IEnumerator AnimateSplash(GameObject splashObj, float targetScale, float fadeTime)
    {
        Image splashImage = splashObj.GetComponent<Image>();
        float elapsedTime = 0f;

        while (elapsedTime < growDuration)
        {
            if (splashObj == null) yield break;
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / growDuration;
            splashObj.transform.localScale = Vector3.one * Mathf.Lerp(0, targetScale, progress);
            yield return null;
        }
        if (splashObj == null) yield break;
        splashObj.transform.localScale = Vector3.one * targetScale;

        float startAlpha = splashImage.color.a;
        elapsedTime = 0f;
        while (elapsedTime < fadeTime)
        {
            if (splashObj == null) yield break;
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / fadeTime;
            Color color = splashImage.color;
            color.a = Mathf.Lerp(startAlpha, 0, progress);
            splashImage.color = color;
            yield return null;
        }

        activeSplashes.Remove(splashObj);
        if (splashObj != null) Destroy(splashObj);
    }
}
