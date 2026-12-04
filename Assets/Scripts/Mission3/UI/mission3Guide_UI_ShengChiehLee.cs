using System.Linq;
using TMPro;
using UnityEngine;

// Event-driven introduction. Looking at the map never reveals item ownership or the hidden door.
public class mission3Guide_UI_ShengChiehLee : MonoBehaviour
{
    public mission3Hotel_Manager_ShengChiehLee manager;
    public GameObject objectiveCard;
    public TMP_Text objective,controls;
    public bool MapViewed { get; private set; }
    public bool JournalViewed { get; private set; }
    bool firstPickup,letterReminder;
    int lastProgress=-1;
    bool lastExploring;
    public string ObjectiveText
    {
        get
        {
            if(manager.IsCompleted)return "SHIFT COMPLETE\nYour belongings have been returned.";
            if(manager.ReturnsSubmitted)return "07 / ENTER THE LIFT\nBelongings returned. Settle your score inside, then continue.";
            if(manager.CollectedCount>=3)return "06 / READY TO RETURN\n"+manager.CollectedCount+" / 6 found. Return at Lost & Found.\nOr find all 6 for more points.";
            if(manager.CollectedCount>0)return "05 / SEARCH THE HOTEL\nFind "+(3-manager.CollectedCount)+" more to unlock checkout.\nUse guest notes to identify owners.";
            if(manager.notesRead.Any(x=>x))return !JournalViewed?"03 / KEEP THE CLUES\nPress TAB to open your saved guest journal.":"04 / FIND A BELONGING\nFind a cyan number on the map. E picks it up.";
            if(!MapViewed)return "01 / GET YOUR BEARINGS\nInspect the lobby map with E, or press M.";
            return "02 / MEET THE GUESTS\nRead a guest note. Start with 301 / west wing.";
        }
    }
    public void PageOpened(mission3Hotel_Manager_ShengChiehLee.Page page)
    {
        if(page==mission3Hotel_Manager_ShengChiehLee.Page.Map)MapViewed=true;
        if(page==mission3Hotel_Manager_ShengChiehLee.Page.Journal&&manager.notesRead.Any(x=>x))JournalViewed=true;
        if(page==mission3Hotel_Manager_ShengChiehLee.Page.Note)letterReminder=true;
        if(page==mission3Hotel_Manager_ShengChiehLee.Page.None&&letterReminder)
        {
            letterReminder=false;manager.ShowHint("Guest note saved. TAB opens your journal. A belonging's location does not tell you its owner.");
        }
        Refresh();
    }
    public void ItemCollected()
    {
        if(firstPickup)return;firstPickup=true;
        manager.ShowHint("In your bag! Match it to a guest's clues. Where you found it is not necessarily who owns it.");
    }
    void Update(){Refresh();}
    public void Refresh()
    {
        if(manager==null)return;
        bool exploring=manager.CurrentPage==mission3Hotel_Manager_ShengChiehLee.Page.None;
        bool hasNotes=false;for(int i=0;i<manager.notesRead.Length;i++)hasNotes|=manager.notesRead[i];
        int progress=manager.CollectedCount|(hasNotes?8:0)|(MapViewed?16:0)|(JournalViewed?32:0)|(manager.ReturnsSubmitted?64:0)|(manager.IsCompleted?128:0);
        if(objectiveCard!=null&&objectiveCard.activeSelf!=exploring)objectiveCard.SetActive(exploring);
        if(progress==lastProgress&&exploring==lastExploring)return;
        lastProgress=progress;lastExploring=exploring;
        if(objective!=null)objective.text=mission3VisualTheme_UI_ShengChiehLee.FormatObjective(ObjectiveText);
        if(controls!=null)controls.text=exploring?
            (!MapViewed?"WASD  MOVE     M  FLOOR PLAN     E  INTERACT     ESC  PAUSE":"E  INTERACT     M  MAP     TAB  JOURNAL     Q  WATCH     ESC  PAUSE"):
            "WASD  MOVE     SHIFT  RUN     E  INTERACT     M  MAP     TAB  JOURNAL     Q  WATCH     ESC  PAUSE";
    }
}
