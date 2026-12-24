const fs=require('fs'),file='Assets/Descent/DescentRun.cs'
let s=fs.readFileSync(file,'utf8')
function sub(a,b){if(!s.includes(a))throw Error(a);s=s.replace(a,b)}
function block(a,b,c){sub(s.slice(s.indexOf(a),s.indexOf(b,s.indexOf(a))),c)}
sub('walkSpeed=5.1f, fallGravity=30','walkSpeed=6.5f, fallGravity=16.25f')
block('        public bool Inside','    }\n    Layer[]',`        public readonly List<Transform> walls=new();
        public readonly HashSet<Vector2Int> grid=new();
        const float Cell=.2f;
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
            foreach(var rock in walls)
                if((XY(rock)-q).sqrMagnitude<Pow(rock.lossyScale.x*.5f+radius,2))return false;
            if(radius<.1f)return true;
            return Ground(q+Vector2.right*radius)&&Ground(q-Vector2.right*radius)
                &&Ground(q+Vector2.up*radius)&&Ground(q-Vector2.up*radius);
        }
`)
sub('float depth,fallSpeed,fallOrigin,landLock','float depth,fallSpeed,landLock')
sub('    readonly List<SpriteRenderer> shelves=new();\n    int shelf=-1;','')
sub('case "Passage": case "Room":','case "Stratum": case "Passage": case "Room":')
sub('case "Drop": l.holes.Add(t);break;',`case "Drop_plain":case "Drop_rough":case "Drop_calm":case "Drop_deep": l.holes.Add(t);break;
                    case "Rock":case "Fence":l.walls.Add(t);break;`)
sub('        cam=new GameObject','        foreach(var layer in floors)layer.Bake();\n        cam=new GameObject')
sub('cam.orthographic=true;cam.orthographicSize=8;','cam.orthographic=false;cam.fieldOfView=100;')
sub('cam.farClipPlane=45;', 'cam.farClipPlane=68;cam.nearClipPlane=.06f;')
block('        for(int i=0;i<2;i++){','        ReadProgress();','        CreateShaft();\n')
sub('tool=0;shelf=-1;', 'tool=0;followers.Clear();')
sub('falling=false;shelf=-1;', 'falling=false;')
sub('StopAttack();cooldown=0;', 'StopAttack();cooldown=0;fieldOrigin=new Vector2(9999,9999);')
sub('        cleared=foes.Count==0;', '        cleared=foes.Count==0&&followers.Count==0;')
sub('적을 모두 쓰러뜨리면 갱도가 열립니다','첫 적을 쓰러뜨리면 오른쪽 갱도가 열립니다')
sub('color=cleared?', 'color=OpenExit?')
block('    void StartFall(', '    void Update()',`    bool OpenExit=>cleared||index!=0&&index!=7;
    Vector2 floorVelocity;
`)
s=s.replaceAll('!falling&&shelf<0','!falling')
sub('if(falling)Fall(move,step);','if(falling)Fall(move,step,down&&i==0);')
block('            else if(shelf>=0)', '                Fight(move',`            else{
                Pursuit(step);
`)
sub('if(cleared&&landLock<=0)','floorVelocity=Vector2.ClampMagnitude((pos-old)/step,walkSpeed);\n                if(OpenExit&&landLock<=0)')
sub('if(Vector2.Distance(pos,XY(hole))<1.45f){StartFall(XY(hole));break;}','if(Vector2.Distance(pos,XY(hole))<=.8125f){StartFall(hole);break;}')
block('        cam.transform.position=', '        RenderFight();',`        cam.transform.position=At(pos,depth-185f/32);
        DrawShaft();
`)
fs.writeFileSync(file,s)
