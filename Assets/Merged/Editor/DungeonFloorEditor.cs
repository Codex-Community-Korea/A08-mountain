using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// Scene visibility only. Isolation never changes the serialized active state.
public sealed class DungeonFloorEditor : EditorWindow
{
    [MenuItem("Tools/DungeonDeep/Floor Editor")]
    static void Open()
    {
        var window=GetWindow<DungeonFloorEditor>("Dungeon Floors");
        window.minSize=new Vector2(290,420);
        window.Show();
    }

    void OnGUI()
    {
        var root=GameObject.Find("/Dungeon Floors");
        if(!root || EditorSceneManager.GetActiveScene().name!="MergedDungeon" || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorGUILayout.HelpBox("플레이를 종료하고 MergedDungeon 씬을 여세요.",MessageType.Info);
            return;
        }
        EditorGUILayout.LabelField("층 선택",EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("바닥 또는 벽을 선택하면 해당 층만 보입니다. Tile Palette로 칠한 뒤 씬을 저장하세요.",MessageType.None);
        foreach(Transform layer in root.transform)
        {
            using(new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(layer.name,GUILayout.Width(68));
                if(GUILayout.Button("바닥"))Focus(layer,"Floor");
                if(GUILayout.Button("벽"))Focus(layer,"Masonry");
                if(GUILayout.Button("층 전체"))Focus(layer,null);
            }
        }
        EditorGUILayout.Space();
        if(GUILayout.Button("전체 층 다시 보기",GUILayout.Height(28)))
        {
            SceneVisibilityManager.instance.ExitIsolation();
            Selection.activeGameObject=root;
            SceneView.lastActiveSceneView?.FrameSelected();
        }
    }

    static void Focus(Transform layer,string child)
    {
        var visibility=SceneVisibilityManager.instance;
        visibility.ExitIsolation();
        visibility.Isolate(layer.gameObject,true);
        var selected=child==null?layer:layer.Find(child);
        Selection.activeGameObject=selected?selected.gameObject:layer.gameObject;
        var view=SceneView.lastActiveSceneView;
        if(!view)return;
        var bounds=layer.Find("Floor").GetComponent<TilemapRenderer>().bounds;
        view.in2DMode=true;
        view.LookAt(bounds.center,Quaternion.identity,Mathf.Max(15,bounds.extents.magnitude*1.08f),true);
        view.Repaint();
    }
}

