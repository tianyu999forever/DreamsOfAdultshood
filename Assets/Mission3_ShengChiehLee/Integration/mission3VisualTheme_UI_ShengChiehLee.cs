using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Styles only Mission3's live UI instances. No shared fonts, materials, prefabs or scenes are edited.
[DefaultExecutionOrder(700)]
public class mission3VisualTheme_UI_ShengChiehLee : MonoBehaviour
{
    static readonly Color Ink=new Color(.045f,.075f,.09f),Panel=new Color(.055f,.095f,.11f,.995f);
    static readonly Color Paper=new Color(.94f,.92f,.86f),Muted=new Color(.65f,.70f,.70f),Brass=new Color(.79f,.67f,.44f);
    public static readonly Color SecondaryButtonColor=new Color(.11f,.17f,.19f);
    public static readonly Color SelectedOwnerColor=new Color(.34f,.29f,.20f);
    const string ReturnName="Mission3_ReturnToSelection_ShengChiehLee";
    static string lastPrompt,lastFormattedPrompt;
    mission3Hotel_Manager_ShengChiehLee hotel;
    mission3Canvas_UI_ShengChiehLee ui;
    mission3Tutorial_Manager_ShengChiehLee tutorial;
    TMP_FontAsset font;
    Sprite rounded;
    GameObject header,inventory,crosshair,interactionPlate,trainingShade;
    readonly TMP_Text[] journalBody=new TMP_Text[3],journalState=new TMP_Text[3];
    int lastNotes=-1,lastPage=-1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetSession(){SceneManager.sceneLoaded-=Install;lastPrompt=lastFormattedPrompt=null;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register(){SceneManager.sceneLoaded-=Install;SceneManager.sceneLoaded+=Install;}
    static void Install(Scene scene,LoadSceneMode mode)
    {
        foreach(var manager in scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<mission3Hotel_Manager_ShengChiehLee>(true)))
            if(manager.GetComponent<mission3VisualTheme_UI_ShengChiehLee>()==null)manager.gameObject.AddComponent<mission3VisualTheme_UI_ShengChiehLee>();
    }

    public static string FormatObjective(string value)
    {
        int split=value.IndexOf('\n');
        return split<0?value:"<size=13><color=#C9AB70>"+value.Substring(0,split)+"</color></size>\n"+value.Substring(split+1);
    }
    public static string FormatInventory(string value)=>value.StartsWith("BAG")?"<color=#C9AB70><b>BAG</b></color>"+value.Substring(3):value;
    public static string FormatPrompt(string value)
    {
        if(value==lastPrompt)return lastFormattedPrompt;
        lastPrompt=value;
        lastFormattedPrompt=value.Length>2&&value[0]=='E'?"<color=#C9AB70><b>E</b></color>  "+value.Substring(1).TrimStart():value;
        return lastFormattedPrompt;
    }

    void Start()
    {
        hotel=GetComponent<mission3Hotel_Manager_ShengChiehLee>();ui=hotel.canvasUI;if(ui==null)return;
        font=ui.status.font;
        rounded=ui.pages[(int)mission3Hotel_Manager_ShengChiehLee.Page.Pause].GetComponentsInChildren<Button>(true)
            .Select(button=>button.image==null?null:button.image.sprite).FirstOrDefault(sprite=>sprite!=null);
        foreach(var page in ui.pages.Where(page=>page!=null))
            foreach(var button in page.GetComponentsInChildren<Button>(true))StyleButton(button);
        var shade=ui.backdrop.GetComponent<Image>();if(shade!=null)shade.color=new Color(.005f,.012f,.018f,.97f);
        StyleHud();StyleWelcome();StylePause();StyleJournal();StyleNote();StyleMap();StyleCheckout();StyleConfirmation();StyleResults();
        tutorial=gameObject.scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<mission3Tutorial_Manager_ShengChiehLee>(true)).FirstOrDefault();
        if(tutorial!=null)StyleTutorial();
        UpdateState();
    }

    void LateUpdate(){if(ui!=null)UpdateState();}
    void UpdateState()
    {
        bool exploring=hotel.CurrentPage==mission3Hotel_Manager_ShengChiehLee.Page.None;
        int page=(int)hotel.CurrentPage;
        if(page!=lastPage)
        {
            lastPage=page;Visible(header,exploring);Visible(inventory,exploring);Visible(crosshair,exploring);
            if(hotel.guide!=null&&hotel.guide.controls!=null)Visible(hotel.guide.controls.gameObject,exploring);
            if(ui.notice!=null)
            {
                var r=ui.notice.rectTransform;r.anchorMin=r.anchorMax=new Vector2(.5f,exploring?0:1);r.pivot=new Vector2(.5f,exploring?0:1);
                r.anchoredPosition=new Vector2(0,exploring?146:-8);r.sizeDelta=new Vector2(1200,exploring?60:40);ui.notice.transform.SetAsLastSibling();
            }
        }
        if(interactionPlate!=null)Visible(interactionPlate,exploring&&!string.IsNullOrEmpty(ui.prompt.text));
        if(ui.notice!=null)Visible(ui.notice.gameObject,hotel.CurrentPage!=mission3Hotel_Manager_ShengChiehLee.Page.Result&&!string.IsNullOrEmpty(ui.notice.text));
        int notes=0;for(int i=0;i<3;i++)if(hotel.notesRead[i])notes|=1<<i;
        if(notes!=lastNotes)
        {
            lastNotes=notes;
            for(int i=0;i<3;i++)if(journalBody[i]!=null)
            {
                bool read=hotel.notesRead[i];int split=mission3Rules_Manager_ShengChiehLee.Notes[i].IndexOf('\n');
                journalBody[i].text=read?mission3Rules_Manager_ShengChiehLee.Notes[i].Substring(split+1):"Find this guest's letter to uncover their story.";
                journalBody[i].color=read?Paper:Muted;journalState[i].text=read?"NOTE READ":"NOT FOUND";
                journalState[i].color=read?new Color(.52f,.79f,.71f):Muted;
            }
        }
        if(tutorial!=null&&trainingShade!=null)
        {
            bool overlay=tutorial.welcomePanel.activeInHierarchy||tutorial.pausePanel.activeInHierarchy||tutorial.toolsPanel.activeInHierarchy;
            Visible(trainingShade,overlay);
            bool showTrainingHud=!overlay&&tutorial.CurrentStep!=mission3Tutorial_Manager_ShengChiehLee.Step.Finished;
            Visible(tutorial.titleLabel.transform.parent.gameObject,showTrainingHud);
            Visible(tutorial.progressLabel.transform.parent.gameObject,showTrainingHud);
            Visible(tutorial.promptLabel.gameObject,showTrainingHud);
            Visible(tutorial.promptLabel.transform.parent.Find("Reticle")?.gameObject,showTrainingHud);
        }
    }

    void StyleHud()
    {
        header=ui.transform.Find("HUD header")?.gameObject;inventory=ui.bag.transform.parent.gameObject;crosshair=ui.transform.Find("Crosshair")?.gameObject;
        if(header!=null)
        {
            var rect=(RectTransform)header.transform;rect.anchorMin=new Vector2(0,1);rect.anchorMax=Vector2.one;rect.pivot=new Vector2(.5f,1);rect.offsetMin=new Vector2(32,-108);rect.offsetMax=new Vector2(-32,-28);
            Surface(header.transform,new Color(.035f,.065f,.08f,.92f));
            Label(header.transform.Find("Mission title")?.GetComponent<TMP_Text>(),26,Paper,true);
            Top(header.transform.Find("Mission title"),20,10,1000,34);
            Label(ui.status,16,Muted);Top(ui.status.transform,20,48,1200,24);
            Label(ui.clock,26,Paper,false,TextAlignmentOptions.Center);Right(ui.clock.transform,12,9,150,36);
            var clockLabel=header.transform.Find("Clock label");Label(clockLabel?.GetComponent<TMP_Text>(),12,Brass,false,TextAlignmentOptions.Center);Right(clockLabel,12,48,150,20);
        }
        var bagRect=(RectTransform)inventory.transform;bagRect.anchorMin=Vector2.zero;bagRect.anchorMax=new Vector2(1,0);bagRect.pivot=new Vector2(.5f,0);bagRect.offsetMin=new Vector2(32,66);bagRect.offsetMax=new Vector2(-32,126);
        Surface(inventory.transform,new Color(.035f,.065f,.08f,.94f));Label(ui.bag,20,Paper,false,TextAlignmentOptions.Left);Stretch(ui.bag.rectTransform,20,8);
        if(hotel.guide!=null)
        {
            var guide=hotel.guide;
            if(guide.objectiveCard!=null)
            {
                var r=(RectTransform)guide.objectiveCard.transform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one;r.anchoredPosition=new Vector2(-32,-128);r.sizeDelta=new Vector2(520,148);
                Surface(r,new Color(.035f,.065f,.08f,.96f));Label(guide.objective,22,Paper);Stretch(guide.objective.rectTransform,20,14);
            }
            if(guide.controls!=null)
            {
                Label(guide.controls,17,Muted,false,TextAlignmentOptions.Center);var r=guide.controls.rectTransform;r.anchorMin=r.anchorMax=new Vector2(.5f,0);r.pivot=new Vector2(.5f,0);r.anchoredPosition=new Vector2(0,22);r.sizeDelta=new Vector2(1760,28);
            }
        }
        if(hotel.nightPatrol!=null&&hotel.nightPatrol.statusCard!=null)
        {
            var r=(RectTransform)hotel.nightPatrol.statusCard.transform;r.anchorMin=r.anchorMax=r.pivot=Vector2.one;r.anchoredPosition=new Vector2(-32,-286);r.sizeDelta=new Vector2(520,44);
            Surface(r,new Color(.035f,.065f,.08f,.96f));var text=hotel.nightPatrol.status;if(text!=null){text.font=font;text.fontSize=17;Stretch(text.rectTransform,14,5);text.alignment=TextAlignmentOptions.Center;}
        }
        Label(ui.prompt,24,Paper,false,TextAlignmentOptions.Center);Center(ui.prompt.transform,new Vector2(0,-152),new Vector2(820,56));
        var plate=Box(ui.transform,"Mission3_InteractionPlate",new Vector2(0,-152),new Vector2(880,60),new Color(.035f,.065f,.08f,.94f));
        plate.transform.SetSiblingIndex(ui.prompt.transform.GetSiblingIndex());interactionPlate=plate.gameObject;
        Label(ui.notice,20,Brass,false,TextAlignmentOptions.Center);var notice=ui.notice.rectTransform;notice.anchorMin=notice.anchorMax=new Vector2(.5f,1);notice.pivot=new Vector2(.5f,1);notice.anchoredPosition=new Vector2(0,-112);notice.sizeDelta=new Vector2(1100,36);
    }

    void StyleWelcome()
    {
        var root=Page(mission3Hotel_Manager_ShengChiehLee.Page.Welcome);Card(root,new Vector2(1440,800));
        TextAt(root,"Brief",48,184,760,324,25,Paper);
        var score=root.Find("Score guide");TextAt(root,"Score guide",948,184,440,352,22,Brass);
        var separator=root.Find("Brief separator");if(separator!=null){Top(separator,886,182,1,354);separator.GetComponent<Image>().color=new Color(.79f,.67f,.44f,.22f);}
        TextAt(root,"Rewards",48,550,790,76,17,Muted);
        TextAt(root,"Your first steps",48,412,760,112,18,Muted);
        ButtonAt(root,"BeginButton",48,682,440,62,true);ButtonAt(root,"MapButton",512,682,370,62);
    }

    void StylePause()
    {
        var root=Page(mission3Hotel_Manager_ShengChiehLee.Page.Pause);Card(root,new Vector2(1080,740));
        TextAt(root,"Pause hint",48,178,984,100,24,Muted);
        ButtonAt(root,"ContinueButton",48,318,984,66,true);
        ButtonAt(root,"MapButton",48,404,480,60);ButtonAt(root,"JournalButton",552,404,480,60);
        ButtonAt(root,ReturnName,48,514,984,60);
        var hint=root.Find("Mission3_LevelSelectHint");if(hint!=null){Top(hint,48,590,984,50);Label(hint.GetComponent<TMP_Text>(),16,Muted);}
        var exit=root.Find("ExitDemoButton");if(exit!=null)ButtonAt(root,"ExitDemoButton",48,660,260,42,false,18);
    }

    void StyleJournal()
    {
        var root=Page(mission3Hotel_Manager_ShengChiehLee.Page.Journal);Card(root,new Vector2(1440,820));
        ui.journal.gameObject.SetActive(false);
        for(int i=0;i<3;i++)
        {
            var card=Box(root,"Mission3_GuestCard_"+i,Vector2.zero,new Vector2(1344,144),SecondaryButtonColor);Top(card.transform,48,178+i*166,1344,144);
            var badge=Box(card.transform,"Room",Vector2.zero,new Vector2(72,72),new Color(.24f,.22f,.17f));Top(badge.transform,20,24,72,72);
            var room=NewLabel(badge.transform,"Number",(301+i).ToString(),25,Brass,TextAlignmentOptions.Center);Stretch(room.rectTransform,4,4);
            string title=mission3Rules_Manager_ShengChiehLee.Notes[i].Split('\n')[0];int slash=title.IndexOf('/');if(slash>=0)title=title.Substring(slash+1).Trim();
            var heading=NewLabel(card.transform,"Guest",title,14,Brass);Top(heading.transform,116,20,820,24);heading.characterSpacing=1.1f;
            journalState[i]=NewLabel(card.transform,"State","",12,Muted,TextAlignmentOptions.Right);Top(journalState[i].transform,1070,20,250,24);
            journalBody[i]=NewLabel(card.transform,"Note","",24,Paper);Top(journalBody[i].transform,116,56,1200,78);
        }
        ButtonAt(root,"BackButton",48,724,400,56);
    }

    void StyleNote()
    {
        var root=Page(mission3Hotel_Manager_ShengChiehLee.Page.Note);Card(root,new Vector2(1300,820));
        var letter=Box(root,"Mission3_LetterPaper",Vector2.zero,new Vector2(1204,472),new Color(.88f,.85f,.77f));Top(letter.transform,48,178,1204,472);
        ui.note.transform.SetParent(letter.transform,false);Top(ui.note.transform,40,34,1124,402);Label(ui.note,27,Ink);ui.note.lineSpacing=12;
        TextAt(root,"Saved hint",48,672,1204,32,17,Muted);ButtonAt(root,"BackButton",48,732,360,52);
    }

    void StyleMap()
    {
        var root=Page(mission3Hotel_Manager_ShengChiehLee.Page.Map);Card(root,new Vector2(1560,900));
        Top(ui.mapRect,48,190,624,624);
        TextAt(root,"Legend heading",720,184,792,30,14,Brass);
        for(int i=0;i<6;i++)TextAt(root,"LegendItem "+i,720,228+i*44,792,36,23,Paper);
        TextAt(root,"Legend key",720,524,792,230,20,Muted);
        ButtonAt(root,"MapBackButton",720,814,792,52);
    }

    void StyleCheckout()
    {
        var root=Page(mission3Hotel_Manager_ShengChiehLee.Page.Checkout);Card(root,new Vector2(1560,900));
        Label(ui.summary,21,Paper);Top(ui.summary.transform,48,178,1464,82);Visible(root.Find("Owners")?.gameObject,false);
        string[] guests={"301 / TRAVELLER","302 / MUSICIAN","303 / BOTANIST"};
        for(int g=0;g<3;g++){var heading=NewLabel(root,"Mission3_OwnerHeading_"+g,guests[g],13,Brass,TextAlignmentOptions.Center);Top(heading.transform,728+g*262,274,220,26);}
        for(int i=0;i<6;i++)
        {
            Label(ui.itemRows[i],23,hotel.collected[i]?Paper:Muted,false,TextAlignmentOptions.Left);Top(ui.itemRows[i].transform,48,320+i*64,620,48);
            for(int g=0;g<3;g++){var button=ui.ownerButtons[i*3+g];StyleButton(button);Top(button.transform,728+g*262,320+i*64,220,48);button.image.color=hotel.assignment[i]==g?SelectedOwnerColor:SecondaryButtonColor;}
            var rule=root.Find("Item rule "+i);if(rule!=null){Top(rule,48,376+i*64,1464,1);rule.GetComponent<Image>().color=new Color(.65f,.70f,.70f,.15f);}
        }
        if(ui.checkoutRequirement!=null){Label(ui.checkoutRequirement,19,Brass);Top(ui.checkoutRequirement.transform,48,734,1464,42);}
        ButtonAt(root,"BackButton",48,812,360,56);ButtonAt(root,"JournalButton",506,812,430,56);ButtonAt(root,"ReviewButton",1032,812,480,56,true);
    }

    void StyleConfirmation()
    {
        var root=Page(mission3Hotel_Manager_ShengChiehLee.Page.Confirm);Card(root,new Vector2(1140,680));
        TextAt(root,"Confirmation",48,182,1044,266,25,Paper);
        ButtonAt(root,"EditButton",48,556,440,62);ButtonAt(root,"FinalizeButton",512,556,580,62,true);
    }

    void StyleResults()
    {
        var result=ui.resultsCanvas;if(result==null)return;var root=result.transform.Find("ResultPanel");if(root==null)return;
        var backdrop=result.transform.Find("Backdrop");if(backdrop!=null)backdrop.GetComponent<Image>().color=new Color(.005f,.012f,.018f,.99f);
        Card(root,new Vector2(1460,860));TextAt(root,"Hotel",1180,42,232,28,15,Brass,TextAlignmentOptions.Right);
        var hero=root.Find("Final score card");Top(hero,48,178,348,486);Surface(hero,SecondaryButtonColor);
        TextAt(hero,"Final score heading",20,24,308,26,13,Brass,TextAlignmentOptions.Center);
        Label(result.totalScore,112,Paper,true,TextAlignmentOptions.Center);Top(result.totalScore.transform,20,68,308,146);
        TextAt(hero,"Maximum",20,214,308,32,17,Muted,TextAlignmentOptions.Center);
        var scoreRule=hero.Find("Score divider");if(scoreRule!=null){Top(scoreRule,24,268,300,1);scoreRule.GetComponent<Image>().color=new Color(.79f,.67f,.44f,.2f);}
        Label(result.summary,19,Paper);Top(result.summary.transform,22,300,304,114);result.summary.lineSpacing=7;
        TextAt(hero,"Locked hint",18,444,312,24,11,Brass,TextAlignmentOptions.Center);
        string[] names={"Correct returns","Guest pairs","Exploration"};TMP_Text[] points={result.itemPoints,result.pairPoints,result.explorationPoints};TMP_Text[] details={result.itemDetail,result.pairDetail,result.explorationDetail};
        for(int i=0;i<3;i++)
        {
            var card=root.Find(names[i]);Top(card,424+i*336,178,316,124);Surface(card,SecondaryButtonColor);
            foreach(var text in card.GetComponentsInChildren<TMP_Text>(true))if(text!=points[i]&&text!=details[i]){Label(text,12,Brass,false,TextAlignmentOptions.Center);Top(text.transform,12,14,292,22);}
            Label(points[i],32,Paper,false,TextAlignmentOptions.Center);Top(points[i].transform,12,40,292,40);
            Label(details[i],14,Muted,false,TextAlignmentOptions.Center);Top(details[i].transform,12,90,292,24);
        }
        TextAt(root,"Items heading",442,328,450,26,12,Brass);TextAt(root,"Owners heading",1050,328,100,26,12,Brass,TextAlignmentOptions.Center);TextAt(root,"Returns heading",1164,328,240,26,12,Brass,TextAlignmentOptions.Center);
        for(int i=0;i<6;i++)
        {
            var row=root.Find("Belonging "+(i+1));Top(row,424,370+i*49,988,44);Surface(row,i%2==0?new Color(.08f,.13f,.15f):new Color(.065f,.11f,.13f));
            TextAt(row,"Name",16,3,570,38,23,Paper,TextAlignmentOptions.Left);
            Label(result.ownerLabels[i],22,Muted,false,TextAlignmentOptions.Center);Top(result.ownerLabels[i].transform,620,3,110,38);
            result.itemStates[i].font=font;result.itemStates[i].fontSize=20;result.itemStates[i].alignment=TextAlignmentOptions.Center;Top(result.itemStates[i].transform,744,3,232,38);
        }
        Label(result.nextLevelHint,19,Muted,false,TextAlignmentOptions.Center);Top(result.nextLevelHint.transform,48,706,1364,36);
        StyleButton(result.replayButton);Top(result.replayButton.transform,48,770,400,56);
        ButtonAt(root,ReturnName,470,770,470,56);
        StyleButton(result.continueButton,true);Top(result.continueButton.transform,992,770,420,56);
        var hint=root.Find("Mission3_LevelSelectHint");if(hint!=null){Top(hint,48,744,1364,22);Label(hint.GetComponent<TMP_Text>(),14,Muted,false,TextAlignmentOptions.Center);}
    }

    void StyleTutorial()
    {
        var parent=tutorial.welcomePanel.transform.parent;
        var shade=Box(parent,"Mission3_TrainingDimmer",Vector2.zero,Vector2.zero,new Color(.005f,.012f,.018f,.97f));Stretch(shade.rectTransform,0,0);shade.transform.SetSiblingIndex(tutorial.welcomePanel.transform.GetSiblingIndex());trainingShade=shade.gameObject;
        TrainingCard(tutorial.welcomePanel.transform,tutorial.beginButton,760);
        TrainingCard(tutorial.pausePanel.transform,tutorial.resumeButton,680);
        Label(tutorial.stepLabel,15,Brass);Label(tutorial.titleLabel,30,Paper,true);Label(tutorial.instructionLabel,24,Paper);Label(tutorial.keyLabel,18,Brass);Label(tutorial.progressLabel,17,Muted,false,TextAlignmentOptions.Center);Label(tutorial.promptLabel,23,Paper,false,TextAlignmentOptions.Center);
        var hud=tutorial.titleLabel.transform.parent;Surface(hud,new Color(.035f,.065f,.08f,.96f));
        var rect=(RectTransform)hud;rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(24,-24);rect.sizeDelta=new Vector2(610,300);
        Top(tutorial.stepLabel.transform,24,20,562,26);Top(tutorial.titleLabel.transform,24,60,562,50);
        Top(tutorial.instructionLabel.transform,24,126,562,100);Top(tutorial.keyLabel.transform,24,254,562,30);
        if(tutorial.progressFill!=null)tutorial.progressFill.color=Brass;
    }
    void TrainingCard(Transform root,Button primary,float height)
    {
        Center(root,Vector2.zero,new Vector2(1100,height));Surface(root,Panel,true);
        var eyebrow=NewLabel(root,"Mission3_TrainingSection","NIGHT SHIFT / TUTORIAL",13,Brass);Top(eyebrow.transform,52,44,996,26);eyebrow.characterSpacing=1.2f;
        TextAt(root,"Heading",52,96,996,92,36,Paper);
        TextAt(root,"Message",52,226,996,190,25,Muted);root.Find("Message").GetComponent<TMP_Text>().lineSpacing=10;
        StyleButton(primary,true);Top(primary.transform,52,height-204,440,64);
        ButtonAt(root,ReturnName,516,height-204,532,64);
        var hint=root.Find("Mission3_LevelSelectHint");if(hint!=null){Top(hint,52,height-116,996,48);Label(hint.GetComponent<TMP_Text>(),16,Muted);}
    }

    Transform Page(mission3Hotel_Manager_ShengChiehLee.Page page)=>ui.pages[(int)page].transform;
    void Card(Transform root,Vector2 size)
    {
        Center(root,Vector2.zero,size);Surface(root,Panel,true);
        var edge=root.Find("Gold rule")??root.Find("Gold edge");if(edge!=null){Top(edge,48,22,58,3);edge.GetComponent<Image>().color=Brass;}
        TextAt(root,"Section",48,42,size.x-96,26,13,Brass);var section=root.Find("Section")?.GetComponent<TMP_Text>();if(section!=null)section.characterSpacing=1.2f;
        TextAt(root,"Title",48,82,size.x-96,64,40,Paper);
        var divider=root.Find("Divider")??root.Find("Header divider");if(divider!=null){Top(divider,48,152,size.x-96,1);divider.GetComponent<Image>().color=new Color(.79f,.67f,.44f,.20f);}
    }
    void StyleButton(Button button,bool primary=false,int size=24)
    {
        if(button==null)return;
        if(button.image!=null){button.image.sprite=rounded;button.image.type=Image.Type.Sliced;button.image.color=primary?Brass:SecondaryButtonColor;}
        var colors=button.colors;colors.normalColor=new Color(.91f,.91f,.91f);colors.highlightedColor=Color.white;colors.selectedColor=new Color(1,.97f,.90f);colors.pressedColor=new Color(.70f,.72f,.73f);colors.disabledColor=new Color(.40f,.45f,.46f,.72f);colors.colorMultiplier=1.1f;colors.fadeDuration=.12f;button.colors=colors;
        var text=button.GetComponentInChildren<TMP_Text>(true);Label(text,size,primary?Ink:Paper,false,TextAlignmentOptions.Center);
        if(text!=null){Stretch(text.rectTransform,12,4);text.enableAutoSizing=true;text.fontSizeMin=15;text.fontSizeMax=size;text.textWrappingMode=TextWrappingModes.NoWrap;}
    }
    void ButtonAt(Transform root,string name,float x,float y,float width,float height,bool primary=false,int fontSize=24)
    {
        var child=root.Find(name);if(child==null)return;var button=child.GetComponent<Button>();if(button==null)return;StyleButton(button,primary,fontSize);Top(child,x,y,width,height);
    }
    void TextAt(Transform root,string name,float x,float y,float width,float height,int size,Color color,TextAlignmentOptions alignment=TextAlignmentOptions.TopLeft)
    {
        if(root==null)return;var child=root.Find(name);if(child==null)return;Label(child.GetComponent<TMP_Text>(),size,color,false,alignment);Top(child,x,y,width,height);
    }
    void Label(TMP_Text text,int size,Color color,bool bold=false,TextAlignmentOptions alignment=TextAlignmentOptions.TopLeft)
    {
        if(text==null)return;text.font=font;text.fontSize=size;text.enableAutoSizing=false;text.fontStyle=bold?FontStyles.Bold:FontStyles.Normal;text.color=color;text.alignment=alignment;text.lineSpacing=3;text.characterSpacing=0;text.paragraphSpacing=0;text.margin=Vector4.zero;text.textWrappingMode=TextWrappingModes.Normal;
    }
    TMP_Text NewLabel(Transform parent,string name,string value,int size,Color color,TextAlignmentOptions alignment=TextAlignmentOptions.TopLeft)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI));go.transform.SetParent(parent,false);var text=go.GetComponent<TextMeshProUGUI>();text.text=value;text.raycastTarget=false;Label(text,size,color,false,alignment);return text;
    }
    Image Box(Transform parent,string name,Vector2 position,Vector2 size,Color color)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);Center(go.transform,position,size);var image=go.GetComponent<Image>();image.color=color;image.sprite=rounded;image.type=Image.Type.Sliced;image.raycastTarget=false;return image;
    }
    void Surface(Transform root,Color color,bool border=false)
    {
        if(root==null)return;var image=root.GetComponent<Image>();if(image==null)return;image.color=color;image.sprite=rounded;image.type=Image.Type.Sliced;
        if(border){var outline=root.GetComponent<Outline>();if(outline==null)outline=root.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.79f,.67f,.44f,.16f);outline.effectDistance=new Vector2(1,-1);}
    }
    static void Top(Transform target,float x,float y,float width,float height)
    {
        if(target==null)return;var r=(RectTransform)target;r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(width,height);
    }
    static void Right(Transform target,float x,float y,float width,float height)
    {
        if(target==null)return;var r=(RectTransform)target;r.anchorMin=r.anchorMax=new Vector2(1,1);r.pivot=Vector2.one;r.anchoredPosition=new Vector2(-x,-y);r.sizeDelta=new Vector2(width,height);
    }
    static void Center(Transform target,Vector2 position,Vector2 size)
    {
        var r=(RectTransform)target;r.anchorMin=r.anchorMax=r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=position;r.sizeDelta=size;
    }
    static void Stretch(RectTransform rect,float horizontal,float vertical)
    {
        rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=new Vector2(horizontal,vertical);rect.offsetMax=new Vector2(-horizontal,-vertical);
    }
    static void Visible(GameObject target,bool value){if(target!=null&&target.activeSelf!=value)target.SetActive(value);}
}
