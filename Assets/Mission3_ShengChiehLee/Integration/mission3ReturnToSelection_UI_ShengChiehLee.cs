using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Adds Mission3-only controls at runtime; shared scenes and prefabs stay untouched.
[DefaultExecutionOrder(600)]
public class mission3ReturnToSelection_UI_ShengChiehLee : MonoBehaviour
{
    public const string MenuScenePath = "Assets/Scenes/Mission2_TianyuTang.unity";
    const string ButtonName = "Mission3_ReturnToSelection_ShengChiehLee";
    readonly List<Button> buttons = new List<Button>();
    mission3Hotel_Manager_ShengChiehLee manager;
    bool loading;
    public bool MenuAvailable { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession() { SceneManager.sceneLoaded -= Install; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register() { SceneManager.sceneLoaded -= Install; SceneManager.sceneLoaded += Install; }

    static void Install(Scene scene, LoadSceneMode mode)
    {
        foreach (var hotel in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<mission3Hotel_Manager_ShengChiehLee>(true)))
            if (hotel.GetComponent<mission3ReturnToSelection_UI_ShengChiehLee>() == null)
                hotel.gameObject.AddComponent<mission3ReturnToSelection_UI_ShengChiehLee>();
    }

    void Start()
    {
        manager = GetComponent<mission3Hotel_Manager_ShengChiehLee>();
        MenuAvailable = Enumerable.Range(0, SceneManager.sceneCountInBuildSettings)
            .Any(index => SceneUtility.GetScenePathByBuildIndex(index) == MenuScenePath);
        var ui = manager.canvasUI;
        if (ui != null)
        {
            var pause = ui.pages[(int)mission3Hotel_Manager_ShengChiehLee.Page.Pause];
            var template = pause.GetComponentsInChildren<Button>(true).FirstOrDefault(button => button.name == "MapButton");
            if (template == null) template = pause.GetComponentInChildren<Button>(true);
            var back = AddButton(template, pause.transform, new Vector2(0, -250), new Vector2(600, 64));
            AddCaption(back, new Vector2(0, -310), new Vector2(1100, 40),
                MenuAvailable ? "Returning to level select ends this run. Current progress is not saved." : "Level selection is unavailable in this version.");

            var results = ui.resultsCanvas;
            if (results != null && results.replayButton != null && results.continueButton != null)
            {
                var parent = results.replayButton.transform.parent;
                Place(results.replayButton, new Vector2(-520, -388), new Vector2(460, 64));
                Place(results.continueButton, new Vector2(520, -388), new Vector2(460, 64));
                var resultBack = AddButton(results.replayButton, parent, new Vector2(0, -388), new Vector2(460, 64));
                if (!MenuAvailable) AddCaption(resultBack, new Vector2(0, -342), new Vector2(1100, 22), "Level selection is unavailable in this version.");
            }
        }

        var tutorial = gameObject.scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<mission3Tutorial_Manager_ShengChiehLee>(true)).FirstOrDefault();
        if (tutorial != null)
        {
            AddTutorialButton(tutorial.beginButton, tutorial.welcomePanel.transform);
            AddTutorialButton(tutorial.resumeButton, tutorial.pausePanel.transform);
        }
    }

    void AddTutorialButton(Button template, Transform parent)
    {
        var back = AddButton(template, parent, new Vector2(0, -320), new Vector2(520, 75));
        AddCaption(back, new Vector2(0, -390), new Vector2(1100, 40),
            MenuAvailable ? "Leave training and return to level select." : "Level selection is unavailable in this version.");
    }

    Button AddButton(Button template, Transform parent, Vector2 position, Vector2 size)
    {
        if (template == null || parent == null) return null;
        var existing = parent.Find(ButtonName);
        var button = existing != null ? existing.GetComponent<Button>() : Instantiate(template, parent, false);
        button.name = ButtonName;
        // Cloning must not retain Replay, Resume or any other persistent callback.
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(ReturnToSelection);
        button.interactable = MenuAvailable;
        Place(button, position, size);
        var label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.text = "RETURN TO LEVEL SELECT";
            label.enableAutoSizing = true;
            label.fontSizeMin = 18;
            label.fontSizeMax = 26;
        }
        button.gameObject.SetActive(true);
        buttons.Add(button);
        return button;
    }

    static void Place(Button button, Vector2 position, Vector2 size)
    {
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var label = button.GetComponentInChildren<TMP_Text>(true);
        if (label == null) return;
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(12, 4);
        label.rectTransform.offsetMax = new Vector2(-12, -4);
    }

    static void AddCaption(Button button, Vector2 position, Vector2 size, string text)
    {
        if (button == null) return;
        var source = button.GetComponentInChildren<TMP_Text>(true);
        if (source == null) return;
        var go = new GameObject("Mission3_LevelSelectHint", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(button.transform.parent, false);
        var caption = go.GetComponent<TextMeshProUGUI>();
        caption.font = source.font;
        caption.text = text;
        caption.fontSize = 18;
        caption.alignment = TextAlignmentOptions.Center;
        caption.color = new Color(.70f, .75f, .75f);
        caption.raycastTarget = false;
        caption.rectTransform.anchoredPosition = position;
        caption.rectTransform.sizeDelta = size;
    }

    public void ReturnToSelection()
    {
        if (loading || !MenuAvailable) return;
        loading = true;
        foreach (var button in buttons) if (button != null) button.interactable = false;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        try { SceneManager.LoadScene(MenuScenePath, LoadSceneMode.Single); }
        catch (Exception error)
        {
            loading = false;
            foreach (var button in buttons) if (button != null) button.interactable = true;
            manager.ShowHint("Level selection could not be opened. Please try again.");
            Debug.LogException(error);
        }
    }
}
