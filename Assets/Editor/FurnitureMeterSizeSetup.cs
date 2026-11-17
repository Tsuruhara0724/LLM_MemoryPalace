using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace MemPalaceLLM.Editor
{
    // Fits locally installed replacements without distributing their mesh/material dependencies.
    public static class FurnitureMeterSizeSetup
    {
        [MenuItem("Tools/Memory Palace/Apply Meter Sizes To Installed Furniture")]
        public static void Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Stop Play Mode before sizing prefab assets.");
            var controller = typeof(MemoryPalaceExperimentController);
            var definitions = (Array)controller.GetField("GridFurnitureDefinitions",
                BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            var measure = controller.GetMethod("TryGetFurniturePrefabBounds",
                BindingFlags.Static | BindingFlags.NonPublic);
            var updated = 0;
            var missing = 0;
            foreach (var definition in definitions)
            {
                var type = definition.GetType();
                var key = (string)type.GetField("modelKey").GetValue(definition);
                var target = (Vector3)type.GetField("fallbackScale",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(definition);
                var path = "Assets/Resources/FurniturePrefabs/" + key + ".prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!FurniturePrefabAvailability.IsUsable(prefab, out _))
                {
                    missing++;
                    continue;
                }
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var current = Measure(root.transform, measure);
                    if (Vector3.Distance(current, target) < 0.001f) continue;
                    // Replacement roots use cardinal source-axis corrections. Convert the
                    // room-axis ratios back into those local scale axes without changing yaw.
                    var ratios = new Vector3(target.x / current.x, target.y / current.y, target.z / current.z);
                    var local = Quaternion.Inverse(root.transform.localRotation) * ratios;
                    var factor = new Vector3(Mathf.Abs(local.x), Mathf.Abs(local.y), Mathf.Abs(local.z));
                    root.transform.localScale = Vector3.Scale(root.transform.localScale, factor);
                    if (Vector3.Distance(Measure(root.transform, measure), target) > 0.002f)
                        throw new InvalidOperationException(key + ": source axes require manual sizing; prefab was not saved.");
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    updated++;
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            Debug.Log($"FURNITURE METER SIZES: updated {updated}; missing/unusable {missing}. No mesh/material assets imported.");
        }

        private static Vector3 Measure(Transform root, MethodInfo method)
        {
            object[] args = { root, null };
            if (!(bool)method.Invoke(null, args)) throw new InvalidOperationException("Prefab has no measurable geometry.");
            var bounds = (Bounds)args[1];
            var matrix = Matrix4x4.TRS(Vector3.zero, root.localRotation, root.localScale);
            var result = new Bounds(matrix.MultiplyPoint3x4(bounds.center), Vector3.zero);
            for (var x = 0; x < 2; x++)
            for (var y = 0; y < 2; y++)
            for (var z = 0; z < 2; z++)
                result.Encapsulate(matrix.MultiplyPoint3x4(new Vector3(
                    x == 0 ? bounds.min.x : bounds.max.x,
                    y == 0 ? bounds.min.y : bounds.max.y,
                    z == 0 ? bounds.min.z : bounds.max.z)));
            var size = result.size;
            if (size.x < 0.001f || size.y < 0.001f || size.z < 0.001f)
                throw new InvalidOperationException("Prefab bounds are degenerate.");
            return size;
        }
    }
}
