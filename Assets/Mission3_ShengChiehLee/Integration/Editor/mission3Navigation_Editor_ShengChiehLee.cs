using System;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Unity processes scene copies when entering Play mode and when building a player.
// Keep these navigation overrides with Mission3 instead of editing shared scene assets.
public sealed class mission3Navigation_Editor_ShengChiehLee : IProcessSceneWithReport
{
    public const string HotelScene = "Assets/Scenes/Mission3.unity";
    public const string NextScene = "Assets/Scenes/Mission2_TianyuTang.unity";
    public int callbackOrder => 2000;

    public void OnProcessScene(Scene scene, BuildReport report)
    {
        // A null report is normal when Unity prepares a scene for Editor Play mode.
        if (scene.path == HotelScene)
        {
            var hotels = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<mission3Hotel_Manager_ShengChiehLee>(true)).ToArray();
            if (hotels.Length != 1) throw new BuildFailedException("Mission3 navigation expects one hotel manager.");
            hotels[0].nextSceneName = NextScene;
            return;
        }
        if (scene.path != NextScene) return;

        // Some Mission3-only checkouts do not contain the team's LevelSelectMenu class.
        // Inspect its serialized scene data without a compile-time dependency on that class.
        var menus = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true))
            .Where(component => component != null && component.GetType().Name == "LevelSelectMenu").ToArray();
        if (menus.Length != 1) throw new BuildFailedException("Mission3 navigation expects one opening level menu.");
        var menu = menus[0];
        var names = new SerializedObject(menu).FindProperty("sceneNames");
        if (names == null || !names.isArray) throw new BuildFailedException("Opening menu sceneNames is missing.");
        var destinations = Enumerable.Range(0, names.arraySize)
            .Select(index => names.GetArrayElementAtIndex(index).stringValue.Trim()).ToArray();
        int hotelIndex = Array.IndexOf(destinations, "Mission3");
        int mission2Index = Array.IndexOf(destinations, "Mission2_TianyuTang");
        if (hotelIndex < 0 || mission2Index < 0)
            throw new BuildFailedException("Opening menu must contain Mission3 and Mission2_TianyuTang destinations.");

        int hotelLinks = 0, mission2Links = 0;
        foreach (var button in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Button>(true)))
        {
            string label = button.GetComponentInChildren<TMP_Text>(true)?.text
                ?? button.GetComponentInChildren<Text>(true)?.text ?? button.name;
            string key = Regex.Replace(label, @"\s+", "").ToUpperInvariant();
            if (key != "MISSION2" && key != "MISSION3") continue;
            var serialized = new SerializedObject(button);
            var calls = serialized.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
            if (calls == null) continue;
            for (int index = 0; index < calls.arraySize; index++)
            {
                var call = calls.GetArrayElementAtIndex(index);
                if (call.FindPropertyRelative("m_Target").objectReferenceValue != menu
                    || call.FindPropertyRelative("m_MethodName").stringValue != "SelectLevel") continue;
                call.FindPropertyRelative("m_Arguments.m_IntArgument").intValue = key == "MISSION3" ? hotelIndex : mission2Index;
                if (key == "MISSION3") hotelLinks++; else mission2Links++;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        if (hotelLinks != 1 || mission2Links != 1)
            throw new BuildFailedException("Mission3 navigation expects exactly one MISSION 2 and one MISSION 3 button.");
    }
}
