using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>Boxes in shades of grey, for building places before there is any art.</summary>
    internal static class GreyArt
    {
        private const string White = "Assets/Art/Common/white.png", Unlit = "Assets/Art/Common/Unlit.mat";

        /// <summary>Makes sure the white square is a sprite one unit wide, and that there is a material that needs no light.</summary>
        public static void Import()
        {
            var importer = AssetImporter.GetAtPath(White) as TextureImporter;
            if (importer == null) throw new ProjectSetup.SetupException("Not found: " + White, "Не найден файл " + White);
            if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single || importer.spritePixelsPerUnit != 8)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 8;
                importer.filterMode = FilterMode.Point;
                importer.SaveAndReimport();
            }

            if (AssetDatabase.LoadAssetAtPath<Material>(Unlit) != null) return;
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            AssetDatabase.CreateAsset(new Material(shader), Unlit);
        }

        /// <summary>A box from one corner to the other. A higher order is closer to the player.</summary>
        public static GameObject Box(Transform parent, string name, float left, float bottom, float right, float top, float grey, int order)
        {
            var box = new GameObject(name);
            box.transform.SetParent(parent, false);
            box.transform.localPosition = new Vector3((left + right) / 2, (bottom + top) / 2, 0);
            box.transform.localScale = new Vector3(right - left, top - bottom, 1);
            var picture = box.AddComponent<SpriteRenderer>();
            picture.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(White);
            picture.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Unlit);
            picture.color = new Color(grey, grey, grey);
            picture.sortingOrder = order;
            return box;
        }

        /// <summary>Alexei until step 21: a plain figure with a cap and a rifle, so that one sees which way he faces. His feet are at zero.</summary>
        public static GameObject Figure(Transform parent)
        {
            var figure = new GameObject("Figure");
            figure.transform.SetParent(parent, false);
            var t = figure.transform;
            Box(t, "Rifle", -0.24f, 0.55f, -0.18f, 1.95f, 0.30f, 50);
            Box(t, "Legs", -0.15f, 0, 0.15f, 0.85f, 0.62f, 51);
            Box(t, "Coat", -0.22f, 0.65f, 0.22f, 1.42f, 0.78f, 52);
            Box(t, "Head", -0.12f, 1.44f, 0.13f, 1.72f, 0.92f, 53);
            Box(t, "Cap", -0.15f, 1.66f, 0.15f, 1.80f, 0.50f, 54);
            Box(t, "Peak", 0.12f, 1.64f, 0.27f, 1.69f, 0.50f, 54);
            return figure;
        }
    }
}
