using UnityEngine;
using UnityEngine.UI;
using TMPro;


public sealed partial class TicketHUD
{
    bool diner;
    static readonly Color32 Carbon=new(37,43,50,255), Cream=new(255,241,210,255),
        Jade=new(29,103,96,255), Brass=new(241,184,78,255), Alert=new(156,39,49,255);

    static void Block(Rect rect, Color tint)
    {
        var saved=GUI.color;
        GUI.color=tint;
        GUI.DrawTexture(rect,Texture2D.whiteTexture);
        GUI.color=saved;
    }

    GUIStyle type;
    void Print(Rect rect,string words,Color tint,int size=16,TextAnchor align=TextAnchor.MiddleLeft)
    {
        type ??= new GUIStyle(GUI.skin.label) { fontStyle=FontStyle.Bold,wordWrap=false,
            padding=new RectOffset(),clipping=TextClipping.Clip };
        if(bistro) type.font=bistro;
        type.alignment=align;
        type.normal.textColor=tint;
        type.fontSize=size;
        var label=new GUIContent(words);
        while(type.fontSize>11 && type.CalcSize(label).x>rect.width)type.fontSize--;
        GUI.Label(rect,label,type);
    }

    void PaintButton(Rect r,string label,bool over,bool down)
    {
        bool warning=label=="Clear posting"||label=="Out of stock";
        var bg=!GUI.enabled ? new Color32(68,75,80,255) : over ? Brass : warning?Alert:Jade;
        Block(r,bg);
        if(down)Block(new Rect(r.x,r.y,r.width,3),Carbon);
        Print(new Rect(r.x+5,r.y,r.width-10,r.height),label,
            over?Carbon:GUI.enabled?Cream:new Color32(195,199,197,255),15,TextAnchor.MiddleCenter);
    }

    // Fixed vector signatures follow the rim and portion layout of the plated meshes.
    static void DishMark(string name,float x,float y,float size)
    {
        if(string.IsNullOrEmpty(name))return;
        var old=GUI.matrix;
        GUI.matrix=old*Matrix4x4.TRS(new Vector3(x,y,0),Quaternion.identity,Vector3.one*(size/32));
        void Stroke(float cx,float cy,float w,float h,float degrees,Color tint)
        {
            var basis=GUI.matrix;
            GUI.matrix=basis*Matrix4x4.TRS(new Vector3(cx,cy,0),Quaternion.Euler(0,0,degrees),Vector3.one)
                *Matrix4x4.Translate(new Vector3(-cx,-cy,0));
            Block(new Rect(cx-w/2,cy-h/2,w,h),tint);
            GUI.matrix=basis;
        }
        Block(new Rect(1,6,30,20),Jade);
        Block(new Rect(6,1,20,30),Jade);
        Block(new Rect(3,3,26,26),Jade);
        Block(new Rect(3,8,26,16),Cream);
        Block(new Rect(8,3,16,26),Cream);
        Block(new Rect(5,5,22,22),Cream);
        if(name.Contains("Lumpia"))
        {
            for(int j=-1;j<=1;j+=2)
            {
                Stroke(15+j*1.6f,15+j*3.3f,18,5,-26,Carbon);
                Stroke(15+j*1.6f,15+j*3.3f,15,3,-26,Brass);
            }
            Block(new Rect(21,21,5,5),Alert);
        }
        else if(name.Contains("Tapa"))
        {
            for(int i=-2;i<=2;i++)Stroke(12,16+4*i,10,2.5f,13*i,Carbon);
            Stroke(22,16,7,13,0,new Color32(214,185,139,255));
            Stroke(22,16,5,10,0,Color.white);
        }
        else if(name.Contains("Tocino"))
        {
            for(int j=-1;j<=1;j++)
            {
                Stroke(16+j*6,16,6,16,23,Carbon);
                Stroke(16+j*6,16,4,13,23,new Color32(204,77,45,255));
            }
        }
        GUI.matrix=old;
    }

    void SlipCard(Customer c,PlayerRole role,int y,bool chosen)
    {
        bool waiter=role==PlayerRole.Blind,chef=role==PlayerRole.Deaf;
        string dish=waiter?c.WaiterRequest:c.Posted.ToString();
        string seat=c.assignedTable ? c.assignedTable.name.Replace("DiningTable_","T"):"Seating";
        bool repeat=waiter&&c.RepeatRequested;
        bool urgent=repeat||c.Priority||(!waiter && c.Reply==Customer.KitchenReply.Out);
        string status=waiter?(repeat?"REPEAT":c.Relayed.Length>0?"SENT":"PRIVATE"):
            c.Reply==Customer.KitchenReply.Out?"OUT OF STOCK":c.Reply==Customer.KitchenReply.Next?"NEXT":
            !chef&&c.Relayed.Length>0?"Call   "+c.Relayed:"";
        if (!waiter && c.Reply == Customer.KitchenReply.Late) status = "LATE";
        if (c.ChoiceOpen && role == PlayerRole.Mute)
        {
            status = $"Tab   Switch? {c.ChoiceSeconds}s";
            urgent = true;
        }
        else if (c.ChoiceOpen && chef && status == "") status = "Switch pending";
        else if (c.TipEligible && status == "") status = "+$20 on service";
        Block(new Rect(0,y,540,40),Cream);
        Block(new Rect(0,y,70,40),chosen?Brass:Carbon);
        Print(new Rect(7,y,60,40),(chosen?"> ":"")+"#"+c.Ticket,chosen?Carbon:Cream,19);
        DishMark(dish,80,y+4,32);
        string label=string.IsNullOrEmpty(dish)?(waiter?"Listening...":"Awaiting post"):dish;
        Print(new Rect(124,y,153,40),(c.RequestVersion>1?"Changed   ":"")+label,Carbon,18);
        Print(new Rect(280,y,78,40),seat,Carbon);
        Print(new Rect(350,y,156,40),status,urgent?Alert:Jade,15,TextAnchor.MiddleRight);
        if(c.Priority)
        {
            Block(new Rect(514,y,26,40),Alert);
            Print(new Rect(514,y,26,40),"!",Cream,19,TextAnchor.MiddleCenter);
        }
    }

    Hob[] hobs;
    Font bistro;
    bool quietMotion;
    int lastBoardState=-1;
    void PrepareDiner()
    {
        diner=gameObject.scene.name=="Level1";
        if(!diner||Application.isBatchMode)return;
        hobs=FindObjectsByType<Hob>(FindObjectsSortMode.None);
        var board=FindFirstObjectByType<GameHUD>();
        if(board && board.scoreText && board.scoreText.font)bistro=board.scoreText.font.sourceFontFile;
        quietMotion=PlayerPrefs.GetInt("Diner.StillCues",0)==1;
    }

    void BoardStyle()
    {
        int state=PauseMenuUI.IsPaused?1:ManagerMonitorUI.BlocksWorld?
            (ManagerMonitorUI.Instance.FloorView?3:2):0;
        if(state==lastBoardState)return;
        lastBoardState=state;
        foreach(var image in FindObjectsByType<Image>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(image.gameObject.scene!=gameObject.scene)continue;
            string n=image.name;
            bool button=image.GetComponent<Button>();
            bool title=n=="PartitionSection"||n=="TitleBanner"||n=="HeaderBanner"||n=="HeaderStrip"||n=="PullUpHandle";
            bool card=n.StartsWith("TableCard_")||n.StartsWith("GuideItem_")||n.StartsWith("DishCard_")||
                n=="OrderWindowCard"||n=="ServingWindowCard"||n=="DialogBoard"||n=="ChefSignalGuideUI"||
                n=="TimerBoard"||n=="ScoreBoard"||n=="WoodenBoard"||n=="MonitorPanel";
            if(!(button||card||title) || n.StartsWith("Element_"))continue;
            image.sprite=null;
            image.type=Image.Type.Simple;
            image.color=title?Carbon:button?(n=="LeaveButton"||n=="ClearButton"?Alert:Jade):n=="MonitorPanel"?Carbon:Cream;
            if(n=="TimerBoard"||n=="ScoreBoard"||n=="ChefSignalGuideUI"||n=="DialogBoard")
            {
                if(!image.transform.Find("Enamel trim"))
                {
                    var edge=new GameObject("Enamel trim",typeof(RectTransform),typeof(Image));
                    var stripe=edge.GetComponent<Image>();
                    stripe.raycastTarget=false;
                    stripe.color=n=="TimerBoard"?Brass:Jade;
                    var rt=stripe.rectTransform;
                    rt.SetParent(image.transform,false);
                    rt.anchorMin=new Vector2(0,1);
                    rt.anchorMax=new Vector2(1,1);
                    rt.pivot=new Vector2(.5f,1);
                    rt.anchoredPosition=Vector2.zero;
                    rt.sizeDelta=new Vector2(0,6);
                }
            }
            foreach(var t in image.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if(t.GetComponentInParent<Image>()!=image)continue;
                t.color=button||title||n=="MonitorPanel"?Cream:Carbon;
            }
        }
    }

    void StationFlags()
    {
        if(hobs==null || Event.current.type!=EventType.Repaint)return;
        var camera=Camera.main;
        if(!camera)return;
        var old=GUI.matrix;
        float scale=Mathf.Clamp(Screen.width/1440f,.68f,1.5f);
        GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
        foreach(var hob in hobs)
        {
            if(!hob || !hob.Object || !hob.Object.IsValid || !hob.currentItem)continue;
            var pt=camera.WorldToScreenPoint(hob.transform.position+Vector3.up*1.78f);
            if(pt.z<0)continue;
            float x=pt.x/scale,y=(Screen.height-pt.y)/scale;
            // Separate neighboring flags at the current zoom. Keep the stem on the hob.
            float stem=x;
            foreach(var other in hobs)
            {
                if(!other || other==hob || !other.Object || !other.Object.IsValid || !other.currentItem)continue;
                var peer=camera.WorldToScreenPoint(other.transform.position+Vector3.up*1.78f);
                float gap=(pt.x-peer.x)/scale;
                if(Mathf.Abs(gap)<72 && Mathf.Abs(pt.y-peer.y)<24*scale)
                    x=stem+Mathf.Sign(gap)*(72-Mathf.Abs(gap))*.5f;
            }
            bool hot=hob.Ready && hob.SecondsLeft<=2;
            bool ash=!hob.Heating && !hob.Ready;
            float pulse=quietMotion?0:Mathf.Sin(Time.time*(hot?9:4));
            var back=hot||ash?Alert:hob.Heating?Carbon:Jade;
            string word=ash?"BURNT":hot?"BURN":hob.Heating?"HEAT":"READY";
            Block(new Rect(x-34,y-23,68,22),back);
            if(hob.Heating)
            {
                for(int i=0;i<3;i++)Block(new Rect(x-29+i*4,y-12-i%2*3-pulse,2,7+i%2*3),Brass);
            }
            else if(hot||ash)
                Print(new Rect(x-32,y-24,15,22),"!",Cream,18,TextAnchor.MiddleCenter);
            else
            {
                var basis=GUI.matrix;
                GUI.matrix=basis*Matrix4x4.TRS(new Vector3(x-24,y-12,0),Quaternion.Euler(0,0,45),Vector3.one)
                    *Matrix4x4.Translate(new Vector3(24-x,12-y,0));
                Block(new Rect(x-28,y-16,8,8),Cream);
                GUI.matrix=basis;
            }
            Print(new Rect(x-16,y-23,48,22),word,Cream,12,TextAnchor.MiddleCenter);
            Block(new Rect(stem-2,y-1,4,hot?7+2*pulse:5),back);
        }
        GUI.matrix=old;
    }

    void StillOption()
    {
        float w=Mathf.Min(230,Screen.width*.27f);
        if(ActionButton(new Rect(18,Screen.height*.67f,w,40),quietMotion?"Station motion   /   Off":"Station motion   /   On"))
        {
            quietMotion=!quietMotion;
            PlayerPrefs.SetInt("Diner.StillCues",quietMotion?1:0);
        }
    }
}
