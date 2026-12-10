using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
public class UIManager : MonoBehaviour
{
    [Header("IntroSequence")]
    [SerializeField] private Image introImage;
    [SerializeField] private Sprite[] introSprites;
    private AudioSource audioSource;


    [Header("Gameplay UI")]
    [SerializeField] private TMP_Text timerTXT;
    [SerializeField] private TMP_Text collectiblesTXT;
    [SerializeField] private TMP_Text mayhemScoreTXT;

    [SerializeField] private Button restartButton;
    [SerializeField] private Button mainMenuButton;
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    private bool sceneLoading = false;

    [Header("Gameplay Stickers")]
    [SerializeField] private Image stickerImage;
    [SerializeField] private Sprite[] stickerSprites;
    [SerializeField] private float stickerSizeMultiplier = 1.5f;
    [SerializeField, Range(0f, 1f)] private float stickerMirrorChance = 0.5f;

    [Header("Screens")]
    [SerializeField] private GameObject gameEndScreen;
    [SerializeField] private TMP_Text resultTXT;
    [SerializeField] private TMP_Text mayhemScoreEndTXT;
    [SerializeField] private Image[] endStickerImages;
    [SerializeField] private Sprite[] endStickerSprites;
    [SerializeField] private float endStickerSizeMultiplier = 1f;
    [SerializeField] private float endStickerStartDelay = 2f;
    [SerializeField] private float endStickerInterval = 0.3f;

    [Header("Phone Controller")]
    [SerializeField] private PhoneControllerReceiver phoneController;
    [SerializeField] private float xRotationThreshold = 2.5f;
    [SerializeField] private float yRotationThreshold = 10f;
    [SerializeField] private float inputCooldown = 0.3f;
    [Tooltip("Wartezeit nach Anzeige des End-Screens, bevor kalibriert wird und die Buttons auf das Handy reagieren")]
    [SerializeField] private float endScreenInputDelay = 2f;

    private const float CONFIRM_HOLD_DURATION = 1.3f;

    private float endScreenShownTime = -1f;

    private Button[] endScreenButtons;
    private int selectedButtonIndex = 0;
    private float lastButtonChangeTime = -1f;
    private float lastConfirmTime = -1f;
    private float confirmHeldStartTime = -1f;
    private Quaternion phoneCalibrationRef = Quaternion.identity;
    private bool phoneCalibrated = false;

    private Vector3 originalScale;
    private Coroutine introCoroutine;
    private Coroutine stickerCoroutine;
    private Vector3 stickerOriginalCanvasPos;

    void Awake()
    {
        originalScale = introImage.transform.localScale;
        RectTransform canvasRect = (RectTransform)stickerImage.canvas.rootCanvas.transform;
        stickerOriginalCanvasPos = canvasRect.InverseTransformPoint(stickerImage.transform.position);
        audioSource = GetComponent<AudioSource>();
        gameEndScreen.SetActive(false);

        var buttons = new System.Collections.Generic.List<Button>();
        if (restartButton) buttons.Add(restartButton);
        if (mainMenuButton) buttons.Add(mainMenuButton);
        endScreenButtons = buttons.ToArray();
    }

    void Start()
    {
        // Auto-find PhoneControllerReceiver wenn nicht zugewiesen
        if (!phoneController)
        {
            phoneController = FindAnyObjectByType<PhoneControllerReceiver>();
            if (phoneController) Debug.Log("[UI] PhoneControllerReceiver automatisch gefunden");
        }
    }

    void OnEnable()
    {
        EventManager.OnCollectibleCollected += UpdateUI;
        EventManager.OnCollectibleCollected += StickerPopUp;
        EventManager.OnRoundStarted += StartIntro;
        EventManager.OnGameEnd += HandleGameEnd;
        EventManager.OnMayhemScoreChanged += HandleMayhemScoreChanged;

        if (restartButton) restartButton.onClick.AddListener(RestartGame);
        if (mainMenuButton) mainMenuButton.onClick.AddListener(BackToMainMenu);
    }

    void OnDisable()
    {
        EventManager.OnCollectibleCollected -= UpdateUI;
        EventManager.OnCollectibleCollected -= StickerPopUp;
        EventManager.OnRoundStarted -= StartIntro;
        EventManager.OnGameEnd -= HandleGameEnd;
        EventManager.OnMayhemScoreChanged -= HandleMayhemScoreChanged;

        if (restartButton) restartButton.onClick.RemoveListener(RestartGame);
        if (mainMenuButton) mainMenuButton.onClick.RemoveListener(BackToMainMenu);
    }

    // Lädt die aktuelle Spielszene komplett neu. Dadurch werden GameManager (Timer,
    // Collectibles, Mayhem Score), Spieler, Physik, Audio und UI auf den Startzustand gesetzt.
    public void RestartGame()
    {
        if (sceneLoading) return;
        sceneLoading = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void BackToMainMenu()
    {
        if (sceneLoading) return;
        sceneLoading = true;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    void Update()
    {
        UpdateUI();

        if (gameEndScreen.activeInHierarchy)
        {
            HandlePhoneInput();
        }
    }

    private void UpdateButtonSelection()
    {
        if (endScreenButtons.Length == 0) return;

        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es == null)
        {
            Debug.LogWarning("[UI] Kein EventSystem in der Szene - Button-Auswahl nicht möglich");
            return;
        }

        es.SetSelectedGameObject(endScreenButtons[selectedButtonIndex].gameObject);
    }

    private void HandlePhoneInput()
    {
        if (!phoneController || !phoneController.Connected || endScreenButtons.Length == 0) return;

        // Dem Spieler Zeit geben, das Handy aus der Fahrhaltung in die Ruhelage zu bringen
        if (Time.time - endScreenShownTime < endScreenInputDelay) return;

        // Erst nach der Wartezeit die aktuelle Handyhaltung als Nullpunkt nehmen
        if (!phoneCalibrated)
        {
            phoneCalibrationRef = phoneController.Attitude;
            phoneCalibrated = true;
            Debug.Log("[UI] Phone kalibriert");
            return;
        }

        Quaternion phoneDelta = Quaternion.Inverse(phoneCalibrationRef) * phoneController.Attitude;
        Vector3 euler = phoneDelta.eulerAngles;

        float pitchX = Mathf.DeltaAngle(0f, euler.x);  // Seitliche Neigung = Button-Wechsel
        float yawY = Mathf.DeltaAngle(0f, euler.y);    // Neigung vorne/hinten = Bestätigen

        // Bestätigungs-Neigung aktiv? Dann ist der Button-Wechsel gesperrt,
        // damit die Auswahl beim Halten nicht verrutscht.
        bool confirmTiltActive = Mathf.Abs(yawY) > yRotationThreshold;

        // X-Achse für Button-Wechsel (seitliche Neigung)
        if (!confirmTiltActive && Mathf.Abs(pitchX) > xRotationThreshold && Time.time - lastButtonChangeTime > inputCooldown)
        {
            selectedButtonIndex += pitchX > 0f ? 1 : -1;
            selectedButtonIndex = Mathf.Clamp(selectedButtonIndex, 0, endScreenButtons.Length - 1);
            UpdateButtonSelection();
            lastButtonChangeTime = Time.time;
        }

        // Y-Achse für Bestätigen (Neigung vorne/hinten) - gedrückt halten
        if (confirmTiltActive)
        {
            if (confirmHeldStartTime < 0f)
            {
                confirmHeldStartTime = Time.time;
            }
            else if (Time.time - confirmHeldStartTime >= CONFIRM_HOLD_DURATION && Time.time - lastConfirmTime > inputCooldown)
            {
                Debug.Log($"[UI] Button aktiviert: {endScreenButtons[selectedButtonIndex].name}");
                endScreenButtons[selectedButtonIndex].onClick.Invoke();
                lastConfirmTime = Time.time;
                confirmHeldStartTime = -1f;
            }
        }
        else
        {
            confirmHeldStartTime = -1f;
        }
    }

    private void HandleGameEnd()
    {
        gameEndScreen.SetActive(true);

        // Phone-Steuerung für den End-Screen zurücksetzen
        phoneCalibrated = false;
        endScreenShownTime = Time.time;
        selectedButtonIndex = 0;
        confirmHeldStartTime = -1f;
        UpdateButtonSelection();
        resultTXT.text = $"You saved {GameManager.Instance.CurrentCollectibles} homies!";
        mayhemScoreEndTXT.text = $"Mayhem Score: {GameManager.Instance.GetMayhemScore()}";

        if (stickerCoroutine != null)
        {
            StopCoroutine(stickerCoroutine);
            stickerCoroutine = null;
        }
        stickerImage.gameObject.SetActive(false);

        StartCoroutine(AnimateEndStickers());
    }

    private void UpdateUI()
    {
        int remainingSeconds = Mathf.CeilToInt(GameManager.Instance.GetRemainingTime());
        timerTXT.text = $"{remainingSeconds / 60:00}:{remainingSeconds % 60:00}";
        collectiblesTXT.text = GameManager.Instance.CurrentCollectibles.ToString("D3");
    }
    private void HandleMayhemScoreChanged()
    {
        mayhemScoreTXT.text = GameManager.Instance.GetMayhemScore();
        UpdateUI();
    }
    private void StickerPopUp()
    {
        if (stickerSprites == null || stickerSprites.Length == 0) return;

        if (stickerCoroutine != null)
        {
            StopCoroutine(stickerCoroutine);
        }
        stickerCoroutine = StartCoroutine(AnimateSticker(stickerSprites[Random.Range(0, stickerSprites.Length)]));
    }

    private IEnumerator AnimateSticker(Sprite sprite)
    {
        const float holdDuration = 0.6f;
        const float fadeDuration = 1.2f;

        // Zufällig an der Canvas-Mitte horizontal spiegeln (nur X ändert sich)
        RectTransform canvasRect = (RectTransform)stickerImage.canvas.rootCanvas.transform;
        Vector3 canvasPos = stickerOriginalCanvasPos;
        if (Random.value < stickerMirrorChance)
        {
            canvasPos.x = 2f * canvasRect.rect.center.x - canvasPos.x;
        }
        stickerImage.transform.position = canvasRect.TransformPoint(canvasPos);

        yield return SlapSticker(stickerImage, sprite, stickerSizeMultiplier);

        yield return new WaitForSeconds(holdDuration);

        for (float e = 0f; e < fadeDuration; e += Time.deltaTime)
        {
            SetStickerAlpha(stickerImage, 1f - e / fadeDuration);
            yield return null;
        }

        stickerImage.gameObject.SetActive(false);
        stickerCoroutine = null;
    }

    private IEnumerator AnimateEndStickers()
    {
        foreach (Image image in endStickerImages)
        {
            image.gameObject.SetActive(false);
        }

        // Sprites mischen, damit jedes nur einmal vorkommt
        Sprite[] shuffled = endStickerSprites != null ? (Sprite[])endStickerSprites.Clone() : new Sprite[0];
        for (int i = shuffled.Length - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
        }

        yield return new WaitForSeconds(endStickerStartDelay);

        int count = Mathf.Min(endStickerImages.Length, shuffled.Length);
        for (int i = 0; i < count; i++)
        {
            yield return SlapSticker(endStickerImages[i], shuffled[i], endStickerSizeMultiplier);
            yield return new WaitForSeconds(endStickerInterval);
        }

        // Alle Sticker sind aufgeklebt -> Splashes auf dem End-Screen auslösen
        EventManager.EndStickersFinished();
    }

    private IEnumerator SlapSticker(Image image, Sprite sprite, float sizeMultiplier)
    {
        const float slapDuration = 0.12f;
        const float settleDuration = 0.08f;
        float startScale = 0.3f * sizeMultiplier;
        float peakScale = 1.15f * sizeMultiplier;
        float endScale = 1f * sizeMultiplier;

        image.sprite = sprite;
        image.SetNativeSize();
        image.gameObject.SetActive(true);

        Transform t = image.transform;
        t.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-15f, 15f));
        SetStickerAlpha(image, 1f);

        // Schneller Aufschlag: klein -> leicht übergroß
        for (float e = 0f; e < slapDuration; e += Time.deltaTime)
        {
            float k = e / slapDuration;
            t.localScale = Vector3.one * Mathf.Lerp(startScale, peakScale, k * k);
            yield return null;
        }

        // Kurzes Zurückfedern auf Endgröße (Aufkleben)
        for (float e = 0f; e < settleDuration; e += Time.deltaTime)
        {
            t.localScale = Vector3.one * Mathf.Lerp(peakScale, endScale, e / settleDuration);
            yield return null;
        }
        t.localScale = Vector3.one * endScale;
    }

    private void SetStickerAlpha(Image image, float alpha)
    {
        Color c = image.color;
        c.a = alpha;
        image.color = c;
    }

    private void StartIntro()
    {
        if (introCoroutine != null)
        {
            StopCoroutine(introCoroutine);
        }
        introCoroutine = StartCoroutine(AnimateIntroImages());
    }

    private IEnumerator AnimateIntroImages()
    {
        audioSource.Play();

        foreach (Sprite sprite in introSprites)
        {
            introImage.gameObject.SetActive(true);
            introImage.sprite = sprite;
            introImage.SetNativeSize();
            yield return AnimateIntroImage();
        }

        introImage.gameObject.SetActive(false);
        introImage.transform.localScale = originalScale;
        introCoroutine = null;

        EventManager.IntroEnded();
    }

    private IEnumerator AnimateIntroImage()
    {
        float duration = 0.7f;
        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            introImage.transform.localScale = Vector3.Lerp(originalScale, originalScale * 1.2f, elapsedTime / duration);
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        introImage.transform.localScale = originalScale * 1.2f;
    }
}
