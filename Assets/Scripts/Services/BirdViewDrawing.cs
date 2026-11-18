using System;
using System.Collections.Generic;
using System.Globalization;
using System.Security;
using System.Text;
using UnityEngine;

namespace MemPalaceLLM
{
    // Both the live Editor window and exported SVG use this drawing model.
    public interface IBirdViewCanvas
    {
        void Polygon(Vector2[] points, string fill, string stroke, float width);
        void Line(Vector2[] points, string color, float width);
        void Circle(Vector2 center, float radius, string fill, string stroke, float width);
        void Text(Vector2 point, string text, string color, int size, bool centered = false);
    }

    public enum BirdViewRoundFilter { All = 0, Round1 = 1, Round2 = 2 }

    [Serializable]
    public sealed class BirdViewDisplayOptions
    {
        public bool simplifyPath = true;
        public bool showArrows = true;
        public bool namesOnMap;
        public float recentSeconds; // Zero shows the entire route up to the replay cursor.
        public BirdViewRoundFilter roundFilter;
    }

    public static class BirdViewDrawing
    {
        private const string Ink = "#25364b";
        private const string Muted = "#62758b";
        private const string Blue = "#2563eb";
        public const string RoundOneColor = Blue;
        public const string RoundTwoColor = "#d97706";
        public const string OtherPhaseColor = "#788799";
        private const string Green = "#16856a";
        public const float DisplayToleranceMeters = 0.08f;
        private const float ArrowSpacingMeters = 2f;

        public static bool HasRoundLabels(BirdViewRecording data) => data.recordsLearningRounds ||
            data.samples.Exists(s => s.learningRound == 1 || s.learningRound == 2);

        private static bool MatchesRound(BirdViewSample sample, BirdViewRoundFilter filter) =>
            filter == BirdViewRoundFilter.All || sample.learningRound == (int)filter;

        private static string RouteColor(int round, bool labelled) => round == 1 ? RoundOneColor
            : round == 2 ? RoundTwoColor : labelled ? OtherPhaseColor : Blue;

        public static double DisplayedDistance(BirdViewRecording data, double throughSeconds, BirdViewDisplayOptions options)
        {
            var time = Math.Min(data.durationSeconds, throughSeconds);
            var from = options.recentSeconds > 0 ? Math.Max(0, time - options.recentSeconds) : 0;
            BirdViewSample previous = null;
            double distance = 0;
            foreach (var sample in data.samples)
            {
                if (sample.elapsedSeconds > throughSeconds) break;
                if (!sample.trackingValid || !MatchesRound(sample, options.roundFilter) || sample.elapsedSeconds < from)
                { previous = null; continue; }
                if (previous != null && previous.segmentId == sample.segmentId)
                    distance += Vector2.Distance(BirdViewRecorder.Xz(previous.position), BirdViewRecorder.Xz(sample.position));
                previous = sample;
            }
            return distance;
        }

        // Iterative Ramer-Douglas-Peucker: bounded display error, preserved endpoints
        // and corners, no averaging across tracking gaps or changes to research data.
        public static List<Vector2> SimplifyPath(IReadOnlyList<Vector2> points, float tolerance)
        {
            var result = new List<Vector2>();
            if (points.Count < 3 || tolerance <= 0)
            {
                for (var i = 0; i < points.Count; i++) result.Add(points[i]);
                return result;
            }
            var keep = new bool[points.Count];
            keep[0] = keep[points.Count - 1] = true;
            var ranges = new Stack<Vector2Int>();
            ranges.Push(new Vector2Int(0, points.Count - 1));
            while (ranges.Count > 0)
            {
                var range = ranges.Pop();
                var a = points[range.x];
                var delta = points[range.y] - a;
                var largest = tolerance * tolerance;
                var selected = -1;
                for (var i = range.x + 1; i < range.y; i++)
                {
                    var t = delta.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(points[i] - a, delta) / delta.sqrMagnitude) : 0;
                    var distance = (points[i] - (a + delta * t)).sqrMagnitude;
                    if (distance <= largest) continue;
                    largest = distance;
                    selected = i;
                }
                if (selected < 0) continue;
                keep[selected] = true;
                ranges.Push(new Vector2Int(range.x, selected));
                ranges.Push(new Vector2Int(selected, range.y));
            }
            for (var i = 0; i < points.Count; i++) if (keep[i]) result.Add(points[i]);
            return result;
        }

        public static Rect WorldBounds(BirdViewRecording data)
        {
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            void Include(Vector2 p)
            {
                if (!float.IsFinite(p.x) || !float.IsFinite(p.y)) return;
                min = Vector2.Min(min, p); max = Vector2.Max(max, p);
            }
            foreach (var item in data.layout)
                foreach (var point in item.vertices) Include(point);
            foreach (var sample in data.samples)
                if (sample.trackingValid) Include(BirdViewRecorder.Xz(sample.position));
            if (!float.IsFinite(min.x)) return new Rect(-3, -3, 6, 6);
            var center = (min + max) * 0.5f;
            var size = Vector2.Max(max - min + Vector2.one, Vector2.one * 2f);
            return new Rect(center - size * 0.5f, size);
        }

        public static void Draw(IBirdViewCanvas canvas, BirdViewRecording data, float width, float height,
            double throughSeconds = double.PositiveInfinity, BirdViewDisplayOptions options = null)
        {
            options ??= new BirdViewDisplayOptions();
            canvas.Polygon(new[] { Vector2.zero, new Vector2(width, 0), new Vector2(width, height), new Vector2(0, height) }, "#f5f8fc", "none", 0);
            var world = WorldBounds(data);
            var furniture = data.layout.FindAll(item => item.kind == "furniture" && item.vertices.Length >= 3);
            var keyWidth = !options.namesOnMap && furniture.Count > 0 ? 168f : 0f;
            var area = new Rect(36, 108, Mathf.Max(50, width - 72 - keyWidth), Mathf.Max(50, height - 184));
            var scale = Mathf.Min(area.width / world.width, area.height / world.height);
            Vector2 Map(Vector2 p) => new(area.center.x + (p.x - world.center.x) * scale, area.center.y - (p.y - world.center.y) * scale);
            canvas.Text(new Vector2(28, 32), "BIRDVIEW", Ink, 22);
            var time = Math.Min(data.durationSeconds, throughSeconds);
            var fromSeconds = options.recentSeconds > 0 ? Math.Max(0, time - options.recentSeconds) : 0;
            var labelled = HasRoundLabels(data);
            var filterLabel = options.roundFilter == BirdViewRoundFilter.All ? "Total view" : "Round " + (int)options.roundFilter;
            var subtitle = (data.roomName ?? data.roomId ?? "Room") + "  |  " + Format(time) + " s  |  " +
                Format(DisplayedDistance(data, throughSeconds, options)) + " m shown  |  " + filterLabel;
            canvas.Text(new Vector2(28, 56), subtitle, Muted, 12);
            if (labelled)
            {
                canvas.Line(new[] { new Vector2(28, 80), new Vector2(48, 80) }, RoundOneColor, 3);
                canvas.Text(new Vector2(55, 84), "R1: furniture", RoundOneColor, 11);
                canvas.Line(new[] { new Vector2(175, 80), new Vector2(195, 80) }, RoundTwoColor, 3);
                canvas.Text(new Vector2(202, 84), options.roundFilter == BirdViewRoundFilter.All ? "R2: Spanish (dashed)" : "R2: Spanish", RoundTwoColor, 11);
                canvas.Line(new[] { new Vector2(365, 80), new Vector2(385, 80) }, OtherPhaseColor, 3);
                canvas.Text(new Vector2(392, 84), "Other phases", OtherPhaseColor, 11);
            }
            else if (data.started) canvas.Text(new Vector2(28, 84), "Unclassified route: this recording has no learning-round labels.", Muted, 11);

            var gridStep = Math.Max(1, Math.Ceiling(Math.Max(world.width, world.height) / 30));
            for (var x = Math.Ceiling(world.xMin / gridStep) * gridStep; x <= world.xMax; x += gridStep)
                canvas.Line(new[] { Map(new Vector2((float)x, world.yMin)), Map(new Vector2((float)x, world.yMax)) }, "#e6ecf3", 1);
            for (var z = Math.Ceiling(world.yMin / gridStep) * gridStep; z <= world.yMax; z += gridStep)
                canvas.Line(new[] { Map(new Vector2(world.xMin, (float)z)), Map(new Vector2(world.xMax, (float)z)) }, "#e6ecf3", 1);

            foreach (var kind in new[] { "floor", "wall", "furniture" })
                foreach (var item in data.layout)
                {
                    if (item.kind != kind || item.vertices.Length < 3) continue;
                    var points = new Vector2[item.vertices.Length];
                    var center = Vector2.zero;
                    for (var i = 0; i < points.Length; i++) { points[i] = Map(item.vertices[i]); center += points[i]; }
                    center /= points.Length;
                    var fill = kind == "floor" ? "#ffffff" : kind == "wall" ? "#9baabd" : "#dbe4ee";
                    var stroke = kind == "floor" ? "#d6e0eb" : kind == "wall" ? "#7f91a7" : "#90a3b9";
                    canvas.Polygon(points, fill, stroke, 1);
                    if (kind == "furniture")
                    {
                        if (options.namesOnMap) canvas.Text(center + new Vector2(0, 4), item.label ?? item.id, Ink, 11, true);
                        else
                        {
                            canvas.Polygon(new[] { center + new Vector2(-9, -9), center + new Vector2(9, -9),
                                center + new Vector2(9, 9), center + new Vector2(-9, 9) }, "#ffffff", "#90a3b9", 0.5f);
                            canvas.Text(center + new Vector2(0, 4), (furniture.IndexOf(item) + 1).ToString(), Ink, 10, true);
                        }
                    }
                }

            if (keyWidth > 0)
            {
                var key = new Vector2(width - keyWidth + 4, area.yMin + 4);
                canvas.Text(key, "FURNITURE", Muted, 11);
                var rowHeight = Mathf.Min(22, (area.height - 22) / Mathf.Max(1, furniture.Count));
                for (var i = 0; i < furniture.Count; i++)
                {
                    var label = furniture[i].label ?? furniture[i].id;
                    if (label.Length > 21) label = label.Substring(0, 20) + "…";
                    canvas.Text(key + new Vector2(0, 22 + i * rowHeight), (i + 1) + "  " + label, Ink, 11);
                }
            }

            BirdViewSample first = null, last = null, previous = null;
            var path = new List<Vector2>();
            var arrows = new List<(Vector2[] points, string color)>();
            var arrowLocations = new List<Vector2>();
            var lastDisplayDirection = Vector2.zero;
            var validAtCursor = false;
            var pathRound = 0;
            void Flush()
            {
                var clean = options.simplifyPath ? SimplifyPath(path, DisplayToleranceMeters) : new List<Vector2>(path);
                if (clean.Count > 1)
                {
                    var mapped = new Vector2[clean.Count];
                    for (var i = 0; i < clean.Count; i++) mapped[i] = Map(clean[i]);
                    var color = RouteColor(pathRound, labelled);
                    if (pathRound == 2 && options.roundFilter == BirdViewRoundFilter.All)
                        DashedRoute(canvas, mapped, color); // Let blue remain visible where both rounds overlap exactly.
                    else canvas.Line(mapped, color, 1.5f);
                    var untilArrow = ArrowSpacingMeters;
                    for (var i = 1; i < clean.Count; i++)
                    {
                        var delta = clean[i] - clean[i - 1];
                        var length = delta.magnitude;
                        // Ignore headset sway for the user's movement indicator too.
                        if (length >= DisplayToleranceMeters * 2) lastDisplayDirection = new Vector2(delta.x, -delta.y).normalized;
                        for (var distance = untilArrow; distance <= length; distance += ArrowSpacingMeters)
                        {
                            var point = Map(clean[i - 1] + delta.normalized * distance);
                            // Repeated passes must not stack arrowheads in the same small area.
                            if (!options.showArrows || arrowLocations.Exists(p => Vector2.Distance(p, point) < 42)) continue;
                            var direction = new Vector2(delta.x, -delta.y).normalized;
                            arrows.Add((new[] { point - direction * 12, point }, color));
                            arrowLocations.Add(point);
                        }
                        untilArrow = Mathf.Repeat(untilArrow - length, ArrowSpacingMeters);
                        if (untilArrow < 0.0001f) untilArrow = ArrowSpacingMeters;
                    }
                }
                path.Clear();
            }
            foreach (var sample in data.samples)
            {
                if (sample.elapsedSeconds > throughSeconds) break;
                validAtCursor = sample.trackingValid && MatchesRound(sample, options.roundFilter);
                if (!validAtCursor) { Flush(); previous = null; lastDisplayDirection = Vector2.zero; continue; }
                first ??= sample;
                if (sample.elapsedSeconds < fromSeconds) continue;
                last = sample;
                var point = BirdViewRecorder.Xz(sample.position);
                if (previous == null || previous.segmentId != sample.segmentId || previous.learningRound != sample.learningRound)
                {
                    Flush(); lastDisplayDirection = Vector2.zero;
                    pathRound = sample.learningRound;
                }
                if (path.Count == 0 || path[path.Count - 1] != point) path.Add(point);
                previous = sample;
            }
            Flush();
            foreach (var arrow in arrows) Arrow(canvas, arrow.points[0], arrow.points[1], arrow.color, 1.4f);
            if (first != null && last != null)
            {
                var start = Map(BirdViewRecorder.Xz(first.position));
                canvas.Circle(start, 10, "#ffffff", Green, 2);
                canvas.Text(start + new Vector2(0, 25), options.roundFilter == BirdViewRoundFilter.All ? "START" : "START R" + (int)options.roundFilter, Green, 11, true);
                var user = Map(BirdViewRecorder.Xz(last.position));
                var color = validAtCursor || options.roundFilter != BirdViewRoundFilter.All ? RouteColor(last.learningRound, labelled) : Muted;
                canvas.Circle(user, 7, color, "#ffffff", 2);
                if (options.showArrows && lastDisplayDirection.sqrMagnitude > 0.01f && validAtCursor)
                {
                    var direction = lastDisplayDirection;
                    Arrow(canvas, user + direction * 10, user + direction * 31, color, 2);
                }
                var atEnd = data.completed && throughSeconds >= data.durationSeconds;
                var userLabel = options.roundFilter != BirdViewRoundFilter.All ? "LAST R" + (int)options.roundFilter
                    : !validAtCursor ? "LAST VALID" : atEnd ? "END" : "USER";
                canvas.Text(user + new Vector2(0, -17), userLabel, color, 11, true);
            }
            else canvas.Text(area.center, options.roundFilter == BirdViewRoundFilter.All ? "Waiting for a valid headset position"
                : !labelled ? "Round labels unavailable in this recording" : "No samples for this round in the selected time range", Muted, 13, true);

            Arrow(canvas, new Vector2(width - 42, 55), new Vector2(width - 42, 30), Ink, 1.5f);
            canvas.Text(new Vector2(width - 42, 20), "+Z", Ink, 11, true);
            var scaleMeters = scale >= 35 ? 1 : Math.Ceiling(60 / scale);
            var ruler = new Vector2(36, height - 42);
            canvas.Line(new[] { ruler, ruler + Vector2.right * (float)scaleMeters * scale }, Muted, 2);
            canvas.Text(ruler + new Vector2(0, 18), scaleMeters.ToString(CultureInfo.InvariantCulture) + " m", Muted, 11);
            canvas.Text(new Vector2(width * 0.5f, height - 40), (options.simplifyPath ? "Display simplified (8 cm)" : "Raw sampled route")
                + "  |  " + Format(fromSeconds) + "–" + Format(time) + " s", Muted, 11, true);
            canvas.Text(new Vector2(width * 0.5f, height - 20), "Circle: user   |   Arrows: movement   |   Gaps: interrupted tracking", Muted, 11, true);
        }

        private static void DashedRoute(IBirdViewCanvas canvas, Vector2[] points, string color)
        {
            var ink = true;
            var remaining = 8f;
            for (var i = 1; i < points.Length; i++)
            {
                var delta = points[i] - points[i - 1];
                var length = delta.magnitude;
                var distance = 0f;
                while (distance < length - .001f)
                {
                    var step = Mathf.Min(remaining, length - distance);
                    if (ink) canvas.Line(new[] { points[i - 1] + delta.normalized * distance,
                        points[i - 1] + delta.normalized * (distance + step) }, color, 1.5f);
                    distance += step;
                    remaining -= step;
                    if (remaining <= .001f) { ink = !ink; remaining = ink ? 8f : 5f; }
                }
            }
        }

        private static void Arrow(IBirdViewCanvas canvas, Vector2 from, Vector2 to, string color, float width)
        {
            var direction = (to - from).normalized;
            var side = new Vector2(-direction.y, direction.x);
            canvas.Line(new[] { from, to }, color, width);
            canvas.Line(new[] { to - direction * 6 + side * 3, to, to - direction * 6 - side * 3 }, color, width);
        }

        private static string Format(double value) => value.ToString("0.0", CultureInfo.InvariantCulture);

        public static string BuildSvg(BirdViewRecording data, string sessionId, double throughSeconds = double.PositiveInfinity,
            BirdViewDisplayOptions options = null)
        {
            var canvas = new SvgCanvas(1200, 900, sessionId);
            Draw(canvas, data, 1200, 900, throughSeconds, options);
            return canvas.Finish();
        }

        private sealed class SvgCanvas : IBirdViewCanvas
        {
            private readonly StringBuilder svg = new();
            public SvgCanvas(int width, int height, string session)
            {
                svg.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"").Append(width).Append("\" height=\"").Append(height)
                    .Append("\" viewBox=\"0 0 ").Append(width).Append(' ').Append(height).Append("\"><title>BirdView — ")
                    .Append(Escape(session)).Append("</title><desc>Top-down furniture plan and recorded participant trajectory. Arrows indicate displacement, not gaze.</desc>");
            }
            public string Finish() => svg.ToString() + "</svg>";
            public void Polygon(Vector2[] points, string fill, string stroke, float width) => Shape("polygon", points, fill, stroke, width);
            public void Line(Vector2[] points, string color, float width) => Shape("polyline", points, "none", color, width);
            private void Shape(string tag, Vector2[] points, string fill, string stroke, float width)
            {
                svg.Append('<').Append(tag).Append(" points=\"");
                foreach (var p in points) svg.Append(N(p.x)).Append(',').Append(N(p.y)).Append(' ');
                svg.Append("\" fill=\"").Append(fill).Append("\" stroke=\"").Append(stroke).Append("\" stroke-width=\"").Append(N(width))
                    .Append("\" stroke-linejoin=\"round\" stroke-linecap=\"round\"/>");
            }
            public void Circle(Vector2 center, float radius, string fill, string stroke, float width)
            {
                svg.Append("<circle cx=\"").Append(N(center.x)).Append("\" cy=\"").Append(N(center.y)).Append("\" r=\"").Append(N(radius))
                    .Append("\" fill=\"").Append(fill).Append("\" stroke=\"").Append(stroke).Append("\" stroke-width=\"").Append(N(width)).Append("\"/>");
            }
            public void Text(Vector2 point, string text, string color, int size, bool centered = false)
            {
                svg.Append("<text x=\"").Append(N(point.x)).Append("\" y=\"").Append(N(point.y)).Append("\" font-family=\"Segoe UI,Arial,sans-serif\" font-size=\"")
                    .Append(size).Append("\" fill=\"").Append(color).Append("\" text-anchor=\"").Append(centered ? "middle" : "start")
                    .Append("\">").Append(Escape(text)).Append("</text>");
            }
            private static string Escape(string value) => SecurityElement.Escape(value ?? string.Empty);
            private static string N(float value) => value.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }
}
