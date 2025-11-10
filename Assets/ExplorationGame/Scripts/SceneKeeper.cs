#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;


namespace MyProject
{
    public static class SceneKeeper
    {
        [MenuItem("MyProject/SceneKeeper/HubScene")]
        private static void OpenScene1()
        {
            EditorSceneManager.OpenScene("Assets/ExplorationGame/AndroidExploration/Scene/Hub.unity");
        }
        
        [MenuItem("MyProject/SceneKeeper/GameScene")]
        private static void OpenScene2()
        {
            EditorSceneManager.OpenScene("Assets/ExplorationGame/AndroidExploration/Scene/ExplorationGameScene.unity");
        }
    }
}
#endif
