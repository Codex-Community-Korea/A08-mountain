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

    public Sprite disc, rect;
    [Header("16 px per unit")]
    public Sprite artBurrower, artWasp, artGuardian, artHook, artCord, artDrill, artRod, artTonic, artOre, artTrader, artRock;
    [Min(.01f)] public float walkSpeed=6.5f, fallGravity=16.25f, ropeLength=2, ropeExtra=1.45f;
    const int Last=9;
    static readonly Color Gold=new(1,.72f,.27f), Mint=new(.42f,1,.84f), Red=new(1,.33f,.32f);
    sealed class Layer {
        public Transform root,shop,cache,arena;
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
    Layer[] floors=new Layer[10];
    Layer here=>floors[index];
    int index,hp,kills,runGold;
    float depth,fallSpeed,landLock,invulnerable,toastTime;
    bool falling,cleared,finished,victory,shopOpen;
    string toast="";
    Vector2 pos,face=Vector2.right,shaft;
    Camera cam;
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
        for(int i=0;i<=Last;i++){
            var l=floors[i]=new Layer{root=transform.Find($"B{i+1:00}")};
            foreach(Transform t in l.root){
                if(t.TryGetComponent<SpriteRenderer>(out var sr)&&sr.enabled)l.tint.Add((sr,sr.color,t.name=="Strata"));
                switch(t.name){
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

        cam=new GameObject("Descent Camera",typeof(AudioListener)).AddComponent<Camera>();
        cam.tag="MainCamera";cam.orthographic=false;cam.fieldOfView=100;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.063f,.054f,.096f);
        cam.farClipPlane=68;cam.nearClipPlane=.06f;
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

        ReadProgress(); Restart();
    }
    void Restart(){
        hp=MaxHP;finished=victory=shopOpen=falling=false;runGold=kills=0;
        tool=0;invulnerable=0;menu=false;
        foreach(var l in floors)if(l.cache)l.cache.gameObject.SetActive(true);
        pos=XY(floors[0].landings[0]);Enter(0);Say("짧은 드릴로 시작 · 첫 적을 쓰러뜨리면 북쪽 갱도가 열립니다");
    }
    void Enter(int i){
        index=i;depth=here.Depth;falling=false;landLock=.25f;
        StopAttack();cooldown=0;fieldOrigin=new Vector2(9999,9999);
        for(int j=0;j<=Last;j++){
            floors[j].root.gameObject.SetActive(Abs(j-i)<=1);
            floors[j].Lock(false);
        }
        foreach(var f in foes)RemoveView(f);
        foes.Clear();
        cleared=here.spawns.Count==0;
        foreach(var t in here.spawns)t.gameObject.SetActive(true);
        face=Vector2.up;
        Say(here.shop?(index==3?"상점 쉼터 · 상인 옆에서 E":index==6?"갈림길에서 남쪽 상점 · E":"갈림길에서 북쪽 상점 · E"):cleared?"갱도 탐색":"중앙 전투방으로 이동");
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
    void Hurt(int damage){
        if(invulnerable>0||finished)return;
        hp=Max(0,hp-damage);invulnerable=.65f;feet.FlashWhite();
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
        float dt=Min(.04f,Time.deltaTime);toastTime-=dt;
        var kb=Keyboard.current;var pad=Gamepad.current;
        if(finished){if(DungeonInput.ConfirmEnd)Restart();return;}
        if(menu){MenuInput();return;}
        if(!falling&&DungeonInput.Use){
            shopOpen=here.shop&&Vector2.Distance(pos,XY(here.shop))<2.4f;
            menu=true;cursor=0;StopAttack();return;
        }
        if(!falling&&(kb?.qKey.wasPressedThisFrame==true||pad?.rightShoulder.wasPressedThisFrame==true)){
            StopAttack();do{tool=(tool+1)%3;}while(!Own(Root[tool]));Say(Tools[tool]);
        }
        Vector2 move=DungeonInput.Move;
        if(move.sqrMagnitude>.04f)face=move.normalized;
        bool down=kb?.jKey.wasPressedThisFrame==true||pad?.buttonSouth.wasPressedThisFrame==true;
        bool up=kb?.jKey.wasReleasedThisFrame==true||pad?.buttonSouth.wasReleasedThisFrame==true;
        bool held=kb?.jKey.isPressed==true||pad?.buttonSouth.isPressed==true;
        if(!held&&(target!=null||pinned!=null)&&!up)StopAttack();
        int steps=Max(1,CeilToInt(dt*120));float step=dt/steps;
        for(int i=0;i<steps&&!finished;i++){
            var old=pos;invulnerable-=step;landLock-=step;
            if(falling)Fall(move,step,down&&i==0);
            else{
                CheckArena();
                Fight(move,down&&i==0,up&&i==0,held,step);
                if(finished)break;
                if(here.cache&&here.cache.gameObject.activeSelf&&Vector2.Distance(pos,XY(here.cache))<1.3f){
                    here.cache.gameObject.SetActive(false);Earn(8);Say("광맥 +8 G");
                }
                floorVelocity=Vector2.ClampMagnitude((pos-old)/step,walkSpeed);
                if(OpenExit&&landLock<=0)foreach(var hole in here.holes)
                    if(Vector2.Distance(pos,XY(hole))<=BoreRadius-BodyRadius){StartFall(hole);break;}
            }
            if(i==steps-1)feet.Tick(falling?0:Vector2.Distance(old,pos)*steps);
        }
    }
    void LateUpdate(){
        hero.position=At(pos,depth);
        hero.localRotation=Quaternion.Euler(0,0,falling&&roll>0?360*roll/.36f:0);
        if(Abs(face.x)>.01f)hero.localScale=new Vector3(face.x>0?-1:1,1,1);
        cam.transform.position=At(pos,depth-185f/32);
        for(int i=Max(0,index-1);i<=Min(Last,index+1);i++)floors[i].Light(depth);
        RenderFight();
    }
}
