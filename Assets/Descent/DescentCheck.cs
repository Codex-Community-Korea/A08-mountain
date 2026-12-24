#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Collections;

public sealed partial class DescentRun {
    const string TestKey="DD.CampCheck";
    const string Shots="Library/CampCheck/";
    [MenuItem("Dungeon Deep/Test Descent #F8")]
    static void RunCampChecks(){
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorSceneManager.GetActiveScene().isDirty)return;
        EditorSceneManager.OpenScene("Assets/Scenes/IncrementalDescent.unity");
        SessionState.SetBool(TestKey,true);
        EditorApplication.EnterPlaymode();
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Probe(){
        if(!SessionState.GetBool(TestKey,false))return;
        SessionState.SetBool(TestKey,false);
        var run=FindAnyObjectByType<DescentRun>();
        if(run&&run.simulation)run.StartCoroutine(run.CheckCamp());
    }
    IEnumerator Shot(string id){
        yield return null;
        yield return new WaitForEndOfFrame();
        var img=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Shots+id+".png",img.EncodeToPNG());
        Destroy(img);
    }
    IEnumerator CheckCamp(){
        Directory.CreateDirectory(Shots);
        File.WriteAllText(Shots+"report.txt","");
        void Test(bool state,string name){File.AppendAllText(Shots+"report.txt",(state?"PASS ":"FAIL ")+name+"\n");}
        Test(index==-1&&camp.root.gameObject.activeSelf&&titleLogo&&artBench,"camp and title");
        yield return Shot("Title");
        float cameraZ=cam.transform.position.z;
        int startHP=hp;BeginOpening();
        Test(Mathf.Abs(cameraZ-(depth-185f/32))<.001f,"camera already above shaft on title");
        Test(falling&&openingShaft.gameObject.activeSelf&&depth<camp.Depth-30,"opening above camp");
        bool continuous=true;
        for(int i=1;i<=300&&title;i++){
            float previous=depth;
            AdvanceOpening(1f/120);
            continuous&=depth>=previous&&depth-previous<.36f&&index==-1;
            if(i==22||i==100||i==200||i==211)yield return Shot("Opening"+i);
        }
        Test(continuous&&!title&&!falling&&!openingShaft.gameObject.activeSelf,"continuous opening");
        Test(depth==camp.Depth&&pos==XY(camp.landings[0])&&hp==startHP&&!menu&&here.Inside(pos),"safe camp arrival");
        yield return Shot("Arrival");
        menuAge=1;
        learned=1;disabled=0;money=120;gems=potions=0;System.Array.Clear(ranks,0,ranks.Length);hp=MaxHP;
        yield return Shot("Camp");
        pos=XY(camp.shop)+Vector2.down;
        Test(CloseTo(camp.shop)&&!CloseTo(camp.bench),"shop interaction");
        menu=shopOpen=true;cursor=Rope;
        yield return Shot("Shop");
        Test(canvas&&cam&&hud&&store&&bench&&result&&UnityEngine.EventSystems.EventSystem.current,"serialized UI and input");
        var evt=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
        bool ClickAt(UnityEngine.UI.Button button){
            hits.Clear();
            evt.position=RectTransformUtility.WorldToScreenPoint(null,button.transform.position);
            UnityEngine.EventSystems.EventSystem.current.RaycastAll(evt,hits);
            if(hits.Count==0||hits[0].gameObject!=button.gameObject){
                Debug.LogWarning($"Raycast failed on {button.name} at {evt.position} hits {hits.Count} depth {button.image.depth}");
                return false;
            }
            return UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject,evt,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
        }
        bool shopHits=true;
        foreach(var row in stock)shopHits&=ClickAt(row.button);
        Test(shopHits,"four shop buttons raycast");
        Test(Own(Rod)&&Own(Rope)&&gems==1&&potions==1&&money==60,"shop");
        pos=XY(camp.bench)+Vector2.down;shopOpen=false;SelectTree(Drill);
        Test(CloseTo(camp.bench)&&!CloseTo(camp.shop),"bench interaction");
        yield return Shot("TreeOpen");
        // QA overview only. Restore normal size before testing selection and panning.
        var initialPan=board.content.anchoredPosition;
        board.content.anchoredPosition=Vector2.zero;
        board.content.localScale=Vector3.one*.55f;
        yield return Shot("TreeOverview");
        board.content.localScale=Vector3.one;
        board.content.anchoredPosition=initialPan;
        yield return null;
        Test(detailGlyph.GetComponent<CanvasRenderer>()&&FindSocket(Ticks,1).icon.canvasRenderer.GetMesh()!=null,"glyph renderer");
        var every=new System.Collections.Generic.List<Socket>();
        foreach(var tree in trees)every.AddRange(tree.nodes);
        Test(trees[0].root.gameObject.activeInHierarchy&&trees[1].root.gameObject.activeInHierarchy&&trees[2].root.gameObject.activeInHierarchy,"three sectors visible");
        Test(trees[0].nodes[0].parent<0&&trees[1].nodes[0].parent<0&&trees[2].nodes[0].parent<0,"independent roots");
        for(int w=0;w<=Rod;w++){
            SelectTree(w);
            var nodes=trees[w].nodes;
            bool valid=true;
            foreach(var origin in nodes){
                var seen=new System.Collections.Generic.HashSet<Socket>{origin};
                var todo=new System.Collections.Generic.Queue<Socket>();todo.Enqueue(origin);
                while(todo.Count!=0){
                    var current=todo.Dequeue();
                    foreach(var dir in new[]{Vector2.up,Vector2.down,Vector2.left,Vector2.right}){
                        var next=Neighbor(current,dir);
                        if(next!=null&&seen.Add(next))todo.Enqueue(next);
                    }
                }
                valid&=seen.Count==every.Count&&origin.button.GetComponentInChildren<UnityEngine.UI.Text>(true)==null;
            }
            Test(valid,$"tree {w}: {nodes.Length} icon nodes reachable from every node");
        }
        int goals=0;
        foreach(var n in every){
            if(!Skill(n.id))continue;
            goals++;
            SelectTree(n.weapon);
            var gate=ParentOf(n);
            int key=RankSlot(gate.id,n.weapon),oldRank=ranks[key];
            ranks[key]=gate.level-1;
            bool blocked=!Next(n);
            ranks[key]++;
            Test(Stat(gate.id)&&gate.level>=2&&blocked&&Next(n),"skill gate "+n.id);
            ranks[key]=oldRank;
        }
        Test(goals==8,"all special skills gated");
        SelectTree(Drill);
        StickNavigate(Vector2.down,.016f);
        var firstChoice=focused;
        StickNavigate(Vector2.down,.016f);
        Test(focused==firstChoice&&firstChoice!=trees[0].nodes[0],"stick held no double step");
        StickNavigate(Vector2.zero,.016f);
        StickNavigate(Vector2.right,.016f);
        Test(focused!=firstChoice,"stick neutral rearm");
        SelectTree(Drill);
        StickNavigate(new Vector2(-.7f,.7f),.016f);
        Test(focused==FindSocket(Ticks,1),"diagonal stick selects upper left");
        StickNavigate(new Vector2(-.7f,.7f),.36f);
        Test(focused!=FindSocket(Ticks,1),"stick repeat after delay");
        var far=FindSocket(Bite,8);FocusNode(far,false);TrackFocus();
        var startPan=board.content.anchoredPosition;
        UpdateTracking(.016f,false);
        Test(board.content.anchoredPosition!=startPan&&tracking,"smooth edge follow");
        UpdateTracking(.016f,true);
        Test(!tracking,"drag overrides stick follow");
        TrackFocus();for(int n=0;n<45;n++)UpdateTracking(1f/60,false);
        var edgePos=BoardPos(far)+board.content.anchoredPosition;
        Test(Mathf.Abs(edgePos.x)<board.viewport.rect.width/2-32&&Mathf.Abs(edgePos.y)<board.viewport.rect.height/2-32,"far node stays visible");
        SelectTree(Drill);
        int ownedTools=learned;
        learned&=~(1<<Rope);
        SelectTree(Rope);FocusNode(FindSocket(Strength,1),false);ApplySocket();
        Test(Rank(Strength)==0&&money==60,"unowned sector preview only");
        learned=ownedTools;SelectTree(Drill);
        var locked=FindSocket(Bite,2);int beforeBuy=money;
        FocusNode(locked,false);ApplySocket();
        Test(money==beforeBuy&&Rank(Bite)==0,"no rank skipping");
        var drag=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        drag.position=RectTransformUtility.WorldToScreenPoint(null,board.viewport.position);
        board.OnBeginDrag(drag);drag.position+=new Vector2(-300,-165);board.OnDrag(drag);board.OnEndDrag(drag);board.StopMovement();
        // The drag overshoots the right edge of the compact tree.
        float rightLimit=(board.content.rect.width-board.viewport.rect.width)*.5f;
        Test(rightLimit>0&&Mathf.Abs(board.content.anchoredPosition.x+rightLimit)<1&&money==beforeBuy&&focused==locked,"drag to right limit without buying");
        yield return Shot("TreeDrag");
        Test(ClickAt(FindSocket(Range,8).button)&&focused.level==8&&money==beforeBuy,"select far node after drag");
        SelectTree(Drill);yield return Shot("TreeReset");
        Test(ClickAt(FindSocket(Ticks,1).button)&&ClickAt(applyNode.button)&&ranks[Ticks]==1,"node and apply raycast");
        Choose(Bite);
        Test(ClickAt(trees[Rope].nodes[0].button)&&branch==Rope,"weapon focus raycast");
        Choose(Dodge);
        Test(!Learned(Dodge)&&money==44&&gems==1,"locked skill preserves currency");
        Choose(Strength);Choose(Strength);Choose(Dodge);
        Test(ranks[Ticks]==1&&ranks[Bite]==1&&Own(Dodge)&&money==24&&gems==0,"branch purchase");
        SelectTree(Drill);FocusNode(FindSocket(Redirect,1),false);
        yield return Shot("Tree");
        SelectTree(Rope);Choose(Range);Equip(Rope);
        Test(money==16&&Power==2&&Reach>1.07f&&Cost(Strength)==16,"rope ranks and cost");
        money+=12; // Restore the rod test budget.
        yield return Shot("RopeTree");
        SelectTree(Rod);Equip(Rod);
        Test(Power==0&&Reach==1&&Cost(Strength)==8,"rod unaffected");
        Choose(Strength);Choose(Strength);
        Test(Power==2&&money==8,"rod separate purchases");
        yield return Shot("RodTree");
        Equip(Drill);SelectTree(Drill);
        Test(Power==0&&Reach==1&&Cost(Strength)==8,"drill unaffected");
        for(int i=18;i<22;i++)ranks[i]=0;
        Equip(Rod);menu=false;hp-=15;Equip(Tonic);UsePotion();Test(hp==13&&potions==0,"belt");
        void FallThrough(int hole){
            var h=camp.holes[hole];pos=XY(h);floorVelocity=Vector2.zero;StartFall(h);
            for(int i=0;i<500&&falling;i++)Fall(Vector2.zero,1f/120,false);
        }
        FallThrough(0);Test(training&&foes.Count==1,"practice landing");
        yield return Shot("Practice");
        void Frame(bool down=false,bool held=false,bool up=false,bool dodge=false){
            invulnerable-=1f/120;Fight(Vector2.zero,down,up,held,dodge,1f/120);
        }
        var dummy=foes[0];Vector2 spawn=pos;
        face=Vector2.up;Equip(Drill);Frame(true);
        for(int i=0;i<25;i++){
            Frame();
            if(i==5)yield return Shot("DrillDash");
        }
        Test(pinned==dummy,"pin");yield return Shot("Pin");
        for(int i=0;i<64;i++)Frame();
        Test(dummy.hp==56&&pinned==null&&pos.y<1,"four ticks + recoil "+dummy.hp+" "+pos.y);
        yield return Shot("Recoil");
        StopAttack();cooldown=0;pos=spawn;dummy.p=pos+new Vector2(3.6f,3.6f);dummy.cd=0;
        Equip(Rope);Frame(true,true);for(int i=0;i<23;i++)Frame(false,true);
        Test(taut&&target==dummy,"rope 45 degrees and >5 units");
        Frame(false,false,true);Test(dash>0&&ropeDash,"rope release");
        for(int i=0;i<36;i++)Frame();
        Test(dummy.hp<56,"rope impact");
        StopAttack();cooldown=0;pos=spawn;dummy.p=pos+Vector2.up*2;dummy.rolling=0;dummy.cd=0;
        Equip(Rod);Frame(true);RenderFight();
        Test(dummy.v.magnitude==4&&Vector2.Distance(pos,XY(weapon.transform)-((Vector2)weapon.transform.right)*1.275f)<.01f,"rod pivot and knockback");
        StopAttack();cooldown=0;Frame(dodge:true);Test(evade>0&&rotation<=0,"base dodge");
        StopAttack();evadeLock=0;learned|=1<<Spin;Frame(dodge:true);Test(rotation>0,"spin dodge");
        StopAttack();ReturnCamp();FallThrough(1);Test(index==0&&!training&&!falling&&here.Inside(pos),"real landing");
        pos=XY(here.arena);CheckArena();invulnerable=0;
        var health=hp;ResolveBodies();Test(hp<health,"contact damage");
        Spawn(here.spawns[0]);ResolveBodies();Test(Vector2.Distance(foes[0].p,foes[1].p)>1.05f,"overlap separation");
        Enter(0);pos=XY(here.arena);CheckArena();
        var striker=foes[0];
        for(int i=1;i<foes.Count;i++)foes[i].hp=0;
        var center=pos;
        striker.p=center+Vector2.left*2;striker.warning=Vector2.right;striker.wind=.04f;
        invulnerable=0;hp=MaxHP;
        yield return Shot("RushStart");
        for(int step=0;step<60;step++){
            Frame();
            if(step==15)yield return Shot("RushHit");
        }
        yield return Shot("RushEnd");
        File.WriteAllText(Shots+"impact.txt",$"{MaxHP} -> {hp}, displacement {pos-center}\n");
        Test(MaxHP==20&&hp==17&&pos.x-center.x>2.7f&&Mathf.Abs(pos.y-center.y)<.05f,"rush knockback once");
        Test(striker.attackDelay>1&&striker.wind<=0,"attack cooldown after hit");
        StopAttack();pos=center;striker.p=pos+Vector2.left*2;
        striker.wait=0;striker.attackDelay=.2f;
        for(int i=0;i<20;i++)TickFoe(striker,1f/120);
        Test(striker.wind<=0,"no windup during cooldown");
        for(int i=0;i<8;i++)TickFoe(striker,1f/120);
        Test(striker.wind>0,"windup after cooldown");
        striker.wind=0;striker.wait=100;
        var block=new GameObject("Rock").transform;
        block.position=At(center,depth);block.localScale=Vector3.one;
        here.walls.Add(block);
        fieldOrigin=Vector2.one*9999;
        foreach(int degrees in new[]{0,45,90,135,180,225,270,315}){
            var axis=Dir(degrees*Mathf.Deg2Rad);
            pos=center+axis*3;striker.p=center-axis*3;striker.repath=0;
            bool safe=true;
            for(int step=0;step<600&&Vector2.Distance(striker.p,pos)>1.15f;step++){
                TickFoe(striker,1f/120);
                safe&=here.Inside(striker.p,FoeClearance);
            }
            Test(safe&&Vector2.Distance(striker.p,pos)<=1.15f,$"detour {degrees} distance {Vector2.Distance(striker.p,pos)}");
        }
        pos=center+Vector2.left*1.6f;hitVelocity=Vector2.right*15;
        for(int i=0;i<8;i++)Knockback(1f/120);
        Test(hitVelocity.x<0&&here.Inside(pos),"wall reflection");
        here.walls.Remove(block);Destroy(block.gameObject);
        striker.p=pos+Vector2.left*.9f;striker.cd=0;invulnerable=.25f;
        int oldHp=hp;ResolveBodies();
        Test(hitVelocity.x>0&&hp==oldHp,"secondary rebound without duplicate damage");
        StopAttack();invulnerable=0;dash=.1f;ResolveBodies();
        Test(hp==oldHp&&hitVelocity==Vector2.zero,"drill protected");
        StopAttack();hp=MaxHP;
        for(int k=0;k<=Last;k++){
            Enter(k);
            var anchor=here.landings[0];
            Field(XY(anchor));
            bool valid=true;
            foreach(var point in here.landings)valid&=route.ContainsKey(Vector2Int.RoundToInt(XY(point)/Nav));
            foreach(var point in here.holes)valid&=route.ContainsKey(Vector2Int.RoundToInt(XY(point)/Nav));
            Test(valid,$"B{k+1} connected after split");
        }
        for(int i=9;i<=Last;i++){
            Enter(i);
            Field(XY(here.arena));
            bool path=true;
            foreach(var end in here.landings)path&=route.ContainsKey(Vector2Int.RoundToInt(XY(end)/Nav));
            foreach(var end in here.holes)path&=route.ContainsKey(Vector2Int.RoundToInt(XY(end)/Nav));
            Test(path,$"B{i+1} all exits and landings connected");
        }
        for(int i=9;i<Last;i++){
            Enter(i);
            for(int j=0;j<here.holes.Count;j++){
                var hole=here.holes[j];pos=XY(hole);
                bool safe=hole.lossyScale.x==2;
                for(int a=0;a<360;a+=5)
                    safe&=floors[i+1].Inside(pos+Dir(a*Mathf.Deg2Rad)*(BoreRadius*2-BodyRadius));
                Test(safe,$"B{i+1} hole {j} landing 72 directions");
                if(i==9){pos+=Vector2.left*6.4f;yield return Shot("Rim");pos=XY(hole);}
                floorVelocity=Vector2.zero;StartFall(hole);
                for(int frame=0;frame<500&&falling;frame++){
                    Fall(Vector2.zero,1f/120,TimeToLand<.2f&&rollCooldown<=0);
                    if(frame==175&&i==9)yield return Shot("DeepFall");
                }
                Test(index==i+1&&!falling&&here.Inside(pos),$"B{i+2} descent {j}");
                Enter(i);
            }
        }
        Enter(Last);pos=XY(here.arena)+Vector2.down*4;CheckArena();
        Test(here.locked&&foes.Count==16&&!finished,"final arena");
        yield return Shot("DeepRoom");
        foreach(var f in foes)f.hp=0;
        Frame();Test(finished&&victory,"final clear");yield return Shot("Victory");
        ReturnCamp();
        foreach(int fps in new[]{30,60,120}){
            var at=pos;
            impulse=impulseV=Vector2.zero;compression=compressV=0;
            Pulse(Vector2.down,.175f);
            float peak=0;
            for(int j=0;j<fps/2;j++){
                AnimateBody(1f/fps);peak=Mathf.Max(peak,compression);
            }
            Test(pos==at&&peak>.11f&&peak<.14f&&compression<.001f&&impulse.magnitude<.001f,
                $"landing pulse {fps} fps peak {peak} residual {compression}");
        }
        File.AppendAllText(Shots+"report.txt","DONE\n");
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-impactQA")>=0)EditorApplication.Exit(0);
        else EditorApplication.ExitPlaymode();
    }
}
#endif
