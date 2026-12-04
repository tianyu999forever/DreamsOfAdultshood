using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
public class Mission6_Photo_Player_Jizhijin : MonoBehaviour
{
    public GameObject photoPanel;
    public TMP_Text statusText, countdownText;
    public Moving moving;
    public Mission6_Grid_Level_Jizhijin level;
    public const float Duration = 5f;
    public bool Used { get; private set; }
    public bool IsVisible => photoPanel != null && photoPanel.activeSelf;
    float expiresAt;
    void Start() { Close(); Refresh(); }
    public void SetLevel(Mission6_Grid_Level_Jizhijin next)
    {
        Close(); level = next; photoPanel = next.photoPanel; countdownText = next.photoTitle; Used = false; Refresh();
    }
    public void Close() { if (photoPanel != null) photoPanel.SetActive(false); Refresh(); }
    bool CanUse() => level != null && level.campaign.Phase == Mission6_Phase_Jizhijin.Exploring && !level.campaign.PuzzleOpen && Time.timeScale > 0 && moving.enabled;
    void Update()
    {
        if (GamePauseMenu.IsPaused) return;
        if (Keyboard.current != null && Keyboard.current.zKey.wasPressedThisFrame)
        {
            if (IsVisible) Close();
            else TryUsePhoto();
        }
        if (!IsVisible) return;
        if (!CanUse() || Time.time >= expiresAt) { Close(); return; }
        countdownText.text = "MAP PHOTO / " + Mathf.CeilToInt(expiresAt - Time.time) + "s   |   Z TO CLOSE" + (level.stageNumber == 2 ? "   |   " + level.campaign.night.Status : "");
    }
    public bool TryUsePhoto()
    {
        if (Used || !CanUse() || photoPanel == null) return false;
        Used = true; expiresAt = Time.time + Duration; photoPanel.SetActive(true); countdownText.text = "MAP PHOTO / 5s"; Refresh(); return true;
    }
    public void Refresh()
    {
        if (statusText != null)
            statusText.text = "WASD MOVE / SHIFT SPRINT\n" + (IsVisible ? "Z CLOSE MAP" : Used ? "Z MAP USED" : "Z MAP / ONCE / 5s");
    }
    void OnDisable() { Close(); }
}
