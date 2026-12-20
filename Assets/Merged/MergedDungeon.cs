using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

// Physics and the weapon stay at z=0. All strata share one moving depth origin.
[DefaultExecutionOrder(100)]
public sealed partial class MergedDungeon : MonoBehaviour
{
    [Header("보스 테스트")]
    [InspectorName("보스방에서 시작")]
    [Tooltip("Play 시 10층 둥지에서 러시 없이 시작합니다. 결과 화면에서 Enter / A로 재도전합니다. 금화는 저장하지 않습니다.")]
    public bool startInBossRoom;
    bool bossTest;
    [Header("보스 패턴")]
    [InspectorName("턱 돌진")] public NestBeast.BiteSettings bite=new();
    [InspectorName("되돌아 돌진 (격노)")] public NestBeast.BiteSettings returnBite=new(){windup=.68f,recovery=.85f};
    [InspectorName("가시 연사")] public NestBeast.VolleySettings volley=new(){windup=.55f,damage=1};
    [InspectorName("양팔 휩쓸기")] public NestBeast.SweepSettings sweep=new(){windup=1.05f};
    [Header("던전")]
    public SpriteRenderer course;
    public Texture2D titleLogo;
    public ArenaStation bench {get;private set;}
    ArenaStation lift;
    public Shader ripple;
    public Transform shop;
    const int Goal=10, FinalPlane=12;
    static readonly Vector2 Abyss=new(-52,-44);
    // 10 and 11 are physical landings only. The tutorial keeps layer slot 11.
    static int PlaneOf(int layer)=>layer switch {10=>12,11=>1,12=>10,13=>11,_=>layer};
    static int LayerOf(int plane)=>plane switch {10=>12,11=>13,12=>10,_=>plane};
    static Vector2 ShaftOrigin(int plane)=>plane>=9?Abyss:Wells[(plane-1)/3];
    int departure;
    bool OnShelf=>floor==9 && depth>=10*Height && !falling;
    ArenaBall nestBoss;
    public bool PostGround(Vector2 p)=>Ground(p) && Fits(p);
    void WakeNest()
    {
        if(nestBoss || !InNest || rushWave<=Rush.Length || Run.Finished)return;
        nestBoss=arena.Targets[0];
        var point=new Vector2(56,0);
        nestBoss.transform.position=point;
        nestBoss.SpawnAt(point,true);
        Hint("굴을 찢는 어미");
    }
    bool InNest=>floor==Goal && new Vector2((Pos.x-56)/18,Pos.y/15).sqrMagnitude<=1;
    const float Height=32, Radius=11;
    const string SaveKey="MergedDungeon.Gold";
    static readonly Vector2 Practice=new(-5,3), Entry=new(5,3);
    Vector2 Store=>shop.position;
    static readonly Vector2[] Wells={new(-52,0),new(52,0),new(-52,0)};
    RopeArena arena;
    ArenaHud hud;
    ArenaLoot loot;
    Expedition Run=>arena.Run;
    Vector2 Pos=>arena.player.position;
    int floor,target,coins,landings;
    bool training,falling,finished;
    float depth,speed,elapsed,ended;
    Vector2 hole;
    string message="";
    float until;
    public string Location=>training?"연습 동굴":floor==0?"지상  ·  광산 입구":floor==Goal?FinalRoom:$"지하 {floor}층   /   10층";
    public int CurrentFloor=>floor;
    public bool InShaft=>falling;
    public event System.Action<int> FloorEntered;
    public void BossDefeated(){if(floor==Goal && !finished) Run.DefeatBoss();}
    void Start()
    {
        arena=GetComponent<RopeArena>();
        hud=GetComponent<ArenaHud>();
        loot=GetComponent<ArenaLoot>();
        coins=PlayerPrefs.GetInt(SaveKey,0);
        Build();
        BuildStartGuides();
        BuildAbyss();
        Surface();
        if(!bossTest && titleLogo && course)
        {
            showingTitle=true;
            Controls(false);
        }
    }
    void Controls(bool on)
    {
        if(!on)arena.StopForFall();
        arena.enabled=on;
        hud.enabled=on || (falling && !finished);
        arena.club.gameObject.SetActive(on);
        arena.pillars.gameObject.SetActive(on);
        arena.player.simulated=on;
    }
    void Surface()
    {
        ReleaseScreen();
        training=finished=falling=false;
        nestBoss=null;
        rushWave=0; rushAt=0; restTaken=false;stillUntil=nextBreath=0;bottomTime=-10;
        depth=until=0;
        remainsCount=0;
        floor=target=landings=0;
        arena.RestartRun();
        ResetStartGuides();
        loot.ClearCards();
        bossTest=startInBossRoom;
        Run.BeginDungeon(Goal,bossTest);
        elapsed=speed=0;
        if(bossTest)
        {
            floor=Goal;
            target=departure=FinalPlane;
            depth=Height*FinalPlane;
            rushWave=Rush.Length+1;
            restTaken=true;
        }
        Place(bossTest?new Vector2(49,0):new Vector2(0,-1));
        Controls(true);
        Enter();
        if(bossTest)WakeNest();
    }
    void Place(Vector2 p)
    {
        arena.player.transform.position=p;
        arena.player.position=p;
    }
    void Enter()
    {
        ResetRooms();
        ClearSurvey();
        reading=null;
        loot.ResetDrops();
        shop.gameObject.SetActive(floor==0 && !training);
        bench=null;
        for(int index=0;index<workbenches.Length;index++)
        {
            var station=workbenches[index];
            bool here=!training && floor==4+3*index;
            station.gameObject.SetActive(here);
            if(!here)continue;
            bench=station;
            var accessory=index switch {0=>Expedition.Item.Byproduct,1=>Expedition.Item.Spine,_=>Expedition.Item.Mushroom};
            loot.Drop((Vector2)station.transform.position+Vector2.down*2,accessory);
        }
        var layout=postLayouts[training?11:floor];
        int i=0;
        foreach(Transform post in arena.pillars)
        {
            bool placed=i<layout.childCount;
            post.gameObject.SetActive(placed);
            if(placed)
            {
                Vector2 p=layout.GetChild(i).position;
                post.position=new Vector3(p.x,p.y,-postHeight*.5f);
            }
            i++;
        }
        Refresh();
        Follow();
        PlaceLift();
        PlaceBatteryChest();
        PlaceRemains();
        if(!training && floor>0 && floor<Goal)PlacePacks();
        Survey();
        if(!training)FloorEntered?.Invoke(floor);
    }
    void Hint(string s){message=s;until=Time.time+2.5f;}
    void Save(){PlayerPrefs.SetInt(SaveKey,coins);PlayerPrefs.Save();}
    void Buy(int item)
    {
        int cost=item==3?15:5;
        if(coins<cost){Hint("금화가 부족합니다");return;}
        if(item==2)Run.StorePotion();
        else if(!Run.BuyRod(item==1?Expedition.Quick.Wood:Expedition.Quick.Iron))
        {Hint("이미 보유한 막대입니다");return;}
        coins-=cost;
        Save();
        Hint((item==2?"회복약":Run.WeaponName)+" 구매 완료");
        loot.Acquired(item==2?"HeartFull":Run.WeaponIcon,item==2?"회복약":Run.WeaponName);
    }
    public bool NearShop=>floor==0 && !training && !falling && Vector2.Distance(Pos,Store)<2.6f;
    public int GoldBalance=>coins;
    public string Purchase(int choice)
    {
        if(!NearShop || choice<0 || choice>3)return "";
        var weapon=choice switch {0=>Expedition.Quick.Wood,2=>Expedition.Quick.Iron,3=>Expedition.Quick.Basic,_=>Expedition.Quick.Empty};
        if(weapon!=Expedition.Quick.Empty && Run.EquipOwned(weapon))return Run.WeaponName+" 장착";
        Buy(choice+1);
        return message;
    }
    void Update()
    {
        if(showingTitle){UpdateTitle();return;}
        if(finished)
        {
            if(Time.unscaledTime-ended>1.4f && DungeonInput.ConfirmEnd)Surface();
            return;
        }
        if(Run.Finished){Finish();return;}
        if(Time.timeScale==0)return;
        if(falling)
        {
            if(InWeb && (Mouse.current?.leftButton.wasPressedThisFrame==true ||
                Gamepad.current?.buttonWest.wasPressedThisFrame==true))TearWeb();
            Vector2 input=DungeonInput.Move;
            float left=Time.deltaTime;
            while(falling && !finished && left>0){float dt=Mathf.Min(.01f,left);Fall(input,dt);left-=dt;}
            Refresh();
            return;
        }
        Survey();
        if(HandleSign())return;
        if(training)
        {
            if(DungeonInput.Use){training=false;depth=0;Place(new Vector2(-5,-1));Enter();}
            return;
        }
        if(floor>0)
        {
            elapsed+=Time.deltaTime;
            TickSlime();
            if(floor==Goal){TickRush();TryRest();WakeNest();}
            else if(!OnShelf)TickRooms();
            UpdateRemains();
            if(DungeonInput.Use && TrySearch())
            {
                int slot=Run.StorePotion();
                bag.transform.localScale=Vector3.Scale(bag.transform.localScale,new Vector3(1,.45f,1));
                bag.color=new Color(.48f,.43f,.38f);
                medicine.gameObject.SetActive(false);
                loot.Acquired("HeartFull","회복약");
                Hint(DungeonInput.Pad?"회복약 획득  ·  LB 선택":$"회복약 획득  ·  {slot+1}번");
                return;
            }
        }
        if(!Ground(Pos) && InOpening(Pos))BeginFall();
    }
    void BeginFall()
    {
        foreach(var enemy in arena.Targets)enemy.gameObject.SetActive(false);
        arena.Effects.ResetFloor();
        ResetRooms();
        reading=null;
        if(floor==0)
        {
            training=Pos.x<0;
            hole=training?Practice:Entry;
            elapsed=0;
        }
        else hole=ShaftOrigin(floor);
        falling=true;
        departure=Mathf.RoundToInt(depth/Height);
        target=departure+1;
        BuildWeb();
        speed=0;
        if(batteryChest)batteryChest.gameObject.SetActive(false);
        if(remains)remains.gameObject.SetActive(false);
        Controls(false);
        if(bench)bench.gameObject.SetActive(false);
        if(lift)lift.gameObject.SetActive(false);
        shop.gameObject.SetActive(false);
        loot.ResetDrops();
        Refresh();
    }
    [InspectorName("낙하 가속도"),Range(12,48)] public float fallAcceleration=25;
    void Fall(Vector2 input,float dt)
    {
        if(!training)elapsed+=dt;
        if(InWeb){TickWeb(dt);return;}
        float r=floor==0?2.2f:Radius-.85f;
        float limit=Mathf.Max(r,Vector2.Distance(Pos,hole)-dt*4);
        Place(hole+Vector2.ClampMagnitude(Pos-hole+input*(floor==0?3:7.5f)*dt,limit));
        depth+=speed*dt+.5f*fallAcceleration*dt*dt;
        speed+=fallAcceleration*dt;
        TickWeb(dt);
        if(InWeb || depth<target*Height)return;
        ClearWeb();
        if(!training && target<FinalPlane && !Has(LayerOf(target),Pos)){target++;BuildWeb();return;}
        depth=target*Height;
        int drop=target-departure;
        arena.sounds.Land(drop);
        falling=false;
        if(!training)
        {
            if(target==10 || target==11)
            {
                Run.TakeDamage(Expedition.DamageFor(drop));
                if(drop>1)Hint($"발판 통과   ·   체력 −{Expedition.DamageFor(drop)}");
                Controls(true);
                arena.pillars.gameObject.SetActive(false);
                Refresh();
                Follow();
                ClearSurvey();Survey();
                ShelfSound(target);
                if(Run.Dead)Finish();
                return;
            }
            int destination=target==FinalPlane?Goal:target;
            landings++;
            floor=destination;
            Run.LandInDungeon(floor);
            if(target==FinalPlane)
            {
                Run.TakeDamage(Expedition.DamageFor(drop));
                bottomTime=Time.time;
            }
            if(drop>1)Hint($"낙하   ·   체력 −{Expedition.DamageFor(drop)}");
        }
        Controls(true);
        Enter();
        if(Run.Dead)Finish();
    }
    const float FloorView=6.7f, TunnelZoom=2.6f, LipZoom=1.5f;
    float CameraHeight(float size)=>Mathf.Min(Height-4,size/Mathf.Tan(arena.view.fieldOfView*Mathf.Deg2Rad*.5f));
    public void Follow()
    {
        if(!arena)return;
        float surface=Fade(9,0,depth);
        float tunnel=TunnelBlend;
        float size=FloorView+.9f*surface+TunnelZoom*tunnel;
        Vector2 focus=Vector2.Lerp(Pos,Vector2.zero,.48f*surface);
        focus=Vector2.Lerp(focus,hole,.36f*tunnel);
        if(floor==9)
        {
            float lip=Fade(21,11,Vector2.Distance(Pos,Abyss))*Fade(Height*9+9,Height*9,depth);
            focus=Vector2.Lerp(focus,Abyss,.32f*lip);
            size+=LipZoom*lip;
        }
        var cam=arena.view;
        cam.orthographicSize=size;
        cam.transform.position=(Vector3)focus+Vector3.back*CameraHeight(size);
    }
    void LateUpdate(){if(falling)Follow();UpdateAbyss();UpdateGate();TickBasket(Time.deltaTime);}
    bool Ground(Vector2 p)=>Has(training?11:OnShelf?LayerOf(Mathf.RoundToInt(depth/Height)):floor,p);
    bool InOpening(Vector2 p)
    {
        if(training || floor==Goal)return false;
        if(floor==0)return Vector2.Distance(p,Practice)<3.1f || Vector2.Distance(p,Entry)<3.1f;
        return Vector2.Distance(p,ShaftOrigin(floor))<(OnShelf?10.9f:11.8f);
    }
    bool Pass(Vector2 p)=>OnShelf?InOpening(p):Ground(p)||InOpening(p);
    bool Fits(Vector2 p)=>Pass(p) && Pass(p+Vector2.right*.35f)&&Pass(p-Vector2.right*.35f)&&Pass(p+Vector2.up*.35f)&&Pass(p-Vector2.up*.35f);
    public Vector2 Constrain(Vector2 p,Vector2 v,float dt)
    {
        if(!arena)return Vector2.zero;
        if(floor==Goal && rushWave<4 && p.x<=16 && p.x+v.x*dt>16)v.x=0;
        if(!Fits(p+Vector2.right*v.x*dt))v.x=0;
        if(!Fits(p+v*dt))v.y=0;
        return v;
    }
}




