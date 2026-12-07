using System.Collections;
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

    private Color currentSplashColor = Color.white;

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

        GameObject splashObj = new GameObject("Splash");
        splashObj.transform.SetParent(hudCanvas.transform, false);

        Image splashImage = splashObj.AddComponent<Image>();
        splashImage.sprite = splashSprite;
        splashImage.color = currentSplashColor;
        splashImage.raycastTarget = false;

        RectTransform rectTransform = splashObj.GetComponent<RectTransform>();
        rectTransform.sizeDelta = splashSize;
        rectTransform.anchoredPosition = GetRandomScreenPosition(rectTransform);
        rectTransform.localRotation = Quaternion.Euler(0, 0, Random.Range(-30f, 30f));

        splashObj.transform.localScale = Vector3.zero;

        StartCoroutine(AnimateSplash(splashObj));
    }

    private Vector2 GetRandomScreenPosition(RectTransform splashRect)
    {
        RectTransform canvasRect = hudCanvas.GetComponent<RectTransform>();
        
        float canvasWidth = canvasRect.rect.width;
        float canvasHeight = canvasRect.rect.height;
        
        float randomScale = Random.Range(minScale, maxScale);
        float splashWidth = splashRect.sizeDelta.x * randomScale;
        float splashHeight = splashRect.sizeDelta.y * randomScale;
        
        float maxX = (canvasWidth / 2f) - (splashWidth / 2f);
        float maxY = (canvasHeight / 2f) - (splashHeight / 2f);
        
        float randomX = Random.Range(-maxX, maxX);
        float randomY = Random.Range(-maxY, maxY);
        
        return new Vector2(randomX, randomY);
    }

    private IEnumerator AnimateSplash(GameObject splashObj)
    {
        Image splashImage = splashObj.GetComponent<Image>();
        float randomScale = Random.Range(minScale, maxScale);
        float elapsedTime = 0f;

        while (elapsedTime < growDuration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / growDuration;
            splashObj.transform.localScale = Vector3.one * Mathf.Lerp(0, randomScale, progress);
            yield return null;
        }
        splashObj.transform.localScale = Vector3.one * randomScale;

        elapsedTime = 0f;
        while (elapsedTime < fadeDuration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / fadeDuration;
            Color color = splashImage.color;
            color.a = Mathf.Lerp(1, 0, progress);
            splashImage.color = color;
            yield return null;
        }

        Destroy(splashObj);
    }
}
