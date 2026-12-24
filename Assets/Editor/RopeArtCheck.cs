using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class RopeArtCheck
{
    [MenuItem("Dungeon Deep/Check Rope Art Scene")]
    public static void Validate()
    {
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/RopeArtTest.unity",OpenSceneMode.Additive);
        try
        {
            var arena=System.Array.Find(scene.GetRootGameObjects(),go=>go.GetComponentInChildren<RopeArena>(true));
            var rig=arena.GetComponentInChildren<RopeArena>(true);
            if(!rig.moleArt || !rig.moleHead || !rig.loopOverride || !rig.rope ||
                rig.loopOverride.name!="MoleLoopStudy" || rig.loopOverride.filterMode!=FilterMode.Point)
                throw new System.Exception("Missing art reference or wrong filtering");
            Debug.Log("RopeArtCheck OK "+rig.loopOverride.width+"px "+rig.moleArt.name);
        }
        finally { EditorSceneManager.CloseScene(scene,true); }
    }
}
