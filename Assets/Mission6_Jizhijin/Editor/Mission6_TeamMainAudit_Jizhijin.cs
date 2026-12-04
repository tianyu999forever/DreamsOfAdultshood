using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Integration checks specifically against the team's main scene order.
[InitializeOnLoad]
public static class Mission6_TeamMainAudit_Jizhijin
{
    const string Flag = "Mission6.TeamMainAudit";
    const string Report = "docs/Mission6_Jizhijin/team-main-sync-verification.txt";
    static readonly string[] Scenes = {
        "Assets/Scenes/Mission2_TianyuTang.unity", "Assets/Scenes/Mission3.unity",
        "Assets/Scenes/ZhuohengWu Mission5.unity", "Assets/Scenes/Mission4.unity",
        "Assets/Mission6_Jizhijin/Scenes/Mission6_Jizhijin.unity", "Assets/Scenes/Mission1.unity",
        "Assets/Scenes/Tutorial.unity"
    };
    static readonly List<string> results = new List<string>(), errors = new List<string>();
    static Keyboard keyboard;
    static int step, sceneIndex;
    static double next, deadline;
    static float elapsed, cycle;
    static bool background;
    static Vector3 playerPosition;
    static GamePauseMenu Menu => UnityEngine.Object.FindFirstObjectByType<GamePauseMenu>();
    static Mission6_Campaign_Jizhijin Campaign => UnityEngine.Object.FindFirstObjectByType<Mission6_Campaign_Jizhijin>();

    static Mission6_TeamMainAudit_Jizhijin()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += Changed;
        InputSystem.onBeforeUpdate += EnsureKeyboard;
        Application.logMessageReceived += (message, trace, type) =>
        {
            if (SessionState.GetBool(Flag, false) && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert))
                errors.Add(message + "\n" + trace);
        };
    }

    public static void PrepareScene()
    {
        EditorSceneManager.OpenScene(Scenes[4], OpenSceneMode.Single);
        var campaign = Campaign;
        campaign.nextSceneName = "";
        foreach (var puzzle in campaign.puzzles) puzzle.nextSceneName = "";
        campaign.ConfigureHud();
        campaign.ConfigureFailurePanel();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
    }

    public static void Run()
    {
        if (!EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).SequenceEqual(Scenes))
            throw new Exception("Main's scene order has changed");
        PrepareScene();
        foreach (string path in Scenes)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int missing = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            if (missing != 0) throw new Exception(path + " has missing scripts: " + missing);
        }
        SessionState.SetBool(Flag + ".launch", true);
        next = EditorApplication.timeSinceStartup + 3;
    }

    static void EnsureKeyboard()
    {
        if (!Application.isPlaying || !SessionState.GetBool(Flag, false) || Keyboard.current != null) return;
        keyboard = InputSystem.AddDevice<Keyboard>();
        keyboard.MakeCurrent();
        SessionState.SetInt(Flag + ".keyboard", keyboard.deviceId);
    }

    static void Changed(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(Flag, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            step = 0; sceneIndex = 0;
            next = EditorApplication.timeSinceStartup + 1.5;
            deadline = next + 150;
            background = Application.runInBackground; Application.runInBackground = true;
            SessionState.SetInt(Flag + ".inputBackground", (int)InputSystem.settings.backgroundBehavior);
            SessionState.SetInt(Flag + ".editorInput", (int)InputSystem.settings.editorInputBehaviorInPlayMode);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            EnsureKeyboard(); keyboard = Keyboard.current;
        }
        if (state == PlayModeStateChange.EnteredEditMode)
        {
            SessionState.SetBool(Flag, false);
            var device = InputSystem.GetDeviceById(SessionState.GetInt(Flag + ".keyboard", -1));
            if (device != null) InputSystem.RemoveDevice(device);
            InputSystem.settings.backgroundBehavior = (InputSettings.BackgroundBehavior)SessionState.GetInt(Flag + ".inputBackground", 0);
            InputSystem.settings.editorInputBehaviorInPlayMode = (InputSettings.EditorInputBehaviorInPlayMode)SessionState.GetInt(Flag + ".editorInput", 0);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString(Flag + ".previous", ""));
            EditorApplication.delayCall += () => EditorApplication.Exit(File.ReadAllText(Report).Contains("FAIL:") ? 1 : 0);
        }
    }

    static void SendKeys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
    static void Advance(int value, double delay = .25) { step = value; next = EditorApplication.timeSinceStartup + delay; }
    static void Save() { Directory.CreateDirectory(Path.GetDirectoryName(Report)); File.WriteAllLines(Report, results.Concat(errors.Select(e => "RUNTIME ERROR: " + e))); }
    static void Check(bool ok, string message)
    {
        results.Add((ok ? "PASS: " : "FAIL: ") + message); Save();
        if (!ok) throw new Exception(message);
    }
    static bool SelectionVisible()
    {
        var menu = UnityEngine.Object.FindFirstObjectByType<LevelSelectMenu>();
        if (menu == null) return false;
        var serialized = new SerializedObject(menu);
        var panel = (GameObject)serialized.FindProperty("levelSelectPanel").objectReferenceValue;
        return panel != null && panel.activeInHierarchy;
    }
    static void Finish()
    {
        results.Add(errors.Count == 0 ? "PASS: no runtime errors across main integration checks" : "FAIL: runtime errors captured");
        Save(); step = 100;
        Menu?.Resume(); Time.timeScale = 1; Application.runInBackground = background;
        EditorApplication.ExitPlaymode();
    }

    static void Tick()
    {
        if (SessionState.GetBool(Flag + ".launch", false) && EditorApplication.timeSinceStartup >= next && !EditorApplication.isCompiling && !EditorApplication.isUpdating)
        {
            SessionState.SetBool(Flag + ".launch", false); SessionState.SetBool(Flag, true);
            SessionState.SetString(Flag + ".previous", AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(Scenes[0]);
            EditorApplication.EnterPlaymode(); return;
        }
        if (!SessionState.GetBool(Flag, false) || !EditorApplication.isPlaying || step == 100 || EditorApplication.timeSinceStartup < next) return;
        try
        {
            if (EditorApplication.timeSinceStartup > deadline) throw new TimeoutException("Team integration test timed out");
            switch (step)
            {
                case 0:
                    Check(SceneManager.GetActiveScene().path == Scenes[0] && SelectionVisible(), "main starts with its existing Mission2 selection menu");
                    var menu = UnityEngine.Object.FindFirstObjectByType<LevelSelectMenu>();
                    var names = new SerializedObject(menu).FindProperty("sceneNames");
                    Check(Enumerable.Range(0, names.arraySize).Select(i => names.GetArrayElementAtIndex(i).stringValue).SequenceEqual(Scenes.Select(Path.GetFileNameWithoutExtension)), "the seven serialized menu destinations retain main's order");
                    Check(Menu != null && !GamePauseMenu.IsPaused, "additive mission navigation is installed");
                    Advance(1); break;
                case 1:
                    Time.timeScale = 1; SceneManager.LoadScene(Scenes[sceneIndex]); Advance(2, 1.2); break;
                case 2:
                    Check(SceneManager.GetActiveScene().path == Scenes[sceneIndex], "loaded original scene " + sceneIndex);
                    if (sceneIndex == 0)
                        UnityEngine.Object.FindFirstObjectByType<LevelSelectMenu>().SelectLevel(0);
                    Advance(3); break;
                case 3:
                    if (sceneIndex == 4)
                    {
                        Check(Menu.ReturnButton.gameObject.activeInHierarchy && Menu.ReturnButton.interactable, "return button available only in the fifth mission");
                        Check(UnityEngine.EventSystems.EventSystem.current != null, "fifth mission return button has an event system");
                        Advance(20); break;
                    }
                    Check(!Menu.ReturnButton.gameObject.activeInHierarchy && !Menu.Panel.activeInHierarchy, "no added navigation UI in " + SceneManager.GetActiveScene().name);
                    Menu.Pause();
                    Check(!GamePauseMenu.IsPaused, "Jizhi pause does not replace other missions' controls");
                    Menu.ReturnButton.onClick.Invoke();
                    SendKeys(Key.Backspace); Advance(30, .3); break;
                case 30:
                    SendKeys();
                    Check(SceneManager.GetActiveScene().path == Scenes[sceneIndex], "return callback and Backspace leave the other mission unchanged");
                    Time.timeScale = 1; SceneManager.LoadScene(Scenes[0]); Advance(4, .8); break;
                case 4:
                    Check(SceneManager.GetActiveScene().path == Scenes[0] && SelectionVisible() && !GamePauseMenu.IsPaused, "return restores the original mission-selection menu");
                    if (++sceneIndex < Scenes.Length) Advance(1); else Finish();
                    break;
                case 20:
                    Check(Campaign.Phase == Mission6_Phase_Jizhijin.Planning && Campaign.objective.text.Contains("COLLECT LETTERS") && !Campaign.timer.gameObject.activeSelf, "first PLAN hints and compact HUD migrated");
                    Check(Campaign.levels[1].Data.Width == 56 && Campaign.levels[1].Data.HeightInCells == 32 && Campaign.enemies.All(e => e.Agent.isOnNavMesh), "B+C map and both baked enemy agents migrated");
                    Campaign.GoToSecondLevel();
                    Check(Campaign.FirstSkipped && Campaign.objective.text.Contains("DARKNESS REDUCES VISIBILITY"), "direct second-level access and its PLAN hints work");
                    Campaign.BeginExploration();
                    SendKeys(Key.Z); Advance(21); break;
                case 21:
                    Check(Campaign.photo.IsVisible && Campaign.photo.Used, "Z opens the once-per-level photo");
                    SendKeys(); Menu.Pause(); elapsed = Campaign.Elapsed; cycle = Campaign.night.CycleTime; playerPosition = Campaign.moving.transform.position;
                    Advance(22, .8); break;
                case 22:
                    Check(GamePauseMenu.IsPaused && Time.timeScale == 0 && !Campaign.moving.enabled && !Campaign.mouseLook.enabled && AudioListener.pause, "own pause freezes the shared player controls without editing their scripts");
                    Check(Mathf.Approximately(Campaign.Elapsed, elapsed) && Mathf.Approximately(Campaign.night.CycleTime, cycle) && Campaign.photo.IsVisible && Vector3.Distance(Campaign.moving.transform.position, playerPosition) < .001f, "pause preserves score, night cycle, position and map photo");
                    Menu.Panel.transform.Find("Restart").GetComponent<Button>().onClick.Invoke(); Advance(23, 1.1); break;
                case 23:
                    Check(Campaign.CurrentLevel.stageNumber == 2 && Campaign.Phase == Mission6_Phase_Jizhijin.Planning && !Campaign.photo.Used && !GamePauseMenu.IsPaused, "restart button resets the current sublevel");
                    Check(UnityEngine.Object.FindObjectsByType<GamePauseMenu>(FindObjectsSortMode.None).Length == 1, "scene reload keeps only one navigation menu");
                    Campaign.BeginExploration(); Campaign.OpenPuzzle(Campaign.CurrentLevel); Menu.Pause(); elapsed = Campaign.Elapsed;
                    Advance(24, .6); break;
                case 24:
                    Check(Mathf.Approximately(Campaign.Elapsed, elapsed), "pause also freezes answer-time scoring");
                    Menu.Resume();
                    Check(Campaign.PuzzleOpen && Time.timeScale == 0 && !Campaign.moving.enabled, "resume preserves the answer panel's own pause state");
                    Menu.ReturnButton.onClick.Invoke(); Advance(27, .8); break;
                case 27:
                    Check(SceneManager.GetActiveScene().path == Scenes[0] && SelectionVisible(), "fifth mission return callback restores selection");
                    Time.timeScale = 1; SceneManager.LoadScene(Scenes[4]); Advance(28, 1); break;
                case 28:
                    Campaign.NextMission(); Advance(25, 1); break;
                case 25:
                    Check(SceneManager.GetActiveScene().path == Scenes[5], "NEXT MISSION follows main's order to Mission1");
                    SendKeys(Key.Backspace); Advance(26, .8); break;
                case 26:
                    SendKeys();
                    Check(SceneManager.GetActiveScene().path == Scenes[5] && !Menu.ReturnButton.gameObject.activeInHierarchy, "navigation is removed after leaving the fifth mission; Backspace is ignored");
                    Time.timeScale = 1; SceneManager.LoadScene(Scenes[0]); Advance(4, .8); break;
            }
        }
        catch (Exception exception)
        {
            results.Add("FAIL: " + exception); Finish();
        }
    }
}
