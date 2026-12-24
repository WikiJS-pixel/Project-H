using System.Linq;
using Game.World;
using UnityEditor;
using UnityEngine;

namespace Game.EditorTools
{
    /// <summary>A round handle on every point of a line, and a small square between two points that adds a new one.</summary>
    [CustomEditor(typeof(WalkLine))]
    public sealed class WalkLineEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.HelpBox("Круг: перетащить точку. Квадрат: добавить точку между двумя. Удалить точку можно в списке выше.\nЛиния соединяется с другой, если её конец касается той.", MessageType.Info);
        }

        private void OnSceneGUI()
        {
            var line = (WalkLine)target;
            var points = line.Points;
            var place = line.transform;
            Handles.color = new Color(1f, 0.75f, 0.2f);

            for (var i = 0; i < points.Length; i++)
            {
                var at = place.TransformPoint(points[i]);
                EditorGUI.BeginChangeCheck();
                var moved = Handles.FreeMoveHandle(at, HandleUtility.GetHandleSize(at) * 0.12f, Vector3.zero, Handles.CircleHandleCap);
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(line, "Move a point");
                    var changed = points.ToArray();
                    changed[i] = place.InverseTransformPoint(moved);
                    line.Points = changed;
                    EditorUtility.SetDirty(line);
                }
            }

            for (var i = 0; i + 1 < points.Length; i++)
            {
                var middle = place.TransformPoint((points[i] + points[i + 1]) / 2);
                var size = HandleUtility.GetHandleSize(middle) * 0.05f;
                if (!Handles.Button(middle, Quaternion.identity, size, size * 1.5f, Handles.DotHandleCap)) continue;
                Undo.RecordObject(line, "Add a point");
                var longer = points.ToList();
                longer.Insert(i + 1, place.InverseTransformPoint(middle));
                line.Points = longer.ToArray();
                EditorUtility.SetDirty(line);
                break;
            }
        }
    }
}
