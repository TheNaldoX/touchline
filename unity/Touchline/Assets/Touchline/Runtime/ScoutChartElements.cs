using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Nuage de points de la recherche de remplaçant (Painter2D). Les points confondus au pixel près ne sont dessinés
    // qu'une fois : le coût reste borné même avec des milliers de joueurs. Toucher un point renvoie son identifiant.
    public sealed class ScoutScatterElement : VisualElement
    {
        public struct Dot { public string id, name; public float x, y; public int kind; }   // kind : 0 autres, 1 piste ou recherche, 2 référence
        public static readonly Color Reference = new Color(.98f, .62f, .25f), Pick = new Color(.30f, .69f, .98f), Other = new Color(.56f, .75f, .90f, .45f);
        static readonly Color Grid = new Color(.55f, .65f, .75f, .28f);
        const float Left = 36, Right = 10, Top = 22, Bottom = 30, TouchRadius = 26, DotCell = 3, LabelHeight = 16;
        const int Steps = 4;
        readonly List<Dot> dots = new List<Dot>(); float maxX = 1, maxY = 1; string axisX = "", axisY = "";
        public Action<string> Picked;

        readonly List<(Vector2 from, Vector2 to, int kind)> leaders = new List<(Vector2, Vector2, int)>();
        public ScoutScatterElement()
        {
            AddToClassList("scout-scatter"); generateVisualContent += Draw;
            RegisterCallback<GeometryChangedEvent>(_ => PlaceLabels());
            RegisterCallback<ClickEvent>(e => { var id = Nearest(e.localPosition); if (id != null) Picked?.Invoke(id); });
        }
        public void SetData(List<Dot> data, string xLabel, string yLabel)
        {
            dots.Clear(); dots.AddRange(data); axisX = xLabel; axisY = yLabel; maxX = maxY = .01f;
            foreach (var d in dots) { maxX = Mathf.Max(maxX, d.x); maxY = Mathf.Max(maxY, d.y); }
            maxX = Nice(maxX); maxY = Nice(maxY); PlaceLabels(); MarkDirtyRepaint();
        }
        // Borne d'axe lisible : multiple de 1, 2, 4 ou 8 fois une puissance de dix.
        static float Nice(float v)
        {
            float unit = Mathf.Pow(10, Mathf.Floor(Mathf.Log10(v)));
            foreach (var m in new[] { 1f, 2f, 4f, 8f, 10f }) if (v <= m * unit) return m * unit;
            return 10 * unit;
        }
        Vector2 At(float x, float y)
        {
            var r = contentRect;
            return new Vector2(Left + (r.width - Left - Right) * Mathf.Clamp01(x / maxX), r.height - Bottom - (r.height - Top - Bottom) * Mathf.Clamp01(y / maxY));
        }
        string Nearest(Vector2 point)
        {
            string best = null; float bestDistance = TouchRadius * TouchRadius; int bestKind = -1;
            foreach (var d in dots)
            {
                float distance = (At(d.x, d.y) - point).sqrMagnitude;
                if (distance > TouchRadius * TouchRadius) continue;
                // Un joueur nommé l'emporte sur les points anonymes voisins.
                if (d.kind > bestKind || d.kind == bestKind && distance < bestDistance) { best = d.id; bestDistance = distance; bestKind = d.kind; }
            }
            return best;
        }
        void PlaceLabels()
        {
            Clear(); leaders.Clear(); MarkDirtyRepaint(); if (contentRect.width <= 0 || dots.Count == 0) return;
            var french = System.Globalization.CultureInfo.GetCultureInfo("fr-FR");
            Label Add(string text, string cls, float left, float top, float width)
            {
                var label = new Label(text) { pickingMode = PickingMode.Ignore }; label.AddToClassList(cls);
                label.style.position = UnityEngine.UIElements.Position.Absolute; label.style.left = left; label.style.top = top; if (width > 0) label.style.width = width; hierarchy.Add(label); return label;
            }
            for (int i = 0; i <= Steps; i++)
            {
                float x = maxX * i / Steps, y = maxY * i / Steps;
                Add(x.ToString("0.##", french), "scout-tick", Mathf.Min(At(x, 0).x - 20, contentRect.width - 40), contentRect.height - Bottom + 2, 40);
                if (i > 0) Add(y.ToString("0.##", french), "scout-tick", 0, At(0, y).y - 8, Left - 4);
            }
            Add(axisY, "scout-axis", Left, 0, 0);
            Add(axisX, "scout-axis-x", 0, contentRect.height - 15, contentRect.width - Right);
            // Noms : référence d'abord, à côté du point, au premier emplacement libre qui reste dans le tracé.
            var taken = new List<Rect>(); var plot = new Rect(Left, Top, contentRect.width - Left - Right, contentRect.height - Top - Bottom);
            var named = dots.FindAll(d => d.kind > 0); named.Sort((a, b) => b.kind.CompareTo(a.kind));
            foreach (var d in named) { var at = At(d.x, d.y); taken.Add(new Rect(at.x - 5, at.y - 5, 10, 10)); }
            foreach (var d in named)
            {
                var at = At(d.x, d.y); string text = d.name.Substring(d.name.LastIndexOf(' ') + 1); float width = Mathf.Min(120, text.Length * 7.5f + 8);
                Rect rect = default; bool found = false, left = false;
                for (int step = 0; step <= 8 && !found; step++)
                {
                    float dy = (step % 2 == 0 ? step / 2 : -(step + 1) / 2) * LabelHeight;
                    foreach (var toLeft in new[] { false, true })
                    {
                        var candidate = new Rect(toLeft ? at.x - width - 7 : at.x + 7, at.y - LabelHeight / 2 + dy, width, LabelHeight);
                        if (candidate.xMin < plot.xMin || candidate.xMax > plot.xMax || candidate.yMin < plot.yMin || candidate.yMax > plot.yMax || taken.Exists(t => t.Overlaps(candidate))) continue;
                        rect = candidate; left = toLeft; found = true; break;
                    }
                }
                if (!found) continue;
                taken.Add(rect);
                // Nom écarté de son point : un trait les relie.
                if (Mathf.Abs(rect.center.y - at.y) > 1) leaders.Add((at, new Vector2(left ? rect.xMax : rect.xMin, rect.center.y), d.kind));
                var label = Add(text, "scout-name", rect.x, rect.y, rect.width);
                if (d.kind == 2) label.style.color = Reference;
                label.style.unityTextAlign = left ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
            }
        }
        void Draw(MeshGenerationContext ctx)
        {
            if (contentRect.width <= 0 || dots.Count == 0) return; var p = ctx.painter2D;
            p.lineWidth = 1; p.strokeColor = Grid;
            for (int i = 0; i <= Steps; i++) { float y = maxY * i / Steps; p.BeginPath(); p.MoveTo(At(0, y)); p.LineTo(At(maxX, y)); p.Stroke(); }
            var used = new HashSet<long>();
            for (int kind = 0; kind <= 2; kind++)
                foreach (var d in dots)
                {
                    if (d.kind != kind) continue;
                    var at = At(d.x, d.y);
                    if (kind == 0 && !used.Add((long)(at.x / DotCell) * 100000 + (long)(at.y / DotCell))) continue;
                    float radius = kind == 0 ? 2.6f : kind == 1 ? 5f : 6.5f;
                    p.fillColor = kind == 0 ? Other : kind == 1 ? Pick : Reference;
                    p.BeginPath(); p.MoveTo(at + new Vector2(radius, 0)); p.LineTo(at + new Vector2(0, radius)); p.LineTo(at + new Vector2(-radius, 0)); p.LineTo(at + new Vector2(0, -radius)); p.ClosePath(); p.Fill();
                }
            foreach (var (from, to, kind) in leaders) { p.strokeColor = kind == 2 ? Reference : Pick; p.BeginPath(); p.MoveTo(from); p.LineTo(to); p.Stroke(); }
        }
    }

    // Radar en rangs (0-100, 100 = meilleur), cercle médian marqué. Deux formes (piste en bleu, référence en orange) ou jusqu'à trois joueurs comparés.
    public sealed class ScoutRadarElement : VisualElement
    {
        const float LabelMargin = 44, LabelWidth = 92;
        static readonly Color Grid = new Color(.55f, .65f, .75f, .28f), Median = new Color(.85f, .90f, .95f, .75f);
        public static readonly Color Third = new Color(.78f, .96f, .20f);
        public static readonly Color[] Series = { ScoutScatterElement.Reference, ScoutScatterElement.Pick, Third };
        readonly List<(float[] ranks, Color color, float fill)> shapes = new List<(float[], Color, float)>(); readonly string[] labels; bool showRanks = true;

        public ScoutRadarElement(string[] axisLabels, float[] referenceRanks, float[] candidateRanks)
            : this(axisLabels, new List<(float[], Color, float)> { (candidateRanks, ScoutScatterElement.Pick, .30f), (referenceRanks, ScoutScatterElement.Reference, .06f) }) { }
        // Comparateur : une forme par joueur, dans l'ordre des couleurs de Series.
        public static ScoutRadarElement Compare(string[] axisLabels, IList<float[]> ranks)
        {
            var list = new List<(float[], Color, float)>();
            for (int i = 0; i < ranks.Count && i < Series.Length; i++) list.Add((ranks[i], Series[i], .12f));
            return new ScoutRadarElement(axisLabels, list) { showRanks = false };   // trois rangs par axe débordent sur le tracé : ils sont dans le tableau
        }
        ScoutRadarElement(string[] axisLabels, List<(float[], Color, float)> series)
        {
            labels = axisLabels; shapes.AddRange(series);
            AddToClassList("scout-radar"); generateVisualContent += Draw;
            RegisterCallback<GeometryChangedEvent>(e => { float wanted = Mathf.Clamp(e.newRect.width, 240, 340); if (Mathf.Abs(e.newRect.height - wanted) > 1) style.height = wanted; PlaceLabels(); });
        }
        float Radius => Mathf.Max(10, Mathf.Min(contentRect.width / 2 - LabelWidth * .7f, contentRect.height / 2 - LabelMargin));
        Vector2 At(int i, float value)
        {
            float angle = -Mathf.PI / 2 + i * 2 * Mathf.PI / labels.Length;
            return contentRect.center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Radius * value / 100f;
        }
        void PlaceLabels()
        {
            Clear(); if (contentRect.width <= 0) return;
            for (int i = 0; i < labels.Length; i++)
            {
                float angle = -Mathf.PI / 2 + i * 2 * Mathf.PI / labels.Length;
                var at = contentRect.center + new Vector2(Mathf.Cos(angle) * (Radius + LabelWidth * .38f), Mathf.Sin(angle) * (Radius + 22));
                var label = new Label(!showRanks ? labels[i] : labels[i] + "\n" + string.Join(" · ", shapes.ConvertAll(shape => Mathf.RoundToInt(shape.ranks[i]).ToString()))) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("scout-radar-label");
                label.style.position = UnityEngine.UIElements.Position.Absolute; label.style.width = LabelWidth;
                label.style.left = Mathf.Clamp(at.x - LabelWidth / 2, 0, Mathf.Max(0, contentRect.width - LabelWidth)); label.style.top = at.y - 17;
                hierarchy.Add(label);
            }
        }
        void Draw(MeshGenerationContext ctx)
        {
            if (contentRect.width <= 0 || labels.Length < 3) return; var p = ctx.painter2D; int n = labels.Length;
            for (int ring = 25; ring <= 100; ring += 25)
            {
                p.lineWidth = ring == 50 ? 2 : 1; p.strokeColor = ring == 50 ? Median : Grid;
                p.BeginPath(); p.Arc(contentRect.center, Radius * ring / 100f, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
            }
            p.lineWidth = 1; p.strokeColor = Grid;
            for (int i = 0; i < n; i++) { p.BeginPath(); p.MoveTo(contentRect.center); p.LineTo(At(i, 100)); p.Stroke(); }
            void Shape(float[] values, Color color, float fill)
            {
                p.BeginPath();
                for (int i = 0; i < n; i++) { var at = At(i, values[i]); if (i == 0) p.MoveTo(at); else p.LineTo(at); }
                p.ClosePath(); p.fillColor = new Color(color.r, color.g, color.b, fill); p.Fill(); p.lineWidth = 2.2f; p.strokeColor = color; p.Stroke();
            }
            foreach (var shape in shapes) Shape(shape.ranks, shape.color, shape.fill);
        }
    }
}
