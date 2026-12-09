using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] RectTransform mainPanel;
    [SerializeField] RectTransform settingsPanel;
    [SerializeField] RectTransform creditsPanel;

    [Header("Main Menu Buttons")]
    [SerializeField] Button startButton;
    [SerializeField] Button settingsButton;
    [SerializeField] Button creditsButton;
    [SerializeField] Button quitButton;

    [Header("Zurück-Buttons")]
    [SerializeField] Button[] backButtons;

    [Header("Spiel")]
    [SerializeField] string gameSceneName = "GameScene";

    [Header("Audio")]
    [SerializeField] AudioSource audioSource;
    [SerializeField] AudioClip clickSound;
    [SerializeField] MenuMusic music;

    [Header("Animation")]
    [SerializeField] Canvas canvas;
    [SerializeField] float moveDuration = 0.45f;
    [SerializeField] float stagger = 0.07f;

    [Header("Phone Controller")]
    [SerializeField] PhoneControllerReceiver phoneController;
    [SerializeField] float xRotationThreshold = 2.5f;
    [SerializeField] float yRotationThreshold = 10f;
    [SerializeField] float inputCooldown = 0.3f;

    readonly Dictionary<RectTransform, Vector2> homePos = new();
    readonly List<RectTransform> allPanels = new();
    readonly List<Button> mainMenuButtons = new();
    CanvasGroup canvasGroup;
    RectTransform currentPanel;
    bool busy;
    int selectedButtonIndex = 0;
    float lastButtonChangeTime = -1f;
    float lastConfirmTime = -1f;
    float confirmHeldStartTime = -1f;
    Quaternion phoneCalibrationRef = Quaternion.identity;
    bool phoneCalibrated = false;

    const float CONFIRM_HOLD_DURATION = 1.3f;

    void Start()
    {
        // Auto-find PhoneControllerReceiver wenn nicht zugewiesen
        if (!phoneController)
        {
            phoneController = FindObjectOfType<PhoneControllerReceiver>();
            if (phoneController) Debug.Log("[Menu] PhoneControllerReceiver automatisch gefunden");
        }
        
        UpdateButtonSelection();
    }

    void Awake()
    {
        canvasGroup = canvas.GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = canvas.gameObject.AddComponent<CanvasGroup>();

        // Buttons zur Liste hinzufügen, wenn sie zugewiesen sind
        if (startButton) mainMenuButtons.Add(startButton);
        if (settingsButton) mainMenuButtons.Add(settingsButton);
        if (creditsButton) mainMenuButtons.Add(creditsButton);
        if (quitButton) mainMenuButtons.Add(quitButton);

        allPanels.AddRange(new[] { mainPanel, settingsPanel, creditsPanel });
        foreach (var p in allPanels)
        {
            if (p == null) continue;
            p.gameObject.SetActive(true);
            Canvas.ForceUpdateCanvases();

            foreach (var lg in p.GetComponentsInChildren<LayoutGroup>(true))
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(lg.GetComponent<RectTransform>());
                lg.enabled = false;
            }
            foreach (var csf in p.GetComponentsInChildren<ContentSizeFitter>(true)) csf.enabled = false;
            foreach (RectTransform child in p) homePos[child] = child.anchoredPosition;
            p.gameObject.SetActive(p == mainPanel);
        }
        currentPanel = mainPanel;
    }

    void OnEnable()
    {
        startButton.onClick.AddListener(OnStart);
        quitButton.onClick.AddListener(OnQuit);
        settingsButton.onClick.AddListener(() => SwitchTo(settingsPanel));
        creditsButton.onClick.AddListener(() => SwitchTo(creditsPanel));
        foreach (var b in backButtons) if (b) b.onClick.AddListener(() => SwitchTo(mainPanel));
    }

    void OnDisable()
    {
        startButton.onClick.RemoveAllListeners();
        quitButton.onClick.RemoveAllListeners();
        settingsButton.onClick.RemoveAllListeners();
        creditsButton.onClick.RemoveAllListeners();
        foreach (var b in backButtons) if (b) b.onClick.RemoveAllListeners();
    }

    void PlayClick()
    {
        if (audioSource && clickSound) audioSource.PlayOneShot(clickSound);
    }

    void UpdateButtonSelection()
    {
        if (mainMenuButtons.Count == 0) return;

        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es == null)
        {
            Debug.LogWarning("[Menu] Kein EventSystem in der Szene - Button-Auswahl nicht möglich");
            return;
        }

        // Einziger Weg der Auswahl: EventSystem schickt OnDeselect an den alten
        // und OnSelect an den neuen Button (Selectable-Farbe + MenuButtonHover-Rand).
        es.SetSelectedGameObject(mainMenuButtons[selectedButtonIndex].gameObject);
    }

    void HandlePhoneInput()
    {
        if (!phoneController || !phoneController.Connected || mainMenuButtons.Count == 0)
        {
            if (!phoneController) Debug.Log("[Menu] PhoneController nicht zugewiesen oder nicht verbunden");
            return;
        }

        if (!phoneCalibrated)
        {
            phoneCalibrationRef = phoneController.Attitude;
            phoneCalibrated = true;
            Debug.Log("[Menu] Phone kalibriert");
            return;
        }

        Quaternion phoneDelta = Quaternion.Inverse(phoneCalibrationRef) * phoneController.Attitude;
        Vector3 euler = phoneDelta.eulerAngles;

        float pitchX = Mathf.DeltaAngle(0f, euler.x);  // Seitliche Neigung = Button-Wechsel
        float yawY = Mathf.DeltaAngle(0f, euler.y);    // Neigung vorne/hinten = Bestätigen

        Debug.Log($"[Menu] X (Seite): {pitchX:F2}°, Y (vorne/hinten): {yawY:F2}°");

        // Bestätigungs-Neigung aktiv? Dann ist der Button-Wechsel gesperrt,
        // damit die Auswahl beim Halten nicht verrutscht.
        bool confirmTiltActive = Mathf.Abs(yawY) > yRotationThreshold;

        // X-Achse für Button-Wechsel (seitliche Neigung)
        if (!confirmTiltActive && Mathf.Abs(pitchX) > xRotationThreshold && Time.time - lastButtonChangeTime > inputCooldown)
        {
            int oldIndex = selectedButtonIndex;
            selectedButtonIndex += pitchX > 0f ? 1 : -1;
            selectedButtonIndex = Mathf.Clamp(selectedButtonIndex, 0, mainMenuButtons.Count - 1);
            Debug.Log($"[Menu] Button-Wechsel: {oldIndex} -> {selectedButtonIndex}");
            UpdateButtonSelection();
            lastButtonChangeTime = Time.time;
        }

        // Y-Achse für Bestätigen (Neigung vorne/hinten) - 2 Sekunden halten
        if (confirmTiltActive)
        {
            if (confirmHeldStartTime < 0f)
            {
                confirmHeldStartTime = Time.time;
                Debug.Log($"[Menu] Bestätigung erkannt ({yawY:F2}°) - halte 2 Sekunden...");
            }
            else
            {
                float heldTime = Time.time - confirmHeldStartTime;
                Debug.Log($"[Menu] Bestätigung gehalten: {heldTime:F2}s / {CONFIRM_HOLD_DURATION}s");
                
                if (heldTime >= CONFIRM_HOLD_DURATION && Time.time - lastConfirmTime > inputCooldown)
                {
                    Debug.Log("[Menu] 2 Sekunden gehalten - Button aktiviert!");
                    mainMenuButtons[selectedButtonIndex].onClick.Invoke();
                    lastConfirmTime = Time.time;
                    confirmHeldStartTime = -1f;
                }
            }
        }
        else
        {
            if (confirmHeldStartTime >= 0f)
            {
                Debug.Log("[Menu] Position gelöst - Hold abgebrochen");
            }
            confirmHeldStartTime = -1f;
        }
    }

    void OnStart()
    {
        if (busy) return;
        PlayClick();
        StartCoroutine(StartRoutine());
    }

    IEnumerator StartRoutine()
    {
        busy = true;
        canvasGroup.interactable = false;
        if (music) StartCoroutine(music.Fade(0f, moveDuration));
        yield return Animate(currentPanel, false);
        SceneManager.LoadScene("Supermarkt_Staffiert");
    }

    void Update()
    {
        HandlePhoneInput();
    }

    void OnQuit()
    {
        if (busy) return;
        PlayClick();
        StartCoroutine(QuitRoutine());
    }

    IEnumerator QuitRoutine()
    {
        busy = true;
        yield return new WaitForSecondsRealtime(clickSound ? Mathf.Min(clickSound.length, 0.4f) : 0f);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void SwitchTo(RectTransform target)
    {
        if (busy || target == currentPanel) return;
        PlayClick();
        StartCoroutine(SwitchRoutine(target));
    }

    IEnumerator SwitchRoutine(RectTransform target)
    {
        busy = true;
        canvasGroup.interactable = false;

        yield return Animate(currentPanel, false);
        currentPanel.gameObject.SetActive(false);

        target.gameObject.SetActive(true);
        PlaceOffscreen(target);
        yield return Animate(target, true);

        currentPanel = target;
        canvasGroup.interactable = true;
        busy = false;
    }

    Vector2 OffscreenPos(RectTransform el, int index)
    {
        float canvasW = ((RectTransform)canvas.transform).rect.width;
        float side = index % 2 == 0 ? -1f : 1f;
        Vector2 home = homePos[el];
        return new Vector2(side * (canvasW * 0.5f + el.rect.width), home.y);
    }

    void PlaceOffscreen(RectTransform panel)
    {
        int i = 0;
        foreach (RectTransform el in panel) el.anchoredPosition = OffscreenPos(el, i++);
    }

    IEnumerator Animate(RectTransform panel, bool entering)
    {
        var els = new List<RectTransform>();
        foreach (RectTransform el in panel) els.Add(el);

        float total = moveDuration + stagger * (els.Count - 1);
        float t = 0f;
        while (t < total)
        {
            t += Time.unscaledDeltaTime;
            for (int i = 0; i < els.Count; i++)
            {
                float p = Mathf.Clamp01((t - i * stagger) / moveDuration);
                Vector2 home = homePos[els[i]];
                Vector2 off = OffscreenPos(els[i], i);
                els[i].anchoredPosition = entering
                    ? Vector2.LerpUnclamped(off, home, EaseOutCubic(p))
                    : Vector2.LerpUnclamped(home, off, EaseInBack(p));
            }
            yield return null;
        }
        for (int i = 0; i < els.Count; i++)
            els[i].anchoredPosition = entering ? homePos[els[i]] : OffscreenPos(els[i], i);
    }

    static float EaseOutCubic(float x) => 1f - Mathf.Pow(1f - x, 3f);
    static float EaseInBack(float x) { const float c = 1.2f; return (c + 1f) * x * x * x - c * x * x; }
}