using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace MemPalaceLLM.Editor
{
    public sealed class BirdViewWindow : EditorWindow
    {
        [SerializeField] private BirdViewRecording cached = new();
        [SerializeField] private string sessionLabel = "Live session";
        [SerializeField] private bool followLive = true;
        [SerializeField] private float replayTime;
        [SerializeField] private BirdViewDisplayOptions display = new();
        [SerializeField] private List<FurnitureGazeSummary> gazeTotals = new();
        [SerializeField] private string gazeSessionId;
        [SerializeField] private int selectedTab;
        private Vector2 gazeScroll;
        private MemoryPalaceExperimentController controller;
        private bool playing;
        private double previousEditorTime;

        [MenuItem("Tools/Memory Palace/BirdView")]
        public static void Open()
        {
            var window = GetWindow<BirdViewWindow>("BirdView");
            window.minSize = new Vector2(620, 500);
            window.Show();
        }

        private void OnInspectorUpdate() => Repaint();
        private void Update()
        {
            var now = EditorApplication.timeSinceStartup;
            if (playing && !followLive)
            {
                replayTime = Mathf.Min((float)cached.durationSeconds, replayTime + (float)(now - previousEditorTime));
                if (replayTime >= cached.durationSeconds) playing = false;
                Repaint();
            }
            previousEditorTime = now;
        }

        private void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                var live = GUILayout.Toggle(followLive, "Live", EditorStyles.toolbarButton, GUILayout.Width(45));
                if (live != followLive)
                {
                    if (!live)
                    {
                        cached = JsonUtility.FromJson<BirdViewRecording>(JsonUtility.ToJson(cached));
                        gazeTotals = CopyGazeTotals();
                        gazeSessionId = controller != null ? controller.ResearchSessionId : gazeSessionId;
                    }
                    followLive = live;
                    playing = false;
                }
                if (GUILayout.Button("Load session JSON", EditorStyles.toolbarButton, GUILayout.Width(125))) LoadSession();
                using (new EditorGUI.DisabledScope(selectedTab == 0 ? !cached.started : CurrentGazeTotals.Count == 0))
                    if (GUILayout.Button(selectedTab == 0 ? "Save SVG" : "Save totals CSV", EditorStyles.toolbarButton, GUILayout.Width(105)))
                    {
                        if (selectedTab == 0) SaveSvg(); else SaveGazeTotals();
                    }
                GUILayout.FlexibleSpace();
                GUILayout.Label(sessionLabel, EditorStyles.miniLabel);
            }
            if (followLive)
            {
                playing = false;
                if (controller == null) controller = FindFirstObjectByType<MemoryPalaceExperimentController>();
                if (controller != null)
                {
                    cached = controller.BirdViewData;
                    replayTime = (float)cached.durationSeconds;
                    sessionLabel = controller.IsBirdViewRecording ? "Recording" : "Recorded session";
                }
            }
            selectedTab = GUILayout.Toolbar(selectedTab, new[] { "Trajectory", "Furniture gaze totals" });
            if (selectedTab == 1) { DrawGazeTotals(); return; }
            display.roundFilter = (BirdViewRoundFilter)GUILayout.Toolbar((int)display.roundFilter,
                new[] { "Total view", "Round 1 · Furniture", "Round 2 · Spanish" });
            if (cached.started && !BirdViewDrawing.HasRoundLabels(cached))
                EditorGUILayout.HelpBox("This recording has no round labels. Total view remains available; individual rounds cannot be inferred reliably.", MessageType.Info);
            using (new EditorGUILayout.HorizontalScope())
            {
                display.simplifyPath = GUILayout.Toggle(display.simplifyPath, "Clean path", GUILayout.Width(88));
                display.showArrows = GUILayout.Toggle(display.showArrows, "Arrows", GUILayout.Width(68));
                display.namesOnMap = GUILayout.Toggle(display.namesOnMap, "Names on map", GUILayout.Width(110));
                GUILayout.FlexibleSpace();
                var range = display.recentSeconds == 30 ? 1 : display.recentSeconds == 60 ? 2 : 0;
                range = EditorGUILayout.Popup(range, new[] { "Full route", "Last 30 seconds", "Last 60 seconds" }, GUILayout.Width(135));
                display.recentSeconds = range == 1 ? 30 : range == 2 ? 60 : 0;
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(followLive || cached.samples.Count == 0))
                {
                    if (GUILayout.Button(playing ? "Pause" : "Replay", GUILayout.Width(60)))
                    {
                        if (!playing && replayTime >= cached.durationSeconds) replayTime = 0;
                        playing = !playing;
                        previousEditorTime = EditorApplication.timeSinceStartup;
                    }
                    replayTime = EditorGUILayout.Slider(replayTime, 0, Mathf.Max(0.01f, (float)cached.durationSeconds));
                }
                GUILayout.Label("s", GUILayout.Width(14));
            }
            if (!cached.started)
                EditorGUILayout.HelpBox("Enter the VR room to start recording. This researcher window is not shown in the headset. You can also load an exported session JSON.", MessageType.Info);

            var area = GUILayoutUtility.GetRect(100, 100, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type != EventType.Repaint) return;
            GUI.BeginClip(area);
            Handles.BeginGUI();
            BirdViewDrawing.Draw(new EditorCanvas(), cached, area.width, area.height,
                followLive || replayTime >= cached.durationSeconds ? double.PositiveInfinity : replayTime, display);
            Handles.EndGUI();
            GUI.EndClip();
        }

        private void LoadSession()
        {
            var path = EditorUtility.OpenFilePanel("Load exported experiment session", Path.Combine(Application.dataPath, "..", "ExperimentExports"), "json");
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                LoadRecording(path);
            }
            catch (Exception error) { EditorUtility.DisplayDialog("BirdView", error.Message, "OK"); }
        }

        public void LoadRecording(string path)
        {
            var export = JsonUtility.FromJson<ExperimentSessionExport>(File.ReadAllText(path));
            if (export?.birdView == null || !export.birdView.started || export.birdView.layout == null || export.birdView.samples == null)
                throw new InvalidDataException("This session does not contain a BirdView recording.");
            cached = export.birdView;
            if (!BirdViewDrawing.HasRoundLabels(cached)) display.roundFilter = BirdViewRoundFilter.All;
            gazeSessionId = export.sessionId;
            gazeTotals = FurnitureGazeRecorder.CalculateTotals(export.furnitureGazeSummaries, export.furnitureGazeSegments);
            // A segments-only archive still has named furniture in its layout, including unseen items.
            foreach (var item in cached.layout)
            {
                if (item.kind != "furniture") continue;
                var row = gazeTotals.Find(value => string.Equals(value.anchorId, item.id, StringComparison.OrdinalIgnoreCase));
                if (row == null) gazeTotals.Add(new FurnitureGazeSummary { anchorId = item.id, furnitureLabel = item.label });
                else if (string.IsNullOrEmpty(row.furnitureLabel) || row.furnitureLabel == row.anchorId) row.furnitureLabel = item.label;
            }
            sessionLabel = export.sessionId ?? Path.GetFileNameWithoutExtension(path);
            replayTime = (float)cached.durationSeconds;
            followLive = playing = false;
            EditorUtility.SetDirty(this);
            Repaint();
        }

        private void SaveSvg()
        {
            var path = EditorUtility.SaveFilePanel("Save BirdView", "", "birdview.svg", "svg");
            if (!string.IsNullOrEmpty(path))
                File.WriteAllText(path, BirdViewDrawing.BuildSvg(cached, sessionLabel,
                    followLive || replayTime >= cached.durationSeconds ? double.PositiveInfinity : replayTime, display));
        }

        private IReadOnlyList<FurnitureGazeSummary> CurrentGazeTotals => followLive && controller != null
            ? controller.FurnitureGazeSummaries : gazeTotals;

        private List<FurnitureGazeSummary> CopyGazeTotals()
        {
            var result = new List<FurnitureGazeSummary>();
            foreach (var row in CurrentGazeTotals)
                result.Add(JsonUtility.FromJson<FurnitureGazeSummary>(JsonUtility.ToJson(row)));
            return result;
        }

        private void DrawGazeTotals()
        {
            EditorGUILayout.HelpBox("Full learning-session totals, summed across every gaze interval for each furniture ID. Replay time does not filter this table. Units: seconds.", MessageType.Info);
            var rows = new List<FurnitureGazeSummary>(CurrentGazeTotals);
            rows.Sort((a, b) => { var order = b.totalLookingSeconds.CompareTo(a.totalLookingSeconds);
                return order != 0 ? order : string.Compare(a.anchorId, b.anchorId, StringComparison.Ordinal); });
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("Furniture / ID");
                GUILayout.Label("Total gaze (s)", GUILayout.Width(115));
                GUILayout.Label("Visits", GUILayout.Width(55));
                GUILayout.Label("Looking", GUILayout.Width(60));
            }
            gazeScroll = EditorGUILayout.BeginScrollView(gazeScroll);
            double total = 0;
            foreach (var row in rows)
            {
                total += row.totalLookingSeconds;
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(new GUIContent((row.furnitureLabel ?? row.anchorId) + "  [" + row.anchorId + "]", row.anchorId));
                    GUILayout.Label(row.totalLookingSeconds.ToString("F3", CultureInfo.InvariantCulture), GUILayout.Width(115));
                    GUILayout.Label(row.lookCount.ToString(), GUILayout.Width(55));
                    GUILayout.Label(followLive && row.isLooking ? "Yes" : "—", GUILayout.Width(60));
                }
            }
            if (rows.Count == 0) EditorGUILayout.LabelField("No furniture gaze recording in this session.");
            EditorGUILayout.EndScrollView();
            EditorGUILayout.LabelField("All furniture: " + total.ToString("F3", CultureInfo.InvariantCulture) + " s  |  " + rows.Count + " items", EditorStyles.boldLabel);
        }

        private void SaveGazeTotals()
        {
            var path = EditorUtility.SaveFilePanel("Save full-session furniture gaze totals", "", "furniture_gaze_totals.csv", "csv");
            if (string.IsNullOrEmpty(path)) return;
            // Compact table export; the automatic experiment export also includes participant metadata.
            var csv = new System.Text.StringBuilder("session_id,anchor_id,furniture_label,total_looking_seconds,look_count\n");
            string Quote(string value) => "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
            foreach (var row in CurrentGazeTotals)
                csv.Append(Quote(followLive && controller != null ? controller.ResearchSessionId : gazeSessionId)).Append(',').Append(Quote(row.anchorId)).Append(',')
                    .Append(Quote(row.furnitureLabel)).Append(',').Append(row.totalLookingSeconds.ToString("F6", CultureInfo.InvariantCulture))
                    .Append(',').Append(row.lookCount).Append('\n');
            File.WriteAllText(path, csv.ToString(), System.Text.Encoding.UTF8);
        }

        private sealed class EditorCanvas : IBirdViewCanvas
        {
            private static Color ColorOf(string hex) { ColorUtility.TryParseHtmlString(hex, out var color); return color; }
            private static Vector3[] Vectors(Vector2[] points, bool closed = false)
            {
                var result = new Vector3[points.Length + (closed ? 1 : 0)];
                for (var i = 0; i < points.Length; i++) result[i] = points[i];
                if (closed) result[result.Length - 1] = points[0];
                return result;
            }
            public void Polygon(Vector2[] points, string fill, string stroke, float width)
            {
                Handles.color = ColorOf(fill);
                Handles.DrawAAConvexPolygon(Vectors(points));
                if (stroke == "none") return;
                Handles.color = ColorOf(stroke);
                Handles.DrawAAPolyLine(width, Vectors(points, true));
            }
            public void Line(Vector2[] points, string color, float width)
            {
                Handles.color = ColorOf(color);
                Handles.DrawAAPolyLine(width, Vectors(points));
            }
            public void Circle(Vector2 center, float radius, string fill, string stroke, float width)
            {
                Handles.color = ColorOf(stroke);
                Handles.DrawSolidDisc(center, Vector3.forward, radius + width * 0.5f);
                Handles.color = ColorOf(fill);
                Handles.DrawSolidDisc(center, Vector3.forward, radius - width * 0.5f);
            }
            public void Text(Vector2 point, string text, string color, int size, bool centered = false)
            {
                var style = new GUIStyle(EditorStyles.label) { fontSize = size, alignment = centered ? TextAnchor.UpperCenter : TextAnchor.UpperLeft };
                style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = ColorOf(color);
                var extent = style.CalcSize(new GUIContent(text));
                GUI.Label(new Rect(point.x - (centered ? extent.x * 0.5f : 0), point.y - size, extent.x + 4, extent.y + 2), text, style);
            }
        }
    }
}
