using System.IO;
using System.Linq;
using Game.World;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>
    /// Makes a grey figure for everybody in people.json who has no prefab yet. A prefab that exists is never touched,
    /// so real art can replace a figure at any time, one person after another.
    /// </summary>
    internal static class GreyPeople
    {
        public const string Folder = "Assets/Art/People/";
        private const string People = "Assets/Data/Content/people.json";

        private enum Look { Man, Guard, Woman, Nun }

        /// <summary>Whoever is not here is a man of 1.75 metres.</summary>
        private static (Look Look, float Height, float Grey) LookOf(string id)
        {
            switch (id)
            {
                case "nicholas": return (Look.Man, 1.70f, 0.72f);
                case "alexandra": return (Look.Woman, 1.70f, 0.60f);
                case "olga": return (Look.Woman, 1.64f, 0.84f);
                case "tatiana": return (Look.Woman, 1.72f, 0.80f);
                case "maria": return (Look.Woman, 1.68f, 0.86f);
                case "anastasia": return (Look.Woman, 1.54f, 0.90f);
                case "tsarevich": return (Look.Man, 1.40f, 0.86f);
                case "botkin": return (Look.Man, 1.80f, 0.45f);
                case "demidova": return (Look.Woman, 1.74f, 0.55f);
                case "trupp": return (Look.Man, 1.85f, 0.50f);
                case "darya": return (Look.Woman, 1.58f, 0.52f);
                case "agafya": return (Look.Woman, 1.56f, 0.46f);
                case "evdokia": return (Look.Woman, 1.62f, 0.50f);
                case "nyura": return (Look.Woman, 1.60f, 0.62f);
                case "varvara": return (Look.Nun, 1.64f, 0.30f);
                case "lady": return (Look.Woman, 1.66f, 0.74f);
                case "girl": return (Look.Woman, 1.30f, 0.88f);
                case "sednev": return (Look.Man, 1.42f, 0.80f);
                case "senka": return (Look.Guard, 1.68f, 0.66f);
                case "matvei": return (Look.Guard, 1.78f, 0.58f);
                case "fyodor": return (Look.Guard, 1.76f, 0.62f);
                case "avdeev": return (Look.Guard, 1.74f, 0.54f);
                case "yurovsky": return (Look.Guard, 1.72f, 0.34f);
                case "cheka_man": return (Look.Guard, 1.76f, 0.34f);
                case "convoy": return (Look.Guard, 1.76f, 0.56f);
                default: return (Look.Man, 1.75f, 0.60f);
            }
        }

        public static void MakeMissing()
        {
            Directory.CreateDirectory(Folder);
            var missing = JArray.Parse(File.ReadAllText(People)).Select(p => (string)p["id"]).Where(id => !File.Exists(Folder + id + ".prefab")).ToList();
            if (missing.Count == 0) return;

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);   // a table to build on
            foreach (var id in missing) Make(id);
            Debug.Log("Grey figures made: " + missing.Count);
        }

        private static void Make(string id)
        {
            var (look, height, grey) = LookOf(id);
            var actor = new GameObject(id).AddComponent<Actor>();
            var figure = new GameObject("Figure").transform;
            figure.SetParent(actor.transform, false);
            actor.Figure = figure;
            actor.Height = height;

            // Shoulders, waist and head keep their share of the height.
            float shoulders = height * 0.82f, waist = height * 0.50f, chin = height * 0.84f;
            var dress = look == Look.Woman || look == Look.Nun;
            if (dress)
            {
                GreyArt.Box(figure, "Hem", -0.27f, 0, 0.27f, waist * 0.55f, grey * 0.92f, 41);
                GreyArt.Box(figure, "Skirt", -0.22f, waist * 0.5f, 0.22f, waist, grey * 0.92f, 41);
                GreyArt.Box(figure, "Bodice", -0.17f, waist, 0.17f, shoulders, grey, 42);
            }
            else
            {
                GreyArt.Box(figure, "Legs", -0.14f, 0, 0.14f, waist, grey * 0.8f, 41);
                GreyArt.Box(figure, "Jacket", -0.21f, waist * 0.8f, 0.21f, shoulders, grey, 42);
            }
            GreyArt.Box(figure, "Head", -0.11f, chin, 0.12f, height, 0.93f, 43);
            GreyArt.Box(figure, "Nose", 0.12f, chin + (height - chin) * 0.4f, 0.16f, chin + (height - chin) * 0.6f, 0.93f, 43);
            if (look == Look.Guard) GreyArt.Box(figure, "Cap", -0.14f, height - 0.08f, 0.20f, height + 0.03f, 0.28f, 44);
            if (look == Look.Woman) GreyArt.Box(figure, "Hair", -0.14f, chin + 0.04f, -0.03f, height + 0.03f, 0.38f, 44);
            if (look == Look.Nun) GreyArt.Box(figure, "Veil", -0.16f, shoulders - 0.1f, 0.0f, height + 0.04f, 0.18f, 44);

            PrefabUtility.SaveAsPrefabAsset(actor.gameObject, Folder + id + ".prefab");
            Object.DestroyImmediate(actor.gameObject);
        }
    }
}
