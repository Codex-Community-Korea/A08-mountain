#if UNITY_EDITOR
using System.Linq;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public sealed partial class DescentRun {
    [System.Serializable] class PartSpec { public string key,floor;public float x,y;public int count;public bool room; }
    [System.Serializable] class Plan { public PartSpec[] parts; }
    [MenuItem("Dungeon Deep/Author Descent Objects #F7")]
    static void AuthorScene(){
        var scene=EditorSceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode||scene.isDirty||scene.path!="Assets/Scenes/IncrementalDescent.unity")return;
        var run=FindAnyObjectByType<DescentRun>();
        if(!run||run.canvas||run.transform.Find("B01/Main Room"))return;
        var specs=JsonUtility.FromJson<Plan>(File.ReadAllText("Design/Descent/sections.json")).parts;
        foreach(var set in specs.GroupBy(p=>p.floor))run.AuthorFloor(run.transform.Find(set.Key),set.ToArray());
        run.AuthorFloor(run.transform.Find("Camp"),new PartSpec[0]);
        run.AuthorFloor(run.transform.Find("Practice"),new PartSpec[0]);
        run.cam=new GameObject("Descent Camera",typeof(AudioListener)).AddComponent<Camera>();
        run.cam.tag="MainCamera";run.cam.fieldOfView=100;run.cam.farClipPlane=68;run.cam.nearClipPlane=.06f;
        run.cam.clearFlags=CameraClearFlags.SolidColor;run.cam.backgroundColor=new Color(.063f,.054f,.096f);
        run.cam.transform.position=run.transform.Find("Camp").GetComponentsInChildren<Transform>().First(t=>t.name=="Spawn").position-Vector3.forward*(185f/32);
        var root=new GameObject("Interface",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        run.canvas=root.GetComponent<Canvas>();run.canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution=new Vector2(1152,720);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
        run.AuthorUI();
        EditorSceneManager.MarkSceneDirty(scene);
        if(EditorSceneManager.SaveScene(scene))Debug.Log("Descent scene objects saved");
    }
    static Transform Group(Transform parent,string label,Vector2 xy){
        var t=new GameObject(label).transform;t.SetParent(parent,false);t.localPosition=xy;return t;
    }
    void AuthorFloor(Transform level,PartSpec[] specs){
        var all=level.Cast<Transform>().ToArray();
        var geo=all.Where(t=>t.name=="Stratum"||t.name=="Passage"||t.name=="Room").ToArray();
        var originals=all.Where(t=>t.name=="CaveSurface"||t.name=="StackWall").ToArray();
        var rooms=new System.Collections.Generic.List<Transform>();
        int at=0;
        foreach(var p in specs){
            var group=Group(level,p.room?(at==0?"Main Room":"Side Room "+rooms.Count):"Corridor "+rooms.Count,new Vector2(p.x,p.y));
            if(p.room)rooms.Add(group);
            var surface=Group(group,"Walkable",Vector2.zero);
            for(int n=0;n<p.count;n++)geo[at++].SetParent(surface,true);
            var wall=Group(group,"Walls",Vector2.zero);
            for(int j=0;j<originals.Length;j++){
                int layer=j==0?0:j<=6?1:j<=11?2:j<=17?3:4;
                var piece=Instantiate(originals[j],j==0?group:wall,false);
                piece.name=j==0?"Floor":"Wall "+j;
                piece.localPosition=new Vector3(0,0,originals[j].localPosition.z);
                var sr=piece.GetComponent<SpriteRenderer>();
                sr.sprite=AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Descent/Sections/{p.key}{layer}.png");
                if(!sr.sprite)throw new System.Exception(p.key);
            }
        }
        if(specs.Length>0&&at!=geo.Length)throw new System.Exception(level.name);
        if(rooms.Count==0){
            var room=Group(level,"Main Room",geo[0].localPosition);
            rooms.Add(room);
            foreach(var t in all.Where(t=>t.name=="Stratum"||t.name=="Ground"||t.name=="Rampart"||t.name=="Backing"))t.SetParent(room,true);
        }
        Transform NearestRoom(Transform t)=>rooms.OrderBy(g=>(XY(g)-XY(t)).sqrMagnitude).First();
        var holes=all.Where(t=>t.name.StartsWith("Drop_")||t.name=="PracticeDrop").ToArray();
        foreach(var hole in holes){
            var shaft=Group(NearestRoom(hole),"Shaft "+hole.name,Vector2.zero);
            shaft.position=hole.position;hole.SetParent(shaft,true);
            foreach(var t in all.Where(t=>t.name=="Strata"||t.name=="Outcrop"||t.name=="Sign"))
                if(holes.OrderBy(h=>(XY(h)-XY(t)).sqrMagnitude).First()==hole)t.SetParent(shaft,true);
        }
        foreach(var t in all)if(t.parent==level&&t.name!="Bedrock"&&!originals.Contains(t)){
            t.SetParent(NearestRoom(t),true);
        }
        foreach(var t in originals)DestroyImmediate(t.gameObject);
    }
}
#endif
