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
    [Tooltip("Radius der Mittelzone (elliptisch, relativ zur Bildschirmgröße). 1 = reicht bis zum Rand.")]
    [SerializeField, Range(0f, 0.95f)] private float centerRadius = 0.65f;
    [Tooltip("Wahrscheinlichkeit, dass ein Splash in der Mittelzone erscheint (0.05 = 5%).")]
    [SerializeField, Range(0f, 1f)] private float centerSpawnChance = 0.05f;

    [Header("Transparenz")]
    [Tooltip("Deckkraft der Splashes ab dem Erscheinen (1 = voll deckend).")]
    [SerializeField, Range(0.05f, 1f)] private float splashAlpha = 0.6f;

    [Header("Fade nach Position")]
    [Tooltip("Faktor auf die Fade-Dauer für Splashes genau in der Mitte (z.B. 0.2 = 5x schneller transparent). Steigt bis zum Rand der Mittelzone auf 1.")]
    [SerializeField, Range(0.05f, 1f)] private float centerFadeMultiplier = 0.2f;

    [Header("End-Screen Splashes")]
    [Tooltip("Anzahl der Splashes, die nach den End-Stickern auf dem End-Screen erscheinen.")]
    [SerializeField] private int endSplashCount = 12;
    [Tooltip("Zeit zwischen zwei End-Splashes in Sekunden.")]
    [SerializeField] private float endSplashInterval = 0.12f;
    [Tooltip("Optional: Farben für die End-Splashes. Leer = Farben der Splashes aus der Runde.")]
    [SerializeField] private Color[] endSplashColors;

    private Color currentSplashColor = Color.white;
    private readonly List<GameObject> activeSplashes = new List<GameObject>();
    private readonly List<Color> roundSplashColors = new List<Color>();
    private Coroutine endSplashCoroutine;

    private void OnEnable()
    {
        EventManager.OnSplashCreated += SetSplashColor;
        EventManager.OnMayhemScoreChanged += CreateSplash;
        EventManager.OnEndStickersFinished += StartEndSplashes;
    }

    private void OnDisable()
    {
        EventManager.OnSplashCreated -= SetSplashColor;
        EventManager.OnMayhemScoreChanged -= CreateSplash;
        EventManager.OnEndStickersFinished -= StartEndSplashes;
    }

    private void SetSplashColor(Color color)
    {
        currentSplashColor = color;
        if (!roundSplashColors.Contains(color)) roundSplashColors.Add(color);
    }

    private void StartEndSplashes()
    {
        if (endSplashCoroutine != null) StopCoroutine(endSplashCoroutine);
        endSplashCoroutine = StartCoroutine(EndSplashBurst());
    }

    private IEnumerator EndSplashBurst()
    {
        for (int i = 0; i < endSplashCount; i++)
        {
            CreateSplash(GetEndSplashColor(), persistent: true);
            yield return new WaitForSeconds(endSplashInterval);
        }
        endSplashCoroutine = null;
    }

    private Color GetEndSplashColor()
    {
        if (endSplashColors != null && endSplashColors.Length > 0)
            return endSplashColors[Random.Range(0, endSplashColors.Length)];
        if (roundSplashColors.Count > 0)
            return roundSplashColors[Random.Range(0, roundSplashColors.Count)];
        return currentSplashColor;
    }

    private void CreateSplash()
    {
        CreateSplash(currentSplashColor);
    }

    private void CreateSplash(Color color, bool persistent = false)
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
        Color startColor = color;
        startColor.a *= splashAlpha;
        splashImage.color = startColor;
        splashImage.raycastTarget = false;

        float randomScale = Random.Range(minScale, maxScale);

        RectTransform rectTransform = splashObj.GetComponent<RectTransform>();
        rectTransform.sizeDelta = splashSize;
        rectTransform.anchoredPosition = GetRandomScreenPosition(randomScale, out float centerFactor);
        rectTransform.localRotation = Quaternion.Euler(0, 0, Random.Range(-30f, 30f));

        splashObj.transform.localScale = Vector3.zero;

        // In der Mittelzone kürzerer Fade (je näher an der Mitte, desto kürzer), außerhalb normal
        float fadeTime = fadeDuration * Mathf.Lerp(centerFadeMultiplier, 1f, centerFactor);

        // End-Screen-Splashes bleiben stehen: kein Fade und nicht vom Limit betroffen
        if (!persistent) activeSplashes.Add(splashObj);
        StartCoroutine(AnimateSplash(splashObj, randomScale, fadeTime, persistent));
    }

    /// <summary>
    /// Liefert eine zufällige Position. Mit centerSpawnChance landet der Splash in der
    /// (elliptischen) Mittelzone, sonst gleichmäßig verteilt im Bereich außerhalb davon.
    /// centerFactor: 0 = genau in der Mitte, 1 = am Rand der Mittelzone oder außerhalb.
    /// </summary>
    private Vector2 GetRandomScreenPosition(float scale, out float centerFactor)
    {
        RectTransform canvasRect = hudCanvas.GetComponent<RectTransform>();

        float maxX = Mathf.Max(0f, (canvasRect.rect.width / 2f) - (splashSize.x * scale / 2f));
        float maxY = Mathf.Max(0f, (canvasRect.rect.height / 2f) - (splashSize.y * scale / 2f));

        Vector2 normalized;
        bool spawnInCenter = centerRadius > 0f && Random.value < centerSpawnChance;

        if (spawnInCenter)
        {
            // Gleichmäßig verteilt innerhalb der Mittelzone
            normalized = Random.insideUnitCircle * centerRadius;
        }
        else
        {
            // Gleichmäßig im Bereich außerhalb der Mittelzone (Rejection Sampling)
            normalized = Vector2.one;
            for (int i = 0; i < 30; i++)
            {
                Vector2 candidate = new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f));
                if (candidate.magnitude >= centerRadius)
                {
                    normalized = candidate;
                    break;
                }
            }
        }

        centerFactor = centerRadius > 0f ? Mathf.Clamp01(normalized.magnitude / centerRadius) : 1f;
        return new Vector2(normalized.x * maxX, normalized.y * maxY);
    }

    private IEnumerator AnimateSplash(GameObject splashObj, float targetScale, float fadeTime, bool persistent = false)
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
        if (persistent) yield break;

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
