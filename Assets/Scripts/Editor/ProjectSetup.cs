using System;
using System.IO;
using System.Linq;
using Game.App;
using Game.World;
using Ink.UnityIntegration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Game.EditorTools
{
    /// <summary>
    /// Game > Set Up Project: links the data files, and makes Game.unity with its camera and interface layers.
    /// It can be run again at any time, for example after a new data file or a new spot has been added. It only adds what is missing.
    /// </summary>
    public static class ProjectSetup
    {
        private const string Story = "Assets/Data/Story/Main.ink", Content = "Assets/Data/Content", Text = "Assets/Data/Text";
        private const string Data = "Assets/Data/GameData.asset";
        private const string Layouts = "Assets/UI";
        private const string Theme = "Assets/UI/Common/Game.tss", Panel = "Assets/UI/Common/Panel.asset";
        internal const string GameScene = "Assets/Scenes/Game.unity";

        [MenuItem("Game/Set Up Project")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Say("Stop the game first.", "Сначала остановите игру."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                Remove("Assets/UI/Talk", "Assets/UI/Evening", "Assets/UI/Hands/Sugar.uxml");   // before the data is linked, or it would keep links to nothing
                MakePanel();
                GreyArt.Import();
                AssetDatabase.SaveAssets();
                GreyPeople.MakeMissing();
                LinkData();
                AssetDatabase.SaveAssets();
                GreyPlaces.MakeMissing();
                MakeScene();
                Remove("Assets/Scripts/Screens/Menu/WalkHint.cs", "Assets/Scripts/Screens/Talk", "Assets/Scripts/Screens/Evening",
                    "Assets/Scripts/Screens/Hands/SugarWork.cs", "Assets/Scripts/Screens/Hands/SugarScene.cs");
                Say("The project is set up. Press Play.", "Проект настроен. Нажмите Play.");
            }
            catch (SetupException e) { Say(e.Message, e.Russian); }
        }

        /// <summary>Stand-ins from earlier steps that something else has replaced. An archive cannot take them away.</summary>
        private static void Remove(params string[] files)
        {
            foreach (var file in files)
                if ((File.Exists(file) || Directory.Exists(file)) && AssetDatabase.DeleteAsset(file)) Debug.Log("Removed, no longer used: " + file);
        }

        private static void LinkData()
        {
            var story = AssetDatabase.LoadAssetAtPath<InkFile>(Story);
            if (story == null) throw new SetupException("Not found or not imported by the Ink plugin: " + Story, "Не найден или не импортирован плагином Ink: " + Story);
            var content = LoadTexts(Content, "*.json");
            var text = LoadTexts(Text, "*.csv");

            var people = Files(GreyPeople.Folder, "*.prefab").Select(AssetDatabase.LoadAssetAtPath<GameObject>).Where(p => p != null).ToArray();
            var layouts = Files(Layouts, "*.uxml").Select(AssetDatabase.LoadAssetAtPath<VisualTreeAsset>).Where(l => l != null).ToArray();

            var data = AssetDatabase.LoadAssetAtPath<GameData>(Data);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<GameData>();
                AssetDatabase.CreateAsset(data, Data);
            }
            data.Link(story, content, text, people, layouts);
            EditorUtility.SetDirty(data);
            Debug.Log("GameData: " + content.Length + " content files, " + text.Length + " text tables, " + people.Length + " people, " + layouts.Length + " layouts.", data);
        }

        private static TextAsset[] LoadTexts(string folder, string pattern)
        {
            var files = Files(folder, pattern).Select(AssetDatabase.LoadAssetAtPath<TextAsset>).Where(f => f != null).ToArray();
            if (files.Length == 0) throw new SetupException("There are no files in " + folder, "Нет файлов в папке " + folder);
            return files;
        }

        private static string[] Files(string folder, string pattern) => Directory.Exists(folder)
            ? Directory.GetFiles(folder, pattern, SearchOption.AllDirectories).Select(f => f.Replace('\\', '/')).OrderBy(f => f, StringComparer.Ordinal).ToArray()
            : new string[0];

        private static void MakePanel()
        {
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Theme);
            if (theme == null) throw new SetupException("Not found: " + Theme, "Не найден файл " + Theme);
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(Panel);
            if (panel == null)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panel.referenceResolution = new Vector2Int(1920, 1080);
                panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                panel.match = 0.5f;
                panel.themeStyleSheet = theme;
                AssetDatabase.CreateAsset(panel, Panel);
            }
            if (panel.themeStyleSheet == null) { panel.themeStyleSheet = theme; EditorUtility.SetDirty(panel); }
        }

        private static void MakeScene()
        {
            var exists = File.Exists(GameScene);
            if (!exists) Directory.CreateDirectory(Path.GetDirectoryName(GameScene));
            var scene = exists ? EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single) : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Only now: changing the scene unloads every asset it does not use, and a reference taken earlier would be empty.
            var data = AssetDatabase.LoadAssetAtPath<GameData>(Data);
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(Panel);
            if (data == null) throw new SetupException("Could not load " + Data, "Не удалось загрузить " + Data);
            if (panel == null) throw new SetupException("Could not load " + Panel, "Не удалось загрузить " + Panel);

            var eye = Find<Camera>(scene);
            if (eye == null)
            {
                eye = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>();
                eye.orthographic = true;
                eye.clearFlags = CameraClearFlags.SolidColor;
                eye.backgroundColor = new Color(0.10f, 0.09f, 0.08f);
                eye.transform.position = new Vector3(0, 0, -10);
                eye.gameObject.AddComponent<AudioListener>();
            }
            var follow = eye.GetComponent<FollowCamera>();
            if (follow == null)
            {
                follow = eye.gameObject.AddComponent<FollowCamera>();
                eye.orthographicSize = 3.4f;
            }
            var alexei = MakeAlexei(scene, eye);

            var app = Find<GameApp>(scene);
            if (app == null) app = new GameObject("App").AddComponent<GameApp>();
            app.Link(data, Layer(scene, panel, "World", 0), Layer(scene, panel, "Dialogue", 10), Layer(scene, panel, "Screens", 20),
                Layer(scene, panel, "Menu", 30), Layer(scene, panel, "Developer", 100));
            var places = app.GetComponent<PlaceLoader>();
            if (places == null) places = app.gameObject.AddComponent<PlaceLoader>();
            places.Link(alexei.GetComponent<Walker>(), follow);
            var stage = app.GetComponent<World.Stage>();
            if (stage == null) stage = app.gameObject.AddComponent<World.Stage>();
            stage.Link(alexei.GetComponent<PlayerControl>(), eye);
            var loop = app.GetComponent<GameLoop>();
            if (loop == null) loop = app.gameObject.AddComponent<GameLoop>();
            loop.Link(places, alexei.GetComponent<PlayerControl>(), stage);
            app.Link(places, alexei.GetComponent<PlayerControl>(), stage, loop);
            EditorUtility.SetDirty(loop);
            EditorUtility.SetDirty(places);
            EditorUtility.SetDirty(stage);
            EditorUtility.SetDirty(app);
            var missing = app.Missing();
            if (missing != null) throw new SetupException("Still not linked: " + missing, "Осталось не связано: " + missing);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, GameScene)) throw new SetupException("Could not save " + GameScene, "Не удалось сохранить " + GameScene);

            // The game starts with the first scene of the list, and can only load places that are in it.
            var ours = new[] { GameScene }.Concat(Directory.GetFiles(PlaceLoader.Folder, "*.unity").Select(f => f.Replace('\\', '/')).OrderBy(f => f, StringComparer.Ordinal)).ToList();
            EditorBuildSettings.scenes = ours.Select(p => new EditorBuildSettingsScene(p, true)).Concat(EditorBuildSettings.scenes.Where(s => !ours.Contains(s.path))).ToArray();
        }

        private static GameObject MakeAlexei(Scene scene, Camera eye)
        {
            var walker = Find<Walker>(scene);
            var alexei = walker != null ? walker.gameObject : new GameObject("Alexei");
            if (walker == null)
            {
                walker = alexei.AddComponent<Walker>();
                walker.Figure = GreyArt.Figure(alexei.transform).transform;
            }
            var control = alexei.GetComponent<PlayerControl>();
            if (control == null) control = alexei.AddComponent<PlayerControl>();
            control.Link(walker, eye);
            EditorUtility.SetDirty(walker);
            EditorUtility.SetDirty(control);
            return alexei;
        }

        private static UIDocument Layer(Scene scene, PanelSettings panel, string name, int order)
        {
            var objectName = "UI " + name;
            var document = scene.GetRootGameObjects().Where(o => o.name == objectName).Select(o => o.GetComponent<UIDocument>()).FirstOrDefault(d => d != null);
            if (document == null) document = new GameObject(objectName).AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.sortingOrder = order;
            EditorUtility.SetDirty(document);
            return document;
        }

        private static T Find<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().Select(o => o.GetComponentInChildren<T>(true)).FirstOrDefault(c => c != null);

        private static void Say(string english, string russian)
        {
            Debug.Log("Game > Set Up Project: " + english);
            EditorUtility.DisplayDialog("Game > Set Up Project", russian + "\n\n" + english, "OK");
        }

        internal sealed class SetupException : Exception
        {
            public string Russian { get; }
            public SetupException(string message, string russian) : base(message) { Russian = russian; }
        }
    }
}
