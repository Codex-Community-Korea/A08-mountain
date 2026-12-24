using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

// All floor markers are authored in the scene. Local XY is shared, increasing Z is depth.
public sealed partial class DescentRun : MonoBehaviour
{
    public Mesh head, body;
    public Material skin;

    public Texture2D titleLogo;
    public Sprite artBench,artShard,artJewel,artBoreStone;
    public Sprite disc, rect;
    [Header("16 px per unit")]
    public Sprite artBurrower, artWasp, artGuardian, artHook, artCord, artDrill, artRod, artTonic, artOre, artTrader, artRock;
    [Min(.01f)] public float walkSpeed=6.5f, fallGravity=16.25f, ropeLength=4, ropeExtra=2.9f;
    const int Last=12;
    static readonly Color Gold=new(1,.72f,.27f), Mint=new(.42f,1,.84f), Red=new(1,.33f,.32f);
    sealed class Layer {
        public Transform root,shop,cache,arena,bench,exit;
        public readonly List<Transform> gates=new(),rocks=new();
        public bool locked;
        public void Lock(bool close){
            locked=close;
            foreach(var g in gates)g.gameObject.SetActive(close);
        }
        public List<Transform> surfaces=new(),holes=new(),landings=new(),spawns=new();
        public float Depth=>root.position.z;
        public readonly List<(SpriteRenderer renderer,Color color,bool strata)> tint=new();
        public readonly List<Transform> walls=new();
        public readonly HashSet<Vector2Int> grid=new();
        const float Cell=.2f;
        // Near rock is warm, distant rock tends towards the background violet.
        static readonly Color32[] RockRamp={
            new(81,62,73,255),new(76,58,70,255),new(71,54,67,255),
            new(66,51,64,255),new(61,47,61,255),new(56,44,58,255),
            new(51,41,55,255),new(46,38,52,255),new(41,35,49,255),
            new(36,32,46,255),new(31,29,42,255),new(26,25,38,255),
            new(21,21,33,255),new(16,16,27,255)
        };
        public void Light(float z){
            // At the lip there is no rock above the floor. Keep the whole
            // palette on the visible shaft as the camera descends.
            float above=Clamp(z-Depth,0f,4.5f);
            float span=6f+above*.75f;
            // Close slices cover more screen pixels under perspective.
            // Bias the existing steps toward them without brightening the palette.
            float bend=6f-above*.75f;
            float scale=(RockRamp.Length-1)*(span+bend)/span;
            foreach(var pair in tint){
                float dz=pair.renderer.transform.position.z-z;
                if(pair.strata){
                    float d=Max(0f,dz+above);
                    int step=Min(FloorToInt(scale*d/(d+bend)),RockRamp.Length-1);
                    pair.renderer.color=pair.color*(Color)RockRamp[step];
                    continue;
                }
                float brightness=Lerp(1.23f,.085f,SmoothStep(0,1,InverseLerp(-3.6f,9,dz)));
                var c=pair.color*brightness;c.a=1;pair.renderer.color=c;
            }
        }
        public void Bake(){
            foreach(var t in surfaces){
                var size=(Vector2)t.lossyScale;
                Vector2 c=XY(t);
                float angle=t.eulerAngles.z*Deg2Rad;
                Vector2 ax=Dir(angle),ay=new(-ax.y,ax.x);
                float w=Abs(ax.x)*size.x/2+Abs(ay.x)*size.y/2;
                float h=Abs(ax.y)*size.x/2+Abs(ay.y)*size.y/2;
                for(int i=FloorToInt((c.x-w)/Cell);i<=CeilToInt((c.x+w)/Cell);i++)
                for(int j=FloorToInt((c.y-h)/Cell);j<=CeilToInt((c.y+h)/Cell);j++){
                    var q=new Vector2(i*Cell,j*Cell)-c;
                    if(t.name=="Room"?q.sqrMagnitude<=size.x*size.x*.25f:
                        Abs(Vector2.Dot(q,ax))<=size.x/2&&Abs(Vector2.Dot(q,ay))<=size.y/2)
                        grid.Add(new Vector2Int(i,j));
                }
            }
        }
        bool Ground(Vector2 p)=>grid.Contains(Vector2Int.RoundToInt(p/Cell));
        public bool Inside(Vector2 q,float radius=.32f){
            if(!Ground(q))return false;
            if(locked)foreach(var gate in gates){
                Vector2 p=gate.InverseTransformPoint(At(q,Depth));
                if(Abs(p.x)<=2+radius/gate.lossyScale.x&&Abs(p.y)<=1+radius/gate.lossyScale.y)return false;
            }
            foreach(var rock in walls)
                if((XY(rock)-q).sqrMagnitude<Pow(rock.lossyScale.x*(rock.name=="Rock"?1f:.5f)+radius,2))return false;
            if(radius<.1f)return true;
            return Ground(q+Vector2.right*radius)&&Ground(q-Vector2.right*radius)
                &&Ground(q+Vector2.up*radius)&&Ground(q-Vector2.up*radius);
        }
    }
    Layer[] floors=new Layer[Last+1];
    Layer camp,practice;
    Layer here=>index==-1?camp:training?practice:floors[index];
    bool title=true,training,practiceDrop;
    float intro;
    [SerializeField] Transform openingShaft;
    Layer opening;
    void BeginOpening(){
        openingShaft.gameObject.SetActive(true);
        pos=shaft=XY(openingShaft);
        shaftRadius=BoreRadius;
        falling=true;fallSpeed=6;roll=rollCooldown=0;
        airVelocity=Vector2.zero;
    }
    void AdvanceOpening(float dt){
        intro+=dt;
        Fall(Vector2.zero,dt,false);
    }
    bool CloseTo(Transform t)=>t&&Vector2.Distance(pos,XY(t))<2.4f&&ClearLine(pos,XY(t));
    int index,hp,kills,runGold;
    float depth,fallSpeed,landLock,invulnerable,toastTime;
    bool falling,cleared,finished,victory,shopOpen;
    string toast="";
    Vector2 pos,face=Vector2.right,shaft;
    [SerializeField] Camera cam;
    Transform hero;
    MoleSteps feet;
    SpriteRenderer weapon,cord,hook,aimLine;

    static Vector2 XY(Transform t)=>t.position;
    static Vector3 At(Vector2 p,float z)=>new(p.x,p.y,z);
    static float Angle(Vector2 v)=>Atan2(v.y,v.x)*Rad2Deg;
    static Vector2 Dir(float a)=>new(Cos(a),Sin(a));
    SpriteRenderer Art(string label,Sprite s,int order,Color color){
        var r=new GameObject(label).AddComponent<SpriteRenderer>();
        r.sprite=s;r.sortingOrder=order;r.color=color;return r;
    }
    void Segment(SpriteRenderer r,Vector2 a,Vector2 b,float width){
        r.enabled=true;r.transform.position=At((a+b)*.5f,depth);
        r.transform.rotation=Quaternion.Euler(0,0,Angle(b-a));
        r.transform.localScale=new Vector3((b-a).magnitude,width,1);
    }
    void Awake(){
        opening=new Layer{root=openingShaft};
        foreach(var r in openingShaft.GetComponentsInChildren<SpriteRenderer>(true))
        {
            // Draw the full entry shaft above the camp wall stack (-22 and below).
            r.sortingOrder=Max(-20,r.sortingOrder);
            opening.tint.Add((r,r.color,true));
        }
        openingShaft.gameObject.SetActive(false);
        for(int i=-2;i<=Last;i++){
            var l=new Layer{root=transform.Find(i==-2?"Practice":i==-1?"Camp":$"B{i+1:00}")};
            if(i==-2)practice=l;else if(i==-1)camp=l;else floors[i]=l;
            foreach(Transform t in l.root.GetComponentsInChildren<Transform>(true)){
                if(i==-1&&t.IsChildOf(openingShaft))continue;
                if(t.TryGetComponent<SpriteRenderer>(out var sr)&&sr.enabled)l.tint.Add((sr,t.name=="Strata"?Color.white:sr.color,t.name=="Strata"));
                switch(t.name){
                    case "Workbench":l.bench=t;break;
                    case "Return":l.exit=t;break;
                    case "Spawn":l.landings.Add(t);break;
                    case "Dummy":l.spawns.Add(t);break;
                    case "PracticeDrop":l.holes.Add(t);break;
                    case "Arena":l.arena=t;break;
                    case "Gate":l.gates.Add(t);break;
                    case "Outcrop":l.rocks.Add(t);break;
                    case "Stratum": case "Passage": case "Room": l.surfaces.Add(t);break;
                    case "Drop_plain":case "Drop_rough":case "Drop_calm":case "Drop_deep": l.holes.Add(t);break;
                    case "Rock":case "Fence":l.walls.Add(t);break;
                    case "Landing": l.landings.Add(t);break;
                    case "Shop": l.shop=t;break;
                    case "Cache": l.cache=t;break;
                    case "Enemy": case "Guardian": l.spawns.Add(t);break;
                }
            }
        }
        foreach(var layer in floors)layer.Bake();
        camp.Bake();practice.Bake();

        hero=new GameObject("Mole").transform;
        void Part(string label,Mesh data,int order){
            var t=new GameObject(label).transform;t.SetParent(hero,false);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=data;
            var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=skin;r.sortingOrder=order;
        }
        Part("Body",body,22);Part("Head",head,23);feet=hero.gameObject.AddComponent<MoleSteps>();
        weapon=Art("Tool",artDrill,25,Color.white);cord=Art("Tension",artCord,18,Color.white);
        cord.drawMode=SpriteDrawMode.Tiled;cord.tileMode=SpriteTileMode.Continuous;
        hook=Art("Loop",artHook,24,Color.white);
        aimLine=Art("Direction",rect,16,Mint);

#if UNITY_EDITOR
        simulation=UnityEditor.SessionState.GetBool("DD.CampCheck",false);
#endif
        ReadProgress(); BindUI(); Restart();
        depth=opening.Depth;
    }
    void Restart(){
        hp=MaxHP;finished=victory=shopOpen=falling=false;runGold=kills=0;
        tool=slot=0;invulnerable=evadeLock=0;menu=training=practiceDrop=false;
        foreach(var l in floors)if(l.cache)l.cache.gameObject.SetActive(true);
        ReturnCamp();
    }
    void ReturnCamp(){
        floorVelocity=Vector2.zero;follow=lean=impulse=impulseV=Vector2.zero;compression=compressV=0;
        training=practiceDrop=false;pos=XY(camp.landings[0]);Enter(-1);
        Say("왼쪽은 연습 · 오른쪽은 탐사");
    }
    void Enter(int i){
        training=i==0&&practiceDrop;
        camp.root.gameObject.SetActive(i==-1);
        practice.root.gameObject.SetActive(training||i==-1);
        index=i;depth=here.Depth;falling=false;landLock=.25f;
        StopAttack();cooldown=0;fieldOrigin=new Vector2(9999,9999);
        for(int j=0;j<=Last;j++){
            floors[j].root.gameObject.SetActive(!training&&Abs(j-i)<=1);
            floors[j].Lock(false);
        }
        foreach(var f in foes)RemoveView(f);
        foes.Clear();
        cleared=training||here.spawns.Count==0;
        if(training){Spawn(here.spawns[0]);Say("훈련용 표적 · 아래 표지판에서 복귀");return;}
        foreach(var t in here.spawns)t.gameObject.SetActive(true);
        face=Vector2.up;
        Say(here.shop?(index==-1?"지상":index==3?"상점 쉼터 · 상인 옆에서 E":index==6?"갈림길에서 남쪽 상점 · E":"갈림길에서 북쪽 상점 · E"):cleared?"갱도 탐색":"중앙 전투방으로 이동");
    }
    void CheckArena(){
        // Every entrance crosses this square, including when hugging the wall.
        if(cleared||here.locked)return;
        Vector2 delta=pos-XY(here.arena);
        if(Max(Abs(delta.x),Abs(delta.y))>here.arena.lossyScale.x*.5f-.14f)return;
        here.Lock(true);
        fieldOrigin=new Vector2(9999,9999);
        foreach(var t in here.spawns){t.gameObject.SetActive(false);Spawn(t);}
        Say($"통로 봉쇄 · 적 {foes.Count}마리");
    }
    void Say(string msg){toast=msg;toastTime=2.3f;}
    void End(bool win){finished=true;victory=win;StopAttack();Save();}
    void Hurt(int damage,Vector2 normal=default){
        if(invulnerable>0||finished)return;
        Pulse(normal==Vector2.zero?-face:normal,.15f);hp=Max(0,hp-damage);invulnerable=.65f;feet.FlashWhite();
        if(hp==0)End(false);
    }
    void MovePlayer(Vector2 delta){
        Vector2 q=pos+delta;
        if(here.Inside(q))pos=q;
        else {
            if(here.Inside(pos+Vector2.right*delta.x))pos.x+=delta.x;
            if(here.Inside(pos+Vector2.up*delta.y))pos.y+=delta.y;
        }
    }
    bool OpenExit=>cleared;
    Vector2 floorVelocity;
    void Update(){
        if(simulation)return;
        float dt=Min(.04f,Time.deltaTime);toastTime-=dt;
        var kb=Keyboard.current;var pad=Gamepad.current;
        if(title){
            if(!falling&&(kb?.anyKey.wasPressedThisFrame==true||pad?.buttonSouth.wasPressedThisFrame==true||
               pad?.startButton.wasPressedThisFrame==true||Mouse.current?.leftButton.wasPressedThisFrame==true))BeginOpening();
            if(falling)AdvanceOpening(dt);
            return;
        }
        if(finished){if(DungeonInput.ConfirmEnd||kb?.jKey.wasPressedThisFrame==true)Restart();return;}
        if(menu){menuAge+=dt;MenuInput();return;}
        if(!falling&&DungeonInput.Use){
            if(training&&CloseTo(here.exit)){ReturnCamp();return;}
            if(CloseTo(here.shop)||CloseTo(here.bench)){
                shopOpen=CloseTo(here.shop);
                menu=true;menuAge=0;if(shopOpen)cursor=Rope;else SelectTree(tool);status="";StopAttack();return;
            }
        }
        if(!falling)BeltInput(kb,pad);
        Vector2 move=DungeonInput.Move;
        if(move.sqrMagnitude>.04f)face=move.normalized;
        bool down=kb?.jKey.wasPressedThisFrame==true||pad?.buttonSouth.wasPressedThisFrame==true;
        bool up=kb?.jKey.wasReleasedThisFrame==true||pad?.buttonSouth.wasReleasedThisFrame==true;
        bool held=kb?.jKey.isPressed==true||pad?.buttonSouth.isPressed==true;
        bool dodge=kb?.kKey.wasPressedThisFrame==true||pad?.buttonWest.wasPressedThisFrame==true;
        int steps=Max(1,CeilToInt(dt*120));float step=dt/steps;
        for(int i=0;i<steps&&!finished;i++){
            var old=pos;invulnerable-=step;landLock-=step;
            if(falling)Fall(move,step,dodge&&i==0);
            else{
                CheckArena();
                Fight(move,down&&i==0,up&&i==0,held,dodge&&i==0,step);
                if(finished)break;
                if(here.cache&&here.cache.gameObject.activeSelf&&Vector2.Distance(pos,XY(here.cache))<1.3f){
                    here.cache.gameObject.SetActive(false);Earn(8);Say("일반 보석 +8");
                }
                floorVelocity=Vector2.ClampMagnitude((pos-old)/step,walkSpeed);
                if(OpenExit&&landLock<=0)foreach(var hole in here.holes)
                    if(Vector2.Distance(pos,XY(hole))<=BoreRadius*hole.lossyScale.x-BodyRadius){StartFall(hole);break;}
            }
            if(i==steps-1)feet.Tick(falling?0:Vector2.Distance(old,pos)*steps);
        }
    }
    // Damped secondary motion stays separate from the simulation and hit shapes.
    Vector2 lean,follow,impulse,impulseV;
    float compression,compressV,phase,side=1,clock,slotPulse;
    void Pulse(Vector2 normal,float amount){
        impulseV=Vector2.ClampMagnitude(impulseV+normal*amount*32,6);
        compressV=Clamp(compressV+amount*42,-8,8);
    }
    void AnimateBody(float dt){
        clock+=dt;
        Vector2 velocity=falling?airVelocity:floorVelocity;
        float pace=Clamp01(velocity.magnitude/walkSpeed);
        phase+=dt*pace*15;
        slotPulse=Max(0,slotPulse-dt);
        var desired=taut&&target!=null?(pos-target.p).normalized:velocity/walkSpeed;
        lean=Vector2.Lerp(lean,desired,1-Exp(-15*dt));
        follow=Vector2.Lerp(follow,lean*(falling?.12f:.31f),1-Exp(-7*dt));
        // Closed form critical response avoids frame-rate dependent oscillation.
        var change=impulseV+impulse*18;
        impulseV=(impulseV-18*dt*change)*Exp(-18*dt);
        impulse=(impulse+change*dt)*Exp(-18*dt);
        float rate=compressV+compression*22;
        compressV=(compressV-22*dt*rate)*Exp(-22*dt);
        compression=(compression+rate*dt)*Exp(-22*dt);
        if(Abs(face.x)>.01f)side=face.x>0?-1:1;
        float fast=falling?Clamp01(fallSpeed/40):dash>0||kick>0||evade>0?1:0;
        float bounce=falling?0:pace*.055f*Abs(Sin(phase));
        float vibration=pinned!=null?.045f*Sin(clock*99):0;
        float strain=Clamp(compression-.018f*Sin(clock*3.6f)-bounce+fast*(falling?-.09f:.075f),-.16f,.18f);
        hero.position=At(pos+impulse+Vector2.up*bounce+heading*vibration,depth);
        float turn=falling&&roll>0?360*roll/.36f:evade>0?-side*360*SmoothStep(0,1,evade/.25f):0;
        if(title&&falling)turn=-360*SmoothStep(0,1,InverseLerp(.22f,1.44f,intro));
        hero.localRotation=Quaternion.Euler(0,0,turn-lean.x*10+(swing>0?side*12*Sin(PI*swing/.25f):0));
        hero.localScale=new Vector3(side*(1+strain*.72f),1-strain,1);
        cam.transform.position=At(pos+follow-impulse*.35f,depth-185f/32);
    }
    void LateUpdate(){
        AnimateBody(menu||finished?0:Min(.04f,Time.deltaTime));
        if(title&&falling)opening.Light(depth);
        if(index==-1)camp.Light(depth);
        if(training||index==-1)practice.Light(depth);
        for(int i=Max(0,index-1);i<=Min(Last,index+1);i++)floors[i].Light(depth);
        RenderFight();RefreshUI();
    }
}
