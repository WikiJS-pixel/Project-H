using System.IO;
using Game.App;
using Game.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Game.EditorTools
{
    /// <summary>
    /// Pressing Play while the scene of a place is open starts Game.unity and walks straight into that place.
    /// Every other scene plays as it always does.
    /// </summary>
    internal static class PlayFromPlace
    {
        [InitializeOnLoadMethod]
        private static void Watch()
        {
            EditorSceneManager.sceneOpened -= Opened;
            EditorSceneManager.sceneOpened += Opened;
            EditorSceneManager.newSceneCreated -= Created;
            EditorSceneManager.newSceneCreated += Created;
            EditorApplication.delayCall += Refresh;
        }

        private static void Opened(Scene scene, OpenSceneMode mode) => Refresh();
        private static void Created(Scene scene, NewSceneSetup setup, NewSceneMode mode) => Refresh();

        private static void Refresh()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var open = SceneManager.GetActiveScene().path;
            var game = AssetDatabase.LoadAssetAtPath<SceneAsset>(ProjectSetup.GameScene);
            var isPlace = game != null && open.StartsWith(PlaceLoader.Folder);
            EditorSceneManager.playModeStartScene = isPlace ? game : null;
            SessionState.SetString(GameApp.VisitKey, isPlace ? Path.GetFileNameWithoutExtension(open) : "");
        }
    }
}
