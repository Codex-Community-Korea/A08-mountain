#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using static UnityEngine.Mathf;

public sealed partial class DescentRun {
    [MenuItem("Dungeon Deep/Place opening shaft #F4")]
    static void PlaceOpening(){
        var scene=EditorSceneManager.GetActiveScene();
        var run=FindAnyObjectByType<DescentRun>();
        if(!run||run.openingShaft||scene.isDirty||Application.isPlaying||scene.path!="Assets/Scenes/IncrementalDescent.unity")return;
        var spawn=run.transform.Find("Camp").GetComponentsInChildren<Transform>(true).Single(t=>t.name=="Spawn");
        var root=Group(spawn,"Opening Shaft",Vector2.zero);
        root.localPosition=Vector3.back*36;
        for(int i=0;i<93;i++){
            var t=Group(root,"Opening rock "+i,Vector2.zero);
            t.localPosition=Vector3.forward*(i*.375f-4.75f);
            var r=t.gameObject.AddComponent<SpriteRenderer>();
            int slice=i%32;
            r.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Descent/Art/BoreStone"+(slice==0?"":slice.ToString())+".png");
            if(!r.sprite)throw new System.Exception(t.name);
            r.sortingOrder=Max(-20,-1-i/4);
        }
        root.gameObject.SetActive(false);
        run.openingShaft=root;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    [MenuItem("Dungeon Deep/Update Descent preview #F6")]
    static void PreviewLight(){
        var scene=EditorSceneManager.GetActiveScene();
        var run=FindAnyObjectByType<DescentRun>();
        if(!run||!run.canvas||scene.isDirty||Application.isPlaying||scene.path!="Assets/Scenes/IncrementalDescent.unity")return;
        foreach(Transform floor in run.transform){
            var layer=new Layer{root=floor};
            foreach(var r in floor.GetComponentsInChildren<SpriteRenderer>(true))
                if(r.name=="Strata")layer.tint.Add((r,Color.white,true));
            layer.Light(layer.Depth);
        }
        run.threats.text="";run.practiceHint.enabled=false;
        run.fallBar.transform.parent.gameObject.SetActive(false);
        run.hintLabel.text="왼쪽은 연습 · 오른쪽은 탐사";
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    [MenuItem("Dungeon Deep/Edit Descent #F5")]
    static void EditScene(){
        var run=FindAnyObjectByType<DescentRun>();
        if(run&&!Application.isPlaying&&run.canvas){
            Selection.activeGameObject=run.gameObject;
            ShowFloor(run,run.transform.Find("Camp"));
        }
    }
    static void ShowFloor(DescentRun run,Transform target){
        var views=SceneVisibilityManager.instance;
        foreach(Transform floor in run.transform){
            if(!target||floor==target)views.Show(floor.gameObject,true);
            else views.Hide(floor.gameObject,true);
        }
        var view=SceneView.lastActiveSceneView;
        if(!view||!target)return;
        var bounds=new Bounds(target.Find("Main Room").position,Vector3.one);
        foreach(var renderer in target.GetComponentsInChildren<SpriteRenderer>())
            if(renderer.name=="Floor"||renderer.name=="Ground")bounds.Encapsulate(renderer.bounds);
        view.Focus();view.LookAt(bounds.center,Quaternion.identity,Max(bounds.size.x,bounds.size.y)*.68f,true);
    }
    [CustomEditor(typeof(DescentRun))]
    sealed class LayoutInspector : Editor {
        public override void OnInspectorGUI(){
            var run=(DescentRun)target;
            if(!Application.isPlaying&&run.canvas){
                EditorGUILayout.LabelField("Scene view · Map",EditorStyles.boldLabel);
                var levels=run.transform.Cast<Transform>().OrderBy(t=>t.position.z).ToArray();
                int selected=GUILayout.SelectionGrid(-1,levels.Select(t=>t.name).ToArray(),3);
                if(selected>=0)ShowFloor(run,levels[selected]);
                if(GUILayout.Button("Show all floors"))ShowFloor(run,null);
                EditorGUILayout.LabelField("Interface",EditorStyles.boldLabel);
                var pages=new[]{run.titlePage,run.hud,run.store,run.bench,run.result};
                int page=GUILayout.SelectionGrid(-1,pages.Select(t=>t.name).ToArray(),2);
                int weapon=GUILayout.SelectionGrid(-1,Tools.Take(3).ToArray(),3);
                if(weapon>=0)page=3;
                if(page>=0){
                    void Toggle(Transform obj,bool on){
                        Undo.RecordObject(obj.gameObject,"Preview interface");
                        obj.gameObject.SetActive(on);
                    }
                    foreach(var t in pages)Toggle(t,t==pages[page]);
                    if(page==3){
                        Undo.RecordObject(run.board.content,"Frame skill tree");
                        run.board.content.anchoredPosition=weapon<0?Vector2.zero:-run.trees[weapon].nodes[0].Position;
                    }
                    Canvas.ForceUpdateCanvases();
                    var view=SceneView.lastActiveSceneView;
                    if(view){
                        view.Focus();
                        view.LookAt(pages[page].position,Quaternion.identity,460*run.canvas.scaleFactor,true);
                    }
                    EditorGUIUtility.PingObject(pages[page].gameObject);
                }
            }
            DrawDefaultInspector();
        }
    }
}
#endif
