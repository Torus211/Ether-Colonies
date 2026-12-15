using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace SkyIslands
{
    /// <summary>Scene controller and pixel board. Contextual panels are split into SkyPanels.</summary>
    public partial class SkyGame : MonoBehaviour
    {
        GameModel game;
        PixelFont font;
        Texture2D backdrop;Texture2D[] terrain,icons;readonly Dictionary<int,Texture2D> buildings=new Dictionary<int,Texture2D>();
        static readonly Color Ink=ColorOf("101321"),PanelColor=ColorOf("1c2032"),Border=ColorOf("414354"),Cream=ColorOf("efe0bd"),Muted=ColorOf("a6a2b5"),Gold=ColorOf("e8bd75");
        static readonly Color[] Teams={ColorOf("6ee5df"),ColorOf("ff9b79"),ColorOf("f8cc6d"),ColorOf("c19af4")};
        static readonly string[] ShortNames={"МАЯК","ЗАКАТ","ЯНТАРЬ","СИРЕНЬ"};
        bool menu=true,setupMenu,rules,table,handoff,audioOn=true,tutorial,demo;
        int seatCount=3,tab,buildMode,selected=-1,lastActor=-1,rulePage,tradePartner=1,tradeReply=-1;
        bool[] bots={false,true,true,true};
        int[] offer=new int[5],request=new int[5],discard=new int[5];
        int give,take=1;
        Vector2 pointer;float botAt,rollingUntil;
        AudioSource audioSource;AudioClip clickSound;
        const float W=1600,H=1000,U=36f;
        static Color ColorOf(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var c);return c;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap(){if(FindAnyObjectByType<SkyGame>()==null)new GameObject("Ether Board").AddComponent<SkyGame>();}
        void Awake()
        {
            Application.targetFrameRate=60;font=new PixelFont();backdrop=Resources.Load<Texture2D>("Art/abyss-background");
            terrain=Enumerable.Range(0,6).Select(PixelArt.TerrainHex).ToArray();icons=Enumerable.Range(0,5).Select(PixelArt.ResourceIcon).ToArray();
            for(int p=0;p<4;p++)for(int level=1;level<=2;level++)buildings[p*3+level]=PixelArt.Building(p,level,0);
            foreach(var camera in FindObjectsByType<Camera>())Destroy(camera.gameObject);
            var cam=new GameObject("Pixel board camera").AddComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Ink;cam.gameObject.AddComponent<AudioListener>();
            audioSource=gameObject.AddComponent<AudioSource>();audioSource.volume=.09f;
            float[] wave=new float[3200];for(int n=0;n<wave.Length;n++){float t=n/22050f;wave[n]=Mathf.Sin(t*4146)*Mathf.Exp(-t*30);}
            clickSound=AudioClip.Create("wood and bell",wave.Length,1,22050,false);clickSound.SetData(wave,0);
            game=GameModel.New(41,new[]{false,true,true});Watch();
            var args=Environment.GetCommandLineArgs();int capture=Array.IndexOf(args,"--capture-demo");if(capture>=0&&capture+1<args.Length)StartCoroutine(CaptureDemo(args[capture+1]));
        }
        void Watch(){game.Changed+=()=>{if(audioOn&&!demo)audioSource.PlayOneShot(clickSound);};lastActor=game.Actor;}
        void Update()
        {
            if(menu||rules||table||handoff||tradeReply>=0)return;
            if(rollingUntil>0){if(Time.time>=rollingUntil){rollingUntil=0;Act(()=>game.RollDice());}return;}
            if(game.winner>=0)return;
            if((demo||game.players[game.Actor].bot)&&Time.time>botAt){int before=game.turn;game.BotStep();AfterAction();botAt=Time.time+(demo?.22f:.45f);if(game.turn!=before)tab=buildMode=0;}
        }
        void AfterAction()
        {
            if(game.Actor!=lastActor)
            {
                if(!demo&&!game.players[game.Actor].bot&&game.players.Count(p=>!p.bot)>1)handoff=true;
                lastActor=game.Actor;discard=new int[5];offer=new int[5];request=new int[5];tradePartner=(game.current+1)%game.players.Length;selected=-1;buildMode=0;
            }
            try{if(!demo)GameSave.Write(game);}catch(Exception e){game.message="Не удалось сохранить: "+e.Message;}
        }
        void Act(Func<bool> action){if(action())AfterAction();}
        void Begin(bool training=false,bool exhibition=false)
        {
            bool[] seats=bots.Take(seatCount).ToArray();if(training){seatCount=3;seats=new[]{false,true,true};}
            game=GameModel.New(Environment.TickCount,seats);Watch();menu=setupMenu=rules=table=false;tutorial=training;demo=exhibition;tab=buildMode=0;selected=-1;tradeReply=-1;rollingUntil=0;tradePartner=(game.current+1)%game.players.Length;
            handoff=!demo&&!game.players[game.current].bot&&game.players.Count(p=>!p.bot)>1;botAt=Time.time+.6f;AfterAction();
        }
        void LoadGame()
        {
            try{game=GameSave.Read();Watch();menu=setupMenu=false;demo=false;tab=buildMode=0;tradeReply=-1;rollingUntil=0;tradePartner=(game.current+1)%game.players.Length;handoff=game.players.Count(p=>!p.bot)>1&&!game.players[game.Actor].bot;botAt=Time.time+.8f;}
            catch(Exception e){menuMessage="Ошибка загрузки: "+e.Message;}
        }
        string menuMessage="";
        void Box(Rect r,Color c){var old=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        void Box(float x,float y,float w,float h,Color c)=>Box(new Rect(x,y,w,h),c);
        void Panel(float x,float y,float w,float h){Box(x,y,w,h,Border);Box(x+2,y+2,w-4,h-4,PanelColor);Box(x+12,y,30,2,Gold);}
        void Text(float x,float y,float w,float h,string value,int size=16,Color? c=null,bool center=false,bool wrap=true)=>font.Draw(new Rect(x,y,w,h),value,size,c??Cream,center?TextAnchor.MiddleCenter:TextAnchor.UpperLeft,wrap);
        bool Button(float x,float y,float w,float h,string label,bool enabled=true,Color? color=null)
        {
            var rect=new Rect(x,y,w,h);bool over=rect.Contains(pointer);Color fill=color??ColorOf("324259");if(!enabled)fill=Color.Lerp(Ink,fill,.35f);else if(over)fill=Color.Lerp(fill,Cream,.14f);
            Box(x,y+3,w,h,Ink);Box(rect,enabled?Border:Ink);Box(x+2,y+2,w-4,h-4,fill);Box(x+3,y+3,w-6,2,new Color(1,1,1,.1f));Text(x+8,y+3,w-16,h-6,label,16,enabled?Cream:Muted,true,false);
            if(enabled&&over&&Event.current.type==EventType.MouseDown&&Event.current.button==0){Event.current.Use();return true;}return false;
        }
        void Stroke(Vector2 a,Vector2 b,Color c,float width)
        {
            int steps=Mathf.CeilToInt(Vector2.Distance(a,b)/3);for(int n=0;n<=steps;n++){var p=Vector2.Lerp(a,b,n/(float)Math.Max(1,steps));Box(Mathf.Round(p.x),Mathf.Round(p.y),width,width,c);}
        }
        Vector2 Point(Junction v)=>new Vector2(594+v.x*U*1.7320508f,520+v.y*U);
        Vector2 HexCenter(HexTile h)=>new Vector2(594+(2*h.q+h.r)*U*1.7320508f,520+3*h.r*U);
        static float SegmentDistance(Vector2 p,Vector2 a,Vector2 b){var d=b-a;float t=Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude);return Vector2.Distance(p,a+t*d);}
        void Icon(float x,float y,int r,float size=22){GUI.DrawTexture(new Rect(x,y,size,size),icons[r]);}
        void Cost(float x,float y,int[] cost){for(int r=0;r<5;r++)if(cost[r]>0){Icon(x,y,r,20);Text(x+25,y+2,24,20,cost[r].ToString());x+=49;}}
        bool HumanActive=>!menu&&!rules&&!table&&!handoff&&tradeReply<0&&game.winner<0&&!game.players[game.Actor].bot&&!demo&&rollingUntil==0;
        void OnGUI()
        {
            float scale=Mathf.Min(Screen.width/W,Screen.height/H);Vector2 offset=new Vector2((Screen.width-W*scale)*.5f,(Screen.height-H*scale)*.5f);pointer=(Event.current.mousePosition-offset)/scale;
            GUI.matrix=Matrix4x4.TRS(new Vector3(offset.x,offset.y,0),Quaternion.identity,new Vector3(scale,scale,1));
            if(Event.current.type==EventType.KeyDown)Key(Event.current);
            Box(0,0,W,H,Ink);if(backdrop){var old=GUI.color;GUI.color=new Color(.45f,.47f,.63f,1);GUI.DrawTexture(new Rect(0,0,W,H),backdrop,ScaleMode.ScaleAndCrop);GUI.color=old;}
            if(menu){DrawMenu();if(rules)DrawRules();return;}
            if(handoff){DrawHandoff();return;}
            if(tradeReply>=0){DrawTradeReply();return;}
            DrawHeader();DrawBoard();DrawHand();DrawSidebar();
            if(rules)DrawRules();if(table)DrawTable();if(game.winner>=0)DrawWin();
        }
        void Key(Event e)
        {
            if(e.keyCode==KeyCode.Escape){if(rules)rules=false;else if(table)table=false;else if(tradeReply>=0)tradeReply=-1;else if(buildMode!=0)buildMode=0;else if(setupMenu)setupMenu=false;else menu=!menu;e.Use();return;}
            if(e.keyCode==KeyCode.F1){rules=!rules;e.Use();return;}
            if(menu){if(e.keyCode==KeyCode.T)Begin(true);else if(e.keyCode==KeyCode.N)setupMenu=true;else if(e.keyCode==KeyCode.D)Begin(false,true);else return;e.Use();return;}
            if(handoff&&e.keyCode==KeyCode.Return){handoff=false;e.Use();return;}
            if(!HumanActive)return;
            if(e.keyCode==KeyCode.Space&&game.phase==Phase.Roll)rollingUntil=Time.time+.55f;
            else if(e.keyCode==KeyCode.E)Act(()=>game.EndTurn());
            else if(e.keyCode==KeyCode.R){tab=0;buildMode=1;}
            else if(e.keyCode==KeyCode.S){tab=0;buildMode=2;}
            else if(e.keyCode==KeyCode.U){tab=0;buildMode=3;}
            else if(e.keyCode==KeyCode.Tab)tab=(tab+1)%3;
            else return;e.Use();
        }
        void DrawHeader()
        {
            Panel(20,20,1560,92);Text(42,37,350,30,"ЭФИР / КОЛОНИИ",24);Text(42,78,350,22,"РАУНД "+game.round+" · ЦЕЛЬ 10 ОЧКОВ",16,Muted);
            for(int p=0;p<game.players.Length;p++)
            {
                float x=420+p*236;Box(x,34,224,64,p==game.current?ColorOf("334755"):Ink);Box(x,34,4,64,Teams[p]);
                Text(x+13,43,145,22,ShortNames[p],16,Teams[p]);Text(x+176,42,38,24,game.VisibleScore(p).ToString(),24);
                Text(x+13,73,202,19,(p==game.current?"ХОД":"")+(p==game.current?" · ":"")+(game.players[p].bot?"ИИ":"ВЫ")+" · "+game.Hand(p)+" КАРТ",12,Muted);
            }
            if(Button(1390,35,76,58,"F1"))rules=true;if(Button(1478,35,84,58,"МЕНЮ"))menu=true;
        }
        void DrawBoard()
        {
            string hint=PhaseHint();Panel(20,130,1156,62);Text(38,145,1118,40,hint,16);
            foreach(var h in game.hexes)
            {
                Vector2 p=HexCenter(h);GUI.DrawTexture(new Rect(p.x-U*1.7320508f,p.y-U*2,U*3.4641016f,U*4),terrain[h.resource]);
                if(h.id!=game.robber&&h.number>0)
                {
                    bool producing=game.die1+game.die2==h.number&&game.phase==Phase.Main;
                    Box(p.x-25,p.y-22,50,48,producing?Gold:Ink);Box(p.x-22,p.y-19,44,42,ColorOf("e7d9b6"));
                    Text(p.x-21,p.y-17,42,28,h.number.ToString(),24,h.number==6||h.number==8?ColorOf("9e374e"):Ink,true);
                    int dots=BotPolicy.Pips(h.number);for(int d=0;d<dots;d++)Box(p.x-dots*3+d*6,p.y+15,3,3,Ink);
                }
                if(h.id==game.robber)
                {Box(p.x-10,p.y-27,20,19,Ink);Box(p.x-16,p.y-10,32,34,Ink);Box(p.x-12,p.y-6,24,25,ColorOf("674d84"));Box(p.x-6,p.y-20,12,4,Gold);Text(p.x-40,p.y+28,80,20,"БЛОК",12,Cream,true);}
                if(HumanActive&&game.phase==Phase.Robber&&h.id!=game.robber&&Vector2.Distance(pointer,p)<U*1.45f)
                {Text(p.x-60,p.y+35,120,22,"СЮДА",16,Gold,true);if(Click()){Act(()=>game.MoveRobber(h.id));}}
            }
            foreach(var port in game.roads.Where(e=>game.vertices[e.a].port!=-2&&game.vertices[e.a].port==game.vertices[e.b].port&&game.hexes.Count(h=>h.corners.Contains(e.a)&&h.corners.Contains(e.b))==1))
            {
                Vector2 mid=(Point(game.vertices[port.a])+Point(game.vertices[port.b]))*.5f;Vector2 pos=mid+(mid-new Vector2(594,520)).normalized*38;
                Stroke(mid,pos,Muted,2);Box(pos.x-31,pos.y-17,62,34,Ink);int type=game.vertices[port.a].port;
                if(type<0)Text(pos.x-25,pos.y-12,50,25,"3:1",16,Cream,true);else{Icon(pos.x-25,pos.y-10,type,20);Text(pos.x,pos.y-9,30,24,"2:1",12);}
            }
            bool roadMode=game.phase==Phase.SetupRoad||game.phase==Phase.FreeRoads||game.phase==Phase.Main&&buildMode==1;
            foreach(var e in game.roads)
            {
                var a=Point(game.vertices[e.a]);var b=Point(game.vertices[e.b]);
                if(e.owner>=0){Stroke(a,b,Ink,11);Stroke(a+Vector2.one*2,b+Vector2.one*2,Teams[e.owner],6);}
                else if(HumanActive&&roadMode&&game.CanRoad(e.id))
                {
                    bool over=SegmentDistance(pointer,a,b)<13;Stroke(a,b,over?Gold:new Color(.64f,.67f,.66f,.6f),over?7:3);
                    if(over&&Click())Act(()=>game.BuildRoad(e.id));
                }
            }
            foreach(var v in game.vertices)
            {
                Vector2 p=Point(v);bool legal=game.phase==Phase.SetupSettlement||game.phase==Phase.Main&&buildMode==2?game.CanSettle(v.id):game.phase==Phase.Main&&buildMode==3&&game.CanCity(v.id);
                if(v.owner>=0){float size=v.level==2?53:46;GUI.DrawTexture(new Rect(p.x-size*.5f,p.y-size*.76f,size,size),buildings[v.owner*3+v.level]);}
                else{Box(p.x-3,p.y-3,6,6,Ink);}
                if(legal&&HumanActive)
                {
                    bool over=Vector2.Distance(pointer,p)<20;Box(p.x-8,p.y-8,16,16,over?Gold:Teams[game.current]);Box(p.x-4,p.y-4,8,8,Ink);
                    if(over&&Click()){selected=v.id;if(buildMode==3&&game.phase==Phase.Main)Act(()=>game.Upgrade(v.id));else Act(()=>game.Settle(v.id));}
                }
                else if(HumanActive&&Vector2.Distance(pointer,p)<18&&Click()){selected=v.id;}
            }
            Text(30,840,1140,24,"УГЛЫ — ПОСЕЛЕНИЯ · РЁБРА — ДОРОГИ · ЧИСЛА — СУММА ДВУХ КУБИКОВ",16,Muted,true);
        }
        bool Click(){if(Event.current.type!=EventType.MouseDown||Event.current.button!=0)return false;Event.current.Use();return true;}
        void DrawHand()
        {
            Panel(20,879,1156,102);int p=game.Actor;
            if(demo||game.players[p].bot){Text(44,902,1100,56,"КОМПЬЮТЕР ОБДУМЫВАЕТ ХОД...",24,Muted,true);return;}
            Text(40,889,1100,20,"ВАША РУКА / "+ShortNames[p]+"    ·    ОЧКИ С УЧЁТОМ СКРЫТЫХ КАРТ: "+game.Score(p),16,Teams[p]);
            for(int r=0;r<5;r++){float x=42+r*218;Icon(x,930,r,30);Text(x+43,927,50,32,game.players[p].stock[r].ToString(),24);Text(x+96,934,116,24,GameModel.Resources[r],16,Muted);}
        }
        void Dice(float x,float y,int value)
        {
            Box(x,y,48,48,Border);Box(x+3,y+3,42,42,Cream);int[,] pts={{11,11},{31,31},{11,31},{31,11},{11,21},{31,21},{21,21}};
            int[] indices=value==1?new[]{6}:value==2?new[]{0,1}:value==3?new[]{0,1,6}:value==4?new[]{0,1,2,3}:value==5?new[]{0,1,2,3,6}:new[]{0,1,2,3,4,5};
            foreach(int n in indices)Box(x+pts[n,0],y+pts[n,1],6,6,Ink);
        }
        string PhaseHint()
        {
            switch(game.phase)
            {
                case Phase.SetupSettlement:return "РАССТАНОВКА "+(game.setupIndex+1)+"/"+game.setupOrder.Length+": выберите подсвеченный угол. Между поселениями — минимум два ребра.";
                case Phase.SetupRoad:return "РАССТАНОВКА: выберите ребро рядом с вашим новым поселением. Стартовая дорога бесплатна.";
                case Phase.Roll:return "Бросьте два кубика. До броска можно разыграть одну карту развития из прошлого хода.";
                case Phase.Discard:return ShortNames[game.Actor]+": карт больше семи. Выберите ровно "+game.discardDue[game.Actor]+" для сброса.";
                case Phase.Robber:return "Переместите разбойника: нажмите другой участок. Он остановит добычу на этом участке.";
                case Phase.Steal:return "Выберите соперника рядом с разбойником. Вы получите одну случайную карту из его руки.";
                case Phase.FreeRoads:return "СТРОИТЕЛЬСТВО ДОРОГ: выберите подсвеченные рёбра. Бесплатных дорог осталось: "+game.freeRoads;
                case Phase.Plenty:return "ИЗОБРЕТЕНИЕ: возьмите из банка ещё "+game.plentyLeft+" карты любого доступного ресурса.";
                case Phase.Monopoly:return "МОНОПОЛИЯ: выберите ресурс. Все соперники отдадут вам карты этого типа.";
                default:return buildMode==1?"ДОРОГА: выберите подсвеченное ребро. ESC — отменить выбор.":buildMode==2?"ПОСЕЛЕНИЕ: выберите подсвеченный угол вашей сети. ESC — отменить выбор.":buildMode==3?"ГОРОД: выберите своё подсвеченное поселение. ESC — отменить выбор.":"Стройте, торгуйте и разыгрывайте карты в любом порядке. Лимита действий нет. Победа — 10 очков в свой ход.";
            }
        }
        IEnumerator CaptureDemo(string directory)
        {
            Directory.CreateDirectory(directory);Screen.SetResolution(1280,800,FullScreenMode.Windowed);yield return null;seatCount=4;Begin(false,true);Time.captureFramerate=12;
            for(int n=0;n<480;n++){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Path.Combine(directory,"frame-"+n.ToString("D4")+".png"));}
            Time.captureFramerate=0;File.WriteAllText(Path.Combine(directory,"game.json"),JsonUtility.ToJson(game,true));Application.Quit();
        }
        void OnDestroy(){font?.Dispose();foreach(var t in terrain)Destroy(t);foreach(var t in icons)Destroy(t);foreach(var t in buildings.Values)Destroy(t);if(clickSound)Destroy(clickSound);}
    }
}
