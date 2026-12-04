using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum Mission6_Phase_Jizhijin { Planning, Exploring, Transition, Finished, Failed }
[DefaultExecutionOrder(200)]
public class Mission6_Campaign_Jizhijin : MonoBehaviour
{
    public Mission6_Grid_Level_Jizhijin[] levels;
    public Moving moving; public MouseLook mouseLook; public HeadBob headBob; public PocketWatch watch;
    public Mission6_Letters_GameManager_Jizhijin inventory;
    public Mission6_Photo_Player_Jizhijin photo;
    public Mission6_NightCycle_Jizhijin night;
    public GameObject enterSecondButton;
    public bool FirstSkipped { get; private set; }
    public Mission6_Spelling_ExitPanel_Jizhijin[] puzzles;
    public GameObject bagPanel, photoHint, deathPanel, finishPanel;
    public TMP_Text objective, timer, stageResult, deathReason, finishText;
    public Transform firstGate;
    public Collider gateCollider;
    public NavMeshData navigation;
    public Mission6_Enemy_Jizhijin[] enemies;
    public string nextSceneName;
    public Mission6_Phase_Jizhijin Phase { get; private set; }
    public Mission6_Grid_Level_Jizhijin CurrentLevel { get; private set; }
    public bool PuzzleOpen { get; private set; }
    public float Elapsed { get; private set; }
    public float PlanLeft { get; private set; }
    public bool GateOpen { get; private set; }
    public Mission6_Score_Jizhijin FirstScore { get; private set; }
    public Mission6_Score_Jizhijin SecondScore { get; private set; }
    public bool HazardsActive => CurrentLevel == levels[1] && Phase == Mission6_Phase_Jizhijin.Exploring && !PuzzleOpen && Time.timeScale > 0;
    NavMeshDataInstance navigationInstance;
    Vector3 gateClosed;
    bool watchVisible;
    bool entryCursor;
    GameObject hudBackground;
    static int restartAt;
    static Mission6_Score_Jizhijin checkpointScore;
    void Awake() { if (navigation != null) navigationInstance = NavMesh.AddNavMeshData(navigation); }
    void Start()
    {
        ConfigureHud();
        ConfigureFailurePanel();
        Time.timeScale = 1; RenderSettings.fog = false;
        watch.enabled = false; gateClosed = firstGate.localPosition;
        int initial = restartAt; restartAt = 0;
        GateOpen = true; gateCollider.enabled = false; firstGate.localPosition = gateClosed + Vector3.up * 4.5f;
        if (initial == 2) { FirstScore = checkpointScore; FirstSkipped = !FirstScore.passed; }
        StartLevel(initial == 2 ? 2 : 1, true);
    }
    public void StartLevel(int number, bool reposition)
    {
        CurrentLevel = levels[number - 1]; Phase = Mission6_Phase_Jizhijin.Planning;
        Elapsed = 0; PlanLeft = 30; PuzzleOpen = false;
        foreach (var p in puzzles) p.gameObject.SetActive(false);
        foreach (var l in levels) { l.planPanel.SetActive(l == CurrentLevel); l.photoPanel.SetActive(false); }
        inventory.Clear(); photo.SetLevel(CurrentLevel); night.ResetCycle();
        enterSecondButton.SetActive(number == 1);
        bagPanel.SetActive(false); photoHint.SetActive(false); deathPanel.SetActive(false); finishPanel.SetActive(false);
        stageResult.text = "";
        entryCursor = number == 1; SetPlayerControl(true);
        if (entryCursor) ApplyEntryCursor();
        if (reposition)
        {
            var rb = moving.GetComponent<Rigidbody>(); var start = CurrentLevel.Data.Start; rb.position = CurrentLevel.Data.Center(start.x, start.y, 1.4f); rb.rotation = Quaternion.identity; rb.linearVelocity = Vector3.zero;
            Camera.main.transform.localRotation = Quaternion.Euler(-8, 0, 0); Physics.SyncTransforms();
        }
        watchVisible = false; if (watch.watchVisuals != null) watch.watchVisuals.SetActive(false);
        RefreshHud();
    }
    public void EnterSecondLevel() { EnterSecond(false); }
    public void GoToSecondLevel() { EnterSecond(true); }
    bool EnterSecond(bool reposition)
    {
        if (CurrentLevel != levels[0] || Phase == Mission6_Phase_Jizhijin.Failed || Phase == Mission6_Phase_Jizhijin.Finished) return false;
        var p = puzzles[0];
        if (PuzzleOpen) p.CheckAnswer();
        FirstScore = Mission6_Score_Jizhijin.Calculate(1, p.CorrectWords, levels[0].Data.words.Length, levels[0].Data.minimumWords, Elapsed, levels[0].Data.timeLimit);
        FirstSkipped = !FirstScore.passed;
        if (FirstSkipped) { var score = FirstScore; score.points = 0; score.rank = "SKIPPED"; FirstScore = score; }
        checkpointScore = FirstScore; Time.timeScale = 1; StartLevel(2, reposition); return true;
    }
    public void BeginExploration()
    {
        if (Phase != Mission6_Phase_Jizhijin.Planning) return;
        entryCursor = false; SetPlayerControl(true);
        Phase = Mission6_Phase_Jizhijin.Exploring; CurrentLevel.planPanel.SetActive(false);
        bagPanel.SetActive(true); photoHint.SetActive(true); RefreshHud();
    }
    void Update()
    {
        if (GamePauseMenu.IsPaused) return;
        if (CurrentLevel == levels[0] && (Phase == Mission6_Phase_Jizhijin.Planning || Phase == Mission6_Phase_Jizhijin.Exploring) && !PuzzleOpen && Keyboard.current != null)
        {
            if (Keyboard.current.digit2Key.wasPressedThisFrame) { GoToSecondLevel(); return; }
            if (Keyboard.current.tabKey.wasPressedThisFrame) { entryCursor = !entryCursor; ApplyEntryCursor(); }
        }
        if (watch != null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) watchVisible = !watchVisible;
        if (watch != null)
        {
            bool visible = watchVisible && Phase != Mission6_Phase_Jizhijin.Failed && Phase != Mission6_Phase_Jizhijin.Finished;
            if (watch.watchVisuals != null) watch.watchVisuals.SetActive(visible);
            watch.transform.localPosition = visible ? watch.shownPosition : watch.hiddenPosition;
            watch.transform.localRotation = Quaternion.Euler(visible ? watch.shownRotation : watch.hiddenRotation);
        }
        if (GateOpen) firstGate.localPosition = Vector3.MoveTowards(firstGate.localPosition, gateClosed + Vector3.up * 4.5f, Time.unscaledDeltaTime * 4);
        if (Phase == Mission6_Phase_Jizhijin.Planning)
        {
            PlanLeft = Mathf.Max(0, PlanLeft - Time.deltaTime);
            if (PlanLeft <= 0) Fail("<b>PLANNING TIME RAN OUT</b>\n\nYou did not leave the start area within 30 seconds.\nLeave the starting room before PLAN ends.");
        }
        // Answer selection counts toward the clear time, even while hazards are paused.
        if (Phase == Mission6_Phase_Jizhijin.Exploring)
        {
            Elapsed += Time.unscaledDeltaTime;
            if (Elapsed >= CurrentLevel.Data.timeLimit)
            {
                var data = CurrentLevel.Data;
                Fail("<b>LEVEL TIME LIMIT REACHED</b>\n\nYou used all " + data.timeLimit.ToString("0") + " seconds in Level " + data.number + ".\nTake a shorter route and complete at least " + data.minimumWords + " / " + data.words.Length + " words.");
            }
        }
        RefreshHud();
    }
    void RefreshHud()
    {
        if (CurrentLevel == null) return;
        var d = CurrentLevel.Data;
        timer.gameObject.SetActive(false);
        foreach (var p in puzzles) if (p.gameObject.activeSelf && p.timeText != null) p.timeText.text = "TIME LEFT " + Mathf.Max(0, d.timeLimit - Elapsed).ToString("0") + "s   |   ELAPSED " + Elapsed.ToString("0.0") + "s   |   " + (d.number == 2 ? night.Status + " (PAUSED)" : "SCROLL LETTER LIST FOR MORE TILES");
        if (watch.timerText != null) watch.timerText.text = Mathf.FloorToInt(Mathf.Max(0, d.timeLimit - Elapsed) / 60).ToString("00") + ":" + Mathf.CeilToInt(Mathf.Max(0, d.timeLimit - Elapsed) % 60).ToString("00");
        bool planning = Phase == Mission6_Phase_Jizhijin.Planning;
        UpdatePlanningHud(planning, d.number);
        objective.gameObject.SetActive(planning || (d.number == 2 && Phase == Mission6_Phase_Jizhijin.Exploring && !PuzzleOpen));
        if (hudBackground != null) hudBackground.SetActive(planning || (Phase == Mission6_Phase_Jizhijin.Exploring && !PuzzleOpen));
    }
    public void ConfigureHud()
    {
        // Keep the maze view clear; the hidden stage clock still drives scoring.
        timer.text = "";
        timer.gameObject.SetActive(false);
        ConfigureHudLabel(night.countdown, 16, 30, 20);
        ConfigureHudLabel(photo.statusText, 50, 50, 18);
        ConfigureHudLabel(objective, 108, 26, 17);
        var parent = objective.transform.parent;
        var existing = parent.Find("CompactHudBackground_Jizhijin");
        hudBackground = existing != null ? existing.gameObject : new GameObject("CompactHudBackground_Jizhijin", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        var backgroundRect = hudBackground.GetComponent<RectTransform>();
        backgroundRect.SetParent(parent, false);
        backgroundRect.SetAsFirstSibling();
        backgroundRect.anchorMin = backgroundRect.anchorMax = backgroundRect.pivot = Vector2.one;
        backgroundRect.anchoredPosition = new Vector2(-10, -8);
        backgroundRect.sizeDelta = new Vector2(380, 132);
        var background = hudBackground.GetComponent<UnityEngine.UI.Image>();
        background.color = new Color(.015f, .035f, .045f, .55f);
        background.raycastTarget = false;
        hudBackground.SetActive(false);
        UpdatePlanningHud(true, 1);
        photo.Refresh();
    }
    public static string PlanningHint(int levelNumber)
    {
        const string basics = "COLLECT LETTERS\nCOMPLETE THE CROSSWORD\nZ: VIEW MAP DURING EXPLORATION";
        return levelNumber == 2 ? basics + "\nAVOID SENTINELS\nNIGHT AFTER 30s OF EXPLORING\nDARKNESS REDUCES VISIBILITY" : basics;
    }
    void UpdatePlanningHud(bool planning, int levelNumber)
    {
        float height = planning ? (levelNumber == 2 ? 144 : 84) : 26;
        if (objective.rectTransform.sizeDelta.y != height)
            ConfigureHudLabel(objective, planning ? 16 : 108, height, planning ? 18 : 17);
        if (planning && objective.rectTransform.sizeDelta.x != 390)
            objective.rectTransform.sizeDelta = new Vector2(390, height);
        objective.text = planning ? PlanningHint(levelNumber) : "AVOID SENTINELS / USE COVER";
        if (hudBackground != null)
        {
            var rect = hudBackground.GetComponent<RectTransform>();
            var size = planning ? new Vector2(420, levelNumber == 2 ? 168 : 108) : new Vector2(380, 132);
            if (rect.sizeDelta != size) rect.sizeDelta = size;
        }
    }
    static void ConfigureHudLabel(TMP_Text label, float top, float height, float fontSize)
    {
        var rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        rect.anchoredPosition = new Vector2(-20, -top);
        rect.sizeDelta = new Vector2(350, height);
        label.fontSize = fontSize;
        label.alignment = TextAlignmentOptions.TopRight;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.margin = Vector4.zero;
        label.raycastTarget = false;
    }
    public void ConfigureFailurePanel()
    {
        var title = deathPanel.transform.Find("Title").GetComponent<TMP_Text>();
        title.text = "LEVEL FAILED";
        title.fontSize = 38;
        title.rectTransform.anchoredPosition = new Vector2(0, 150);
        title.rectTransform.sizeDelta = new Vector2(1050, 60);
        deathReason.fontSize = 22;
        deathReason.richText = true;
        deathReason.alignment = TextAlignmentOptions.Center;
        deathReason.textWrappingMode = TextWrappingModes.Normal;
        deathReason.rectTransform.anchoredPosition = new Vector2(0, 20);
        deathReason.rectTransform.sizeDelta = new Vector2(1000, 170);
        var retry = deathPanel.transform.Find("Retry").GetComponent<RectTransform>();
        retry.anchoredPosition = new Vector2(0, -135);
    }
    public void OpenPuzzle(Mission6_Grid_Level_Jizhijin level)
    {
        if (CurrentLevel != level || Phase != Mission6_Phase_Jizhijin.Exploring || PuzzleOpen) return;
        PuzzleOpen = true; photo.Close(); bagPanel.SetActive(false); photoHint.SetActive(false);
        puzzles[level.stageNumber - 1].gameObject.SetActive(true); SetPlayerControl(false);
        Time.timeScale = 0;
    }
    public void ClosePuzzle()
    {
        if (Phase != Mission6_Phase_Jizhijin.Exploring) return;
        foreach (var p in puzzles) p.gameObject.SetActive(false);
        PuzzleOpen = false; entryCursor = false; Time.timeScale = 1; SetPlayerControl(true); bagPanel.SetActive(true); photoHint.SetActive(true);
    }
    public bool CompleteCurrentLevel()
    {
        if (Phase != Mission6_Phase_Jizhijin.Exploring || !PuzzleOpen) return false;
        var d = CurrentLevel.Data;
        if (d.number == 1) return EnterSecond(true);
        var p = puzzles[d.number - 1]; p.CheckAnswer();
        var score = Mission6_Score_Jizhijin.Calculate(d.number, p.CorrectWords, d.words.Length, d.minimumWords, Elapsed, d.timeLimit);
        if (!score.passed) { p.resultText.text = p.CorrectWords + " / " + d.words.Length + " correct. Need at least " + d.minimumWords + " to finish level 2."; return false; }
        p.gameObject.SetActive(false); PuzzleOpen = false; photo.Close(); Time.timeScale = 1;
        {
            SecondScore = score; Phase = Mission6_Phase_Jizhijin.Finished;
            SetPlayerControl(false); finishPanel.SetActive(true);
            float average = (FirstScore.points + SecondScore.points) / 2;
            string rank = average >= 90 ? "S" : average >= 80 ? "A" : average >= 70 ? "B" : "C";
            finishText.text = "MISSION COMPLETE   " + rank + "\n\n" + FirstScore.Summary + "\n\n" + SecondScore.Summary + "\n\nTOTAL  " + (FirstScore.seconds + SecondScore.seconds).ToString("0.0") + "s   |   " + average.ToString("0.0") + "/100";
            Time.timeScale = 0;
        }
        return true;
    }
    public void Fail(string reason)
    {
        if (Phase == Mission6_Phase_Jizhijin.Failed || Phase == Mission6_Phase_Jizhijin.Finished) return;
        Phase = Mission6_Phase_Jizhijin.Failed; PuzzleOpen = false; photo.Close(); enterSecondButton.SetActive(false);
        foreach (var p in puzzles) p.gameObject.SetActive(false);
        bagPanel.SetActive(false); photoHint.SetActive(false);
        if (hudBackground != null) hudBackground.SetActive(false);
        deathReason.text = reason;
        deathReason.gameObject.SetActive(true);
        deathPanel.transform.SetAsLastSibling();
        deathPanel.SetActive(true); SetPlayerControl(false); Time.timeScale = 0;
    }
    public void Replay()
    {
        restartAt = CurrentLevel != null && CurrentLevel.stageNumber == 2 && Phase != Mission6_Phase_Jizhijin.Finished ? 2 : 1;
        checkpointScore = FirstScore; night.RestoreDay(); Time.timeScale = 1; SceneManager.LoadScene(SceneManager.GetActiveScene().path);
    }
    public void NextMission()
    {
        int index = SceneManager.GetActiveScene().buildIndex + 1;
        string path = string.IsNullOrWhiteSpace(nextSceneName) ? (index < SceneManager.sceneCountInBuildSettings ? SceneUtility.GetScenePathByBuildIndex(index) : "") : nextSceneName.Trim();
        LeaveMission(path);
    }
    public void ReturnToMenu() => LeaveMission(SceneUtility.GetScenePathByBuildIndex(0));
    void LeaveMission(string path)
    {
        if (string.IsNullOrEmpty(path) || !Application.CanStreamedLevelBeLoaded(path)) return;
        restartAt = 0;
        photo.Close();
        night.RestoreDay();
        Time.timeScale = 1;
        SceneManager.LoadScene(path);
    }
    public void SetPlayerControl(bool enabled)
    {
        moving.enabled = mouseLook.enabled = headBob.enabled = enabled;
        if (!enabled) moving.GetComponent<Rigidbody>().linearVelocity = Vector3.zero;
        Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !enabled;
    }
    void ApplyEntryCursor()
    {
        SetPlayerControl(!entryCursor);
        if (entryCursor && Phase == Mission6_Phase_Jizhijin.Planning) moving.enabled = headBob.enabled = true;
    }
    void OnDestroy() { if (navigationInstance.valid) navigationInstance.Remove(); }
}
