using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace MemPalaceLLM.Editor
{
    public static class FurnitureMetricScaleChecks
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [MenuItem("Tools/Memory Palace/Check Furniture Meter Scale")]
        public static void Run()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Run outside Play Mode.");
            var root = new GameObject("Furniture meter checks") { hideFlags = HideFlags.HideAndDontSave };
            var checks = 0;
            void Expect(bool pass, string message)
            {
                if (!pass) throw new InvalidOperationException(message);
                checks++;
            }
            try
            {
                var controller = root.AddComponent<MemoryPalaceExperimentController>();
                object Call(string method, params object[] args) => typeof(MemoryPalaceExperimentController)
                    .GetMethod(method, Private).Invoke(controller, args);
                var definitions = (Array)typeof(MemoryPalaceExperimentController).GetField(
                    "GridFurnitureDefinitions", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
                var measuredBounds = typeof(MemoryPalaceExperimentController).GetMethod(
                    "TryGetFurniturePrefabBounds", BindingFlags.Static | BindingFlags.NonPublic);
                var floor = new HashSet<Vector2Int>();
                for (var x = -6; x < 6; x++)
                for (var z = -3; z < 3; z++) floor.Add(new Vector2Int(x, z));

                foreach (var definition in definitions)
                {
                    var type = definition.GetType();
                    var key = (string)type.GetField("modelKey").GetValue(definition);
                    var size = (Vector3)type.GetProperty("scale").GetValue(definition);
                    // The collaboration snapshot deliberately omits dependent commercial models.
                    // Check installed geometry when present and exercise meter-size fallbacks otherwise.
                    GameObject instance = null;
                    var prefab = Resources.Load<GameObject>("FurniturePrefabs/" + key);
                    if (FurniturePrefabAvailability.IsUsable(prefab, out _))
                    {
                        instance = UnityEngine.Object.Instantiate(prefab, root.transform);
                        instance.transform.localPosition = Vector3.zero;
                        object[] boundsArgs = { root.transform, null };
                        Expect((bool)measuredBounds.Invoke(null, boundsArgs), key + " has geometry.");
                        var actual = ((Bounds)boundsArgs[1]).size;
                        Expect(Vector3.Distance(size, actual) < 0.002f, key + " preview matches authored geometry: " + size + " / " + actual);
                    }
                    var footprint = (Vector2Int)Call("GetGridFurnitureFootprint", definition, 0);
                    var rotated = (Vector2Int)Call("GetGridFurnitureFootprint", definition, 90);
                    Expect(footprint.x >= size.x - 0.001f && footprint.y >= size.z - 0.001f, key + " fits its reserved meter cells.");
                    Expect(rotated.x == footprint.y && rotated.y == footprint.x, key + " rotates its reservation.");
                    if (key == "bed") Expect(Mathf.Abs(size.z - 1.8f) < 0.001f, "Bed total length is 1.8 m.");
                    if (key == "desk") Expect(Mathf.Abs(size.y - 0.75f) < 0.001f, "Desk height is 0.75 m.");
                    if (key == "chair") Expect(Mathf.Abs(size.x - 0.7f) < 0.001f, "Chair width is 0.7 m.");
                    if (key == "bathtub") Expect(Mathf.Abs(size.x - 2.5f) < 0.001f, "Bathtub length is 2.5 m.");
                    if (key == "toilet") Expect(Mathf.Abs(size.y - 1.6f) < 0.001f, "Toilet height is 1.6 m.");

                    if (type.GetField("snapType").GetValue(definition).ToString() == "Floor")
                    {
                        var preview = Call("BuildGridFurniturePlacement", definition, 0, 0, 0, -1, floor);
                        var previewType = preview.GetType();
                        Expect((bool)previewType.GetField("isValid").GetValue(preview), key + " places inside floor.");
                        var center = (Vector3)previewType.GetField("position").GetValue(preview);
                        Expect(Mathf.Abs(center.y - size.y * 0.5f - 0.06f) < 0.001f, key + " rests on floor surface.");
                        var invalid = Call("BuildGridFurniturePlacement", definition, 7, 0, 90, -1, floor);
                        Expect(!(bool)previewType.GetField("isValid").GetValue(invalid), key + " rejects outside room.");
                        var invalidPosition = (Vector3)previewType.GetField("position").GetValue(invalid);
                        Expect(invalidPosition.x >= 7 && invalidPosition.y > 0, key + " invalid preview stays at hovered location.");
                    }
                    if (instance != null) UnityEngine.Object.DestroyImmediate(instance);
                }

                var foot = (Transform)Call("CreateVrWalkingFoot", "MeasuredFoot", root.transform);
                var shoe = foot.Find("Shoe");
                var toe = foot.Find("Toe");
                var combined = new Bounds(shoe.localPosition, shoe.localScale);
                combined.Encapsulate(new Bounds(toe.localPosition, toe.localScale));
                Expect(Vector3.Distance(combined.size, new Vector3(0.10f, 0.07f, 0.26f)) < 0.001f,
                    "Shoe and toe combined measure 10 x 7 x 26 cm.");
                Expect(Mathf.Abs(combined.min.y) < 0.001f, "Shoe sole touches the floor.");
                Expect(foot.GetComponentsInChildren<Collider>().Length == 0, "Decorative feet do not block movement.");
                Debug.Log("FURNITURE METER SCALE CHECKS PASSED: " + checks + "; prefabs, rotated grid reservations, floor alignment, invalid previews, and feet.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
