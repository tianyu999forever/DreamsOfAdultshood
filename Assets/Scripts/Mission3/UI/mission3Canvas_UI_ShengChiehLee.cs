using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Scene-authored Canvas: Mission1's hierarchy, wired only to Mission3's state.
public class mission3Canvas_UI_ShengChiehLee : MonoBehaviour
{
    public mission3Hotel_Manager_ShengChiehLee manager;
    public GameObject backdrop;
    public GameObject[] pages;
    public TMP_Text status, bag, prompt, notice, clock, note, journal, summary, result;
    public TMP_Text checkoutRequirement;
    public mission3Result_UI_ShengChiehLee resultsCanvas;
    public Button reviewButton;
    public Button[] ownerButtons;
    public RectTransform mapRect, playerMarker;
    public Image[] itemMarkers, noteMarkers;
    public Transform[] itemPositions, notePositions;
    public TMP_Text[] itemRows;
    public Vector2 mapWorldMin = new Vector2(-1.5f,-61.5f);
    public Vector2 mapWorldMax = new Vector2(61.5f,1.5f);
    public Vector2 mapPixelMin = new Vector2(24,24);
    public Vector2 mapPixelMax = new Vector2(1000,1000);
    int lastPage = -1;
    int lastInventory=-1,lastNotes=-1,lastChoices=-1,lastSecond=-1;
    bool lastSubmitted,lastCompleted,lastAtDesk;
    static readonly Color Cyan = new Color(.03f,.72f,.87f);
    static readonly Color Gold = new Color(.79f,.60f,.29f);

    void Awake()
    {
        for(int n=0;n<ownerButtons.Length;n++)
        {
            int item=n/3, owner=n%3;
            ownerButtons[n].onClick.AddListener(()=>Assign(item,owner));
        }
    }
    void LateUpdate()
    {
        if(manager == null) return;
        Refresh();
    }
    public void Refresh()
    {
        int page=(int)manager.CurrentPage;
        bool pageChanged=page!=lastPage;
        if(pageChanged)
        {
            backdrop.SetActive(page!=0);
            for(int i=0;i<pages.Length;i++) if(pages[i]!=null) pages[i].SetActive(i==page);
            lastPage=page;
            if(page>0&&page<pages.Length&&pages[page]!=null)
                foreach(var back in pages[page].GetComponentsInChildren<Button>(true).Where(b=>b.name=="BackButton"||b.name=="MapBackButton"))
                {
                    var label=back.GetComponentInChildren<TMP_Text>();
                    if(label!=null)label.text=manager.BackActionLabel+(manager.CurrentPage==mission3Hotel_Manager_ShengChiehLee.Page.Map?"  /  M":"");
                }
        }
        int inventory=0,notes=0,choices=0;
        for(int i=0;i<6;i++){if(manager.collected[i])inventory|=1<<i;choices|=(manager.assignment[i]+1)<<(i*2);}
        for(int i=0;i<3;i++)if(manager.notesRead[i])notes|=1<<i;
        bool inventoryChanged=inventory!=lastInventory,notesChanged=notes!=lastNotes,choicesChanged=choices!=lastChoices;
        bool stateChanged=manager.ReturnsSubmitted!=lastSubmitted||manager.IsCompleted!=lastCompleted;
        bool atDesk=manager.IsAtReturnDesk,checkoutChanged=pageChanged||inventoryChanged||choicesChanged||stateChanged||atDesk!=lastAtDesk;
        if(inventoryChanged||notesChanged)status.text="FLOOR 03  /  "+manager.CollectedCount+" OF 6 BELONGINGS  /  "+manager.notesRead.Count(x=>x)+" OF 3 NOTES";
        if(inventoryChanged)
        {
            bag.text=mission3VisualTheme_UI_ShengChiehLee.FormatInventory("BAG   "+(manager.CollectedCount==0?"Find the six lost belongings":string.Join("   /   ",Enumerable.Range(0,6).Where(i=>manager.collected[i]).Select(i=>mission3Rules_Manager_ShengChiehLee.Items[i]))));
            summary.text="RETURN AT CHECKOUT / LOST & FOUND  /  "+manager.CollectedCount+" OF 6\nChoose owners here. Confirm the return, then enter the lift to settle your score.";
        }
        prompt.text=page==0?mission3VisualTheme_UI_ShengChiehLee.FormatPrompt(manager.FocusPrompt):"";
        notice.text=manager.Notice;
        int second=Mathf.FloorToInt(manager.ElapsedSeconds);
        if(second!=lastSecond){clock.text=System.TimeSpan.FromSeconds(second).ToString(@"mm\:ss");lastSecond=second;}
        note.text=manager.CurrentNote;
        if(notesChanged)journal.text=string.Join("\n\n",Enumerable.Range(0,3).Select(g=>manager.notesRead[g]?mission3Rules_Manager_ShengChiehLee.Notes[g]:(301+g)+" / NOTE NOT READ\nFind the guest's letter in their room."));
        if(checkoutChanged&&checkoutRequirement!=null)checkoutRequirement.text=manager.CheckoutRequirement;
        if(inventoryChanged||choicesChanged||stateChanged)for(int i=0;i<6;i++)
        {
            itemRows[i].text=(i+1).ToString("00")+"  "+mission3Rules_Manager_ShengChiehLee.Items[i]+(manager.collected[i]?"":"  / NOT FOUND");
            itemRows[i].color=manager.collected[i]?new Color(.91f,.88f,.78f):new Color(.48f,.51f,.53f);
            for(int g=0;g<3;g++)
            {
                var button=ownerButtons[i*3+g];
                button.interactable=manager.collected[i]&&!manager.ReturnsSubmitted&&!manager.IsCompleted;
                button.GetComponent<Image>().color=manager.assignment[i]==g?mission3VisualTheme_UI_ShengChiehLee.SelectedOwnerColor:mission3VisualTheme_UI_ShengChiehLee.SecondaryButtonColor;
            }
        }
        if(checkoutChanged)reviewButton.interactable=!manager.ReturnsSubmitted&&atDesk&&manager.CollectedCount>=3 && Enumerable.Range(0,6).All(i=>!manager.collected[i]||manager.assignment[i]>=0);
        if(inventoryChanged)for(int i=0;i<itemMarkers.Length;i++)
        {
            itemMarkers[i].color=manager.collected[i]?new Color(.25f,.52f,.49f,.7f):Cyan;
            itemMarkers[i].GetComponentInChildren<TMP_Text>().text=manager.collected[i]?"+":(i+1).ToString();
        }
        if(notesChanged)for(int i=0;i<noteMarkers.Length;i++)
        {
            noteMarkers[i].color=manager.notesRead[i]?new Color(.42f,.57f,.43f):Gold;
        }
        if(manager.CurrentPage==mission3Hotel_Manager_ShengChiehLee.Page.Map)
        {
            for(int i=0;i<itemMarkers.Length;i++)if(itemPositions[i]!=null)Place(itemMarkers[i].rectTransform,itemPositions[i].position);
            for(int i=0;i<noteMarkers.Length;i++)if(notePositions[i]!=null)Place(noteMarkers[i].rectTransform,notePositions[i].position);
            Place(playerMarker,manager.playerBody.position);
            playerMarker.localEulerAngles=new Vector3(0,0,-manager.playerBody.rotation.eulerAngles.y);
        }
        if(resultsCanvas!=null){if(pageChanged||stateChanged)resultsCanvas.Refresh();}
        else if(manager.IsCompleted&&(pageChanged||stateChanged))result.text=manager.ResultDescription;
        lastInventory=inventory;lastNotes=notes;lastChoices=choices;lastSubmitted=manager.ReturnsSubmitted;lastCompleted=manager.IsCompleted;lastAtDesk=atDesk;
    }
    void Place(RectTransform marker,Vector3 world)
    {
        var uv=new Vector2(Mathf.InverseLerp(mapWorldMin.x,mapWorldMax.x,world.x),Mathf.InverseLerp(mapWorldMin.y,mapWorldMax.y,world.z));
        var pixel=mapPixelMin+Vector2.Scale(uv,mapPixelMax-mapPixelMin);
        marker.anchorMin=marker.anchorMax=pixel/1024f; marker.anchoredPosition=Vector2.zero;
    }
    void Assign(int item,int owner) { if(manager.collected[item]&&!manager.ReturnsSubmitted&&!manager.IsCompleted) manager.assignment[item]=owner; }
    public void Begin() { manager.BackToHotel(); }
    public void Map() { manager.SetPage(mission3Hotel_Manager_ShengChiehLee.Page.Map); }
    public void Journal() { manager.OpenJournal(); }
    public void Pause() { manager.SetPage(mission3Hotel_Manager_ShengChiehLee.Page.Pause); }
    public void Review() { if(reviewButton.interactable) manager.SetPage(mission3Hotel_Manager_ShengChiehLee.Page.Confirm); }
    public void Edit() { manager.SetPage(mission3Hotel_Manager_ShengChiehLee.Page.Checkout); }
    public void Finish() { manager.CompleteCheckout(); }
    public void Restart() { manager.Restart(); }
    public void Continue() { manager.LoadNextLevel(); }
}
