using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Navigation, pause and retry belong only to Jizhi's mission (MISSION 5 in main's menu).
[DefaultExecutionOrder(-10000)]
public sealed class GamePauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }
    public GameObject Panel { get; private set; }
    public Button ReturnButton { get; private set; }
    static GamePauseMenu instance;
    readonly List<Behaviour> pausedControls = new List<Behaviour>();
    float previousTimeScale;
    bool previousAudioPause, previousCursorVisible;
    CursorLockMode previousCursorLock;
    GameObject previousSelection;
    Button resumeButton;
    Transform canvasRoot;
    bool OwnMission => SceneManager.GetActiveScene().name == "Mission6_Jizhijin";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState() { instance = null; IsPaused = false; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Install()
    {
        if (instance == null) new GameObject("MissionNavigation_Jizhijin").AddComponent<GamePauseMenu>();
    }

    void Awake()
    {
        instance = this;
        DontDestroyOnLoad(gameObject);
        CreateMenu();
        canvasRoot.gameObject.SetActive(OwnMission);
        SceneManager.sceneLoaded += SceneLoaded;
    }

    void Update()
    {
        if (!OwnMission) return;
        var keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.backspaceKey.wasPressedThisFrame && !EditingText())
        {
            ReturnToMenu();
            return;
        }
        if (!keyboard.escapeKey.wasPressedThisFrame) return;
        if (IsPaused) Resume(); else Pause();
    }

    void LateUpdate()
    {
        ReturnButton.gameObject.SetActive(OwnMission && !IsPaused);
    }

    static bool EditingText()
    {
        var selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        return selected != null && (selected.GetComponent<TMP_InputField>() != null || selected.GetComponent<InputField>() != null);
    }

    public void Pause()
    {
        if (IsPaused || !OwnMission) return;
        previousTimeScale = Time.timeScale;
        previousAudioPause = AudioListener.pause;
        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;
        previousSelection = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        pausedControls.Clear();
        var campaign = FindFirstObjectByType<Mission6_Campaign_Jizhijin>();
        if (campaign != null)
            foreach (Behaviour control in new Behaviour[] { campaign.moving, campaign.mouseLook, campaign.headBob })
                if (control != null && control.enabled) { pausedControls.Add(control); control.enabled = false; }
        IsPaused = true;
        Time.timeScale = 0;
        AudioListener.pause = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Panel.SetActive(true);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
    }

    public void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;
        if (Panel != null) Panel.SetActive(false);
        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPause;
        foreach (var control in pausedControls) if (control != null) control.enabled = true;
        pausedControls.Clear();
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(previousSelection != null && previousSelection.activeInHierarchy ? previousSelection : null);
    }

    public void RestartLevel()
    {
        if (!OwnMission) return;
        Resume();
        FindFirstObjectByType<Mission6_Campaign_Jizhijin>()?.Replay();
    }

    public void ReturnToMenu()
    {
        if (!OwnMission) return;
        Resume();
        AudioListener.pause = false;
        var campaign = FindFirstObjectByType<Mission6_Campaign_Jizhijin>();
        if (campaign != null) { campaign.ReturnToMenu(); return; }
        Time.timeScale = 1;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        // Main's first scene owns the existing mission-selection menu and order.
        SceneManager.LoadScene(0);
    }

    void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Resume();
        canvasRoot.gameObject.SetActive(OwnMission);
        if (OwnMission && FindFirstObjectByType<EventSystem>() == null)
            new GameObject("NavigationEventSystem_Jizhijin", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    void CreateMenu()
    {
        var canvasObject = new GameObject("NavigationCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasRoot = canvasObject.transform;
        canvasRoot.SetParent(transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32760;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        ReturnButton = CreateButton("ReturnToSelection", "MISSION SELECT [BACKSPACE]", canvasRoot, Vector2.zero, new Vector2(300, 40), 16, ReturnToMenu);
        var returnRect = ReturnButton.GetComponent<RectTransform>();
        returnRect.anchorMin = returnRect.anchorMax = returnRect.pivot = new Vector2(1, 0);
        returnRect.anchoredPosition = new Vector2(-18, 18);

        Panel = new GameObject("PausePanel", typeof(RectTransform), typeof(Image));
        var background = Panel.GetComponent<RectTransform>();
        background.SetParent(canvasRoot, false);
        background.anchorMin = Vector2.zero;
        background.anchorMax = Vector2.one;
        background.offsetMin = background.offsetMax = Vector2.zero;
        Panel.GetComponent<Image>().color = new Color(.015f, .035f, .045f, .92f);
        Label("PAUSED", Panel.transform, 48, new Vector2(0, 175), new Vector2(650, 70));
        resumeButton = CreateButton("Resume", "RESUME GAME", Panel.transform, new Vector2(0, 65), new Vector2(350, 62), 24, Resume);
        CreateButton("Restart", "RESTART LEVEL", Panel.transform, new Vector2(0, -17), new Vector2(350, 62), 24, RestartLevel);
        CreateButton("MainMenu", "MISSION SELECT", Panel.transform, new Vector2(0, -99), new Vector2(350, 62), 24, ReturnToMenu);
        Label("ESC TO RESUME", Panel.transform, 18, new Vector2(0, -183), new Vector2(650, 30));
        Panel.SetActive(false);
    }

    static Button CreateButton(string name, string text, Transform parent, Vector2 position, Vector2 size, float fontSize, UnityEngine.Events.UnityAction action)
    {
        var element = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        var rect = element.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var graphic = element.GetComponent<Image>();
        graphic.color = new Color(.1f, .37f, .43f);
        var button = element.GetComponent<Button>();
        button.targetGraphic = graphic;
        button.onClick.AddListener(action);
        Label(text, element.transform, fontSize, Vector2.zero, size);
        return button;
    }

    static void Label(string text, Transform parent, float size, Vector2 position, Vector2 dimensions)
    {
        var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
        label.transform.SetParent(parent, false);
        label.text = text;
        label.fontSize = size;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.rectTransform.anchoredPosition = position;
        label.rectTransform.sizeDelta = dimensions;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= SceneLoaded;
        if (instance != this) return;
        Resume();
        instance = null;
    }
}
