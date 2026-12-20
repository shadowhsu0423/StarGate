using UnityEngine;

public sealed partial class TrialHud
{
    private static readonly Color PanelBg = new Color(0.05f, 0.14f, 0.18f, 0.78f);
    private static readonly Color Gold = new Color(0.90f, 0.74f, 0.34f, 0.95f);
    private static readonly Color Ink = new Color(0.94f, 0.96f, 0.97f, 1f);
    private bool initialized, help;
    private Font font;
    private GUIStyle titleStyle, bodyStyle, centerTitleStyle, centerBodyStyle;

    public bool BridgeFocus,Fighting,Sparring;
    public string HandHint;
    public float Mining;
    public void Draw(bool chinese, bool pad, bool playing, int view, int edits, string clue, string notice, StarGate.World.FieldPack pack, byte selected,float stamina,string performance)
    {
        EnsureInit();
        if(Event.current.type==EventType.KeyDown && Event.current.keyCode==KeyCode.F1)
        {
            help=!help;
            Event.current.Use();
        }
        float scale = Mathf.Clamp(Mathf.Min(Screen.width / 1280f, Screen.height / 720f), 0.75f, 3f);
        float w = Screen.width / scale, h = Screen.height / scale;
        Matrix4x4 prevMatrix = GUI.matrix;
        Color prevColor = GUI.color;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        try
        {
            if(!playing&&Sparring)
            {
                DrawPanel(new Rect(w*.5f-190,h-97,380,58));
                GUI.Label(new Rect(w*.5f-190,h-97,380,58),chinese?(pad?"按 Start 進入練習場":"點一下，進入練習場"):(pad?"Start · Practice":"Click to practice"),centerTitleStyle);
                return;
            }
            if (!playing&&BridgeFocus){DrawPanel(new Rect(w*.5f-178,h-97,356,58));GUI.Label(new Rect(w*.5f-178,h-97,356,58),chinese?(pad?"按 Start 進入山谷":"點一下，進入山谷"):(pad?"Start · Enter valley":"Click to enter valley"),centerTitleStyle);return;}
            if (!playing) { DrawPausePrompt(w, h, chinese, pad, pack!=null&&string.IsNullOrEmpty(notice)?(chinese?"右前方木堆尋古鐘 · 右側工坊 · F 或十字右":"Bell by timber ahead right · F / D-right"):notice); return; }
            if(help)
            {
                DrawStatus(chinese,view,edits,notice);
                if(!string.IsNullOrEmpty(clue))
                {
                    DrawPanel(new Rect(w-354,16,338,40));
                    GUI.Label(new Rect(w-346,20,322,32),clue,centerBodyStyle);
                }
            }
            else if(!string.IsNullOrEmpty(notice))
            {
                string simple=notice;
                DrawPanel(new Rect(18,18,310,36));
                GUI.Label(new Rect(30,22,294,28),simple,titleStyle);
            }
            if(pack!=null&&view!=2&&(!Fighting||help))
            {
                float left=(w-416)*.5f;
                int tool=pack.ActivePick;
                if(!BridgeFocus||help)DrawPanel(new Rect(w-258,h-122,240,42));
                string pick=tool==0?"":(tool==6?(chinese?"石鎬 ":"Stone "):(chinese?"青晶鎬 ":"Jade "))+pack.Life(tool)+"/"+StarGate.World.FieldPack.MaxLife(tool);
                if(!BridgeFocus||help)GUI.Label(new Rect(w-258,h-122,240,42),(pad?"RB":"E")+(chinese?" 製造    ":" Craft    ")+pick,centerBodyStyle);
                DrawPanel(new Rect(left,h-124,416,52));
                string[] names=chinese?new[]{"","泥土","砂岩","赤木","青晶"}:new[]{"","Soil","Stone","Wood","Jade"};
                for(byte i=1;i<=4;i++)
                {
                    float x=left+(i-1)*104;
                    if(selected==i)
                    {
                        GUI.color=new Color(.95f,.73f,.27f,.25f);
                        GUI.DrawTexture(new Rect(x,h-122,104,48),Texture2D.whiteTexture);
                        GUI.color=Color.white;
                    }
                    GUI.Label(new Rect(x,h-116,104,34),names[i]+"  "+pack.Count(i),centerBodyStyle);
                }
                if(help)
                {
                    DrawPanel(new Rect(left,h-164,416,38));
                    GUI.Label(new Rect(left,h-160,416,30),(chinese?"格數 ":"Slots ")+pack.Slots+"/8    "+(pack.Grams/1000f).ToString("0.0")+" / 40 kg",centerBodyStyle);
                }
            }
            if(help)
            {
                DrawPanel(new Rect(16,84,310,34));
                GUI.Label(new Rect(26,87,296,28),performance,bodyStyle);
            }
            if(stamina<99.9f)
            {
                DrawPanel(new Rect(18,h-126,164,46));
                GUI.Label(new Rect(28,h-124,147,26),(chinese?"體力 ":"Stamina ")+Mathf.CeilToInt(stamina),bodyStyle);
                GUI.color=new Color(.42f,.93f,.78f);
                GUI.DrawTexture(new Rect(28,h-95,1.44f*stamina,6),Texture2D.whiteTexture);
                GUI.color=Color.white;
            }
            if(help)DrawControls(w, h, chinese, pad, view != 2);
            else if(!BridgeFocus||view==2)
            {
                string hint=pad?(chinese?"按住 RT 挖   LT 放   X 換材料   Y 視角":"Hold RT to Dig   LT Place   X Material   Y View"):
                    (chinese?"按住左鍵挖     右鍵放     滾輪換材料     F1 更多":"Hold left to dig     Right place     Wheel material     F1 more");
                if(!string.IsNullOrEmpty(HandHint))hint=HandHint;
                if(view==2)hint=pad?(chinese?"Y 回到角色":"Y Return"):(chinese?"V 回到角色":"V Return");
                DrawPanel(new Rect(w*.5f-252,h-60,504,40));
                GUI.Label(new Rect(w*.5f-250,h-56,500,32),hint,centerBodyStyle);
            }
            if (view != 2)
            {
                if(Mining>0)
                {
                    GUI.color=PanelBg;GUI.DrawTexture(new Rect(w*.5f-35,h*.5f+20,70,5),Texture2D.whiteTexture);
                    GUI.color=Gold;GUI.DrawTexture(new Rect(w*.5f-34,h*.5f+21,68*Mining,3),Texture2D.whiteTexture);
                }
                GUI.color = Gold;
                GUI.DrawTexture(new Rect(w * 0.5f - 8f, h * 0.5f - 1f, 16f, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(w * 0.5f - 1f, h * 0.5f - 8f, 2f, 16f), Texture2D.whiteTexture);
            }
        }
        finally
        {
            GUI.matrix = prevMatrix;
            GUI.color = prevColor;
        }
    }
    public void EventHint(string value)
    {
        EnsureInit();
        float width=Mathf.Min(540,Screen.width);
        if(BridgeFocus)width=Mathf.Min(380,Screen.width);
        Rect panel=new Rect((Screen.width-width)/2,BridgeFocus?24:Screen.height-216,width,34);
        DrawPanel(panel);GUI.Label(panel,value,centerBodyStyle);
    }
    public void DrawThreat(string line,bool warning,bool exposed,float hurt,float impact,bool won)
    {
        EnsureInit();
        float w=Screen.width,h=Screen.height;
        Color old=GUI.color;
        float width=Mathf.Min(w,won?208:550);
        Rect box=new Rect((w-width)*.5f,won?8:Mathf.Min(122,h*.2f),width,40);
        DrawPanel(box);
        GUI.color=warning?new Color(1,.32f,.12f):exposed?Color.cyan:Gold;
        GUI.DrawTexture(new Rect(box.x,box.y,width,3),Texture2D.whiteTexture);
        GUI.color=Color.white;
        GUI.Label(box,line,centerBodyStyle);
        if(hurt>0||impact>0)
        {
            GUI.color=hurt>0?new Color(1,.13f,.02f,hurt*2):new Color(1,.74f,.25f,impact*2);
            GUI.DrawTexture(new Rect(0,0,w,8),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0,h-8,w,8),Texture2D.whiteTexture);
        }
        GUI.color=old;
    }
    private void EnsureInit()
    {
        if (initialized) return;
        initialized = true;
        font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft JhengHei", "Microsoft YaHei" }, 18);
        titleStyle = MakeStyle(16, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
        bodyStyle = MakeStyle(15, Ink, TextAnchor.MiddleLeft, FontStyle.Normal);
        centerTitleStyle = MakeStyle(22, Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
        centerBodyStyle = MakeStyle(16, Ink, TextAnchor.MiddleCenter, FontStyle.Normal);
    }
    private GUIStyle MakeStyle(int size, Color color, TextAnchor align, FontStyle style)
    {
        GUIStyle s = new GUIStyle(GUI.skin.label) { font = font, fontSize = size, alignment = align, fontStyle = style, wordWrap = false };
        s.normal.textColor = color;
        return s;
    }
    private static void DrawPanel(Rect rect)
    {
        GUI.color = PanelBg;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Gold;
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 2f), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
    private void DrawPausePrompt(float w, float h, bool chinese, bool pad, string notice)
    {
        bool hasNotice = !string.IsNullOrEmpty(notice);
        float bh = hasNotice ? 148f : 120f;
        Rect box = new Rect((w - 520f) * 0.5f, (h - bh) * 0.5f, 520f, bh);
        DrawPanel(box);
        GUI.Label(new Rect(box.x, box.y + 14f, box.width, 32f), chinese ? "霧嶺谷　／　自由建造 C019" : "Mist Vale   /   Sandbox C019", centerTitleStyle);
        string start = pad ? (chinese ? "按 Start 開始與暫停" : "Press Start to Play / Pause") : (chinese ? "點擊畫面開始｜Esc 釋放滑鼠" : "Click to Start | Esc to Release");
        GUI.Label(new Rect(box.x, box.y + 52f, box.width, 26f), start, centerBodyStyle);
        GUI.Label(new Rect(box.x, box.y + 82f, box.width, 24f), chinese ? "WASD 移動　Shift 跑　B 鋪床　R 回家　F1 更多" : "WASD Move   Shift Run   B Bed   R Home   F1 Help", centerBodyStyle);
        if (hasNotice) GUI.Label(new Rect(box.x, box.y + 112f, box.width, 24f), notice, centerBodyStyle);
    }
    private void DrawStatus(bool chinese, int view, int edits, string notice)
    {
        bool hasNotice = !string.IsNullOrEmpty(notice);
        string v = view == 0 ? (chinese ? "第一人稱" : "1st Person") : view == 1 ? (chinese ? "第三人稱" : "3rd Person") : (chinese ? "俯瞰" : "Overview");
        Rect box = new Rect(16f, 16f, 360f, hasNotice ? 62f : 36f);
        DrawPanel(box);
        GUI.Label(new Rect(box.x + 12f, box.y + 6f, box.width - 24f, 24f), (chinese ? "試作｜" : "Trial | ") + v + (chinese ? "｜修改 " : " | Edits ") + edits, titleStyle);
        if (hasNotice) GUI.Label(new Rect(box.x + 12f, box.y + 32f, box.width - 24f, 24f), notice, bodyStyle);
    }
    private void DrawControls(float w, float h, bool chinese, bool pad, bool canEdit)
    {
        Rect box = new Rect((w - 860f) * 0.5f, h - 66f, 860f, 60f);
        DrawPanel(box);
        string line1 = pad
            ? (canEdit ? (chinese ? "雙桿移動轉向  A 跳  Y 視角  Back 回家  按住 RT 挖  LT 放  Start 暫停" : "Sticks Move/Aim  A Jump  Y View  Back Home  Hold RT to Dig  LT Place  Start Pause")
                       : (chinese ? "雙桿移動轉向  A 跳  Y 視角  Back 回家  Start 暫停" : "Sticks Move/Aim  A Jump  Y View  Back Home  Start Pause"))
            : (canEdit ? (chinese ? "WASD 移動  滑鼠瞄準  空白跳  V 視角  R 回家  按住左鍵挖  右鍵放  Esc 釋放" : "WASD Move  Mouse Aim  Space Jump  V View  R Home  Hold LMB to Dig  RMB Place  Esc Release")
                       : (chinese ? "WASD 移動  滑鼠瞄準  空白跳  V 視角  R 回家  Esc 釋放" : "WASD Move  Mouse Aim  Space Jump  V View  R Home  Esc Release"));
        GUI.Label(new Rect(box.x + 10f, box.y + 6f, box.width - 20f, 24f), line1, centerBodyStyle);
        GUI.Label(new Rect(box.x + 10f, box.y + 32f, box.width - 20f, 24f), pad ?
            (chinese?"LB 跑   B 鋪床或收床   X 材質   十字左 復原":"LB Run   B Bed   X Material   D-left Undo"):
            (chinese?"Shift 跑   B 鋪床或收床   滾輪 材質   C 取樣材質   Ctrl+Z 復原   F5 存   F9 讀":
            "Shift Run   B Bed   Wheel Material   C Pick Material   Ctrl+Z Undo   F5 Save   F9 Load"),centerBodyStyle);
    }
}
