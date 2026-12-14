using System.Collections.Generic;
using System.Linq;
using Touchline.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Touchline
{
    // Radar d'attributs (1–20) dessiné avec Painter2D : grille, puis pour chaque joueur la zone
    // haute de la fourchette (claire) et la zone basse (soutenue). Un axe inconnu reste au centre, en pointillé gris.
    public sealed class RadarChartElement : VisualElement
    {
        const float Scale = 20;                 // échelle des attributs
        const float LabelMargin = 34;           // px réservés aux libellés autour du radar
        const int Rings = 4;                    // anneaux 5, 10, 15, 20
        static readonly Color Grid = new Color(.55f, .65f, .75f, .28f);
        public static readonly Color[] SeriesColors = { new Color(.30f, .69f, .98f), new Color(.98f, .62f, .25f) };
        readonly List<List<RadarAxis>> series = new List<List<RadarAxis>>();
        readonly List<Label> labels = new List<Label>();

        public RadarChartElement()
        {
            AddToClassList("radar-chart"); generateVisualContent += Draw;
            RegisterCallback<GeometryChangedEvent>(e => { float w = e.newRect.width; if (w > 0 && Mathf.Abs(resolvedStyle.height - w) > 1) style.height = w; PlaceLabels(); });
        }
        public void SetSeries(params List<RadarAxis>[] players)
        {
            series.Clear(); series.AddRange(players.Where(p => p != null && p.Count > 2));
            foreach (var l in labels) l.RemoveFromHierarchy(); labels.Clear();
            var axes = series.FirstOrDefault(); if (axes == null) { MarkDirtyRepaint(); return; }
            for (int i = 0; i < axes.Count; i++)
            {
                string value = string.Join(" / ", series.Select(s => i < s.Count && s[i].known ? Mathf.RoundToInt((s[i].low + s[i].high) / 2).ToString() : "?"));
                var label = new Label(axes[i].label + "\n" + value); label.AddToClassList("radar-label"); label.pickingMode = PickingMode.Ignore; Add(label); labels.Add(label);
            }
            PlaceLabels(); MarkDirtyRepaint();
        }
        Vector2 Point(int i, int count, float value)
        {
            var r = contentRect; float radius = Mathf.Max(10, Mathf.Min(r.width, r.height) / 2 - LabelMargin);
            float angle = -Mathf.PI / 2 + i * 2 * Mathf.PI / count;
            return r.center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius * Mathf.Clamp01(value / Scale);
        }
        void PlaceLabels()
        {
            int n = labels.Count; if (n == 0 || contentRect.width <= 0) return;
            for (int i = 0; i < n; i++)
            {
                var r = contentRect; float radius = Mathf.Min(r.width, r.height) / 2 - LabelMargin / 2; float angle = -Mathf.PI / 2 + i * 2 * Mathf.PI / n;
                var at = r.center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                var l = labels[i]; l.style.position = UnityEngine.UIElements.Position.Absolute; l.style.width = 84; l.style.left = at.x - 42; l.style.top = at.y - 14;
            }
        }
        void Draw(MeshGenerationContext ctx)
        {
            var axes = series.FirstOrDefault(); if (axes == null || contentRect.width <= 0) return; int n = axes.Count; var p = ctx.painter2D;
            p.lineWidth = 1; p.strokeColor = Grid;
            for (int ring = 1; ring <= Rings; ring++) { p.BeginPath(); for (int i = 0; i < n; i++) { var at = Point(i, n, Scale * ring / Rings); if (i == 0) p.MoveTo(at); else p.LineTo(at); } p.ClosePath(); p.Stroke(); }
            for (int i = 0; i < n; i++) { p.BeginPath(); p.MoveTo(contentRect.center); p.LineTo(Point(i, n, Scale)); p.Stroke(); }
            for (int s = 0; s < series.Count; s++)
            {
                var color = SeriesColors[s % SeriesColors.Length]; var axesS = series[s];
                Polygon(p, axesS, a => a.high, new Color(color.r, color.g, color.b, .16f), new Color(color.r, color.g, color.b, .45f), 1);
                Polygon(p, axesS, a => a.low, new Color(color.r, color.g, color.b, .34f), color, 2.2f);
            }
        }
        void Polygon(Painter2D p, List<RadarAxis> axes, System.Func<RadarAxis, float> value, Color fill, Color stroke, float width)
        {
            int n = axes.Count; p.BeginPath();
            for (int i = 0; i < n; i++) { var at = Point(i, n, axes[i].known ? value(axes[i]) : 0); if (i == 0) p.MoveTo(at); else p.LineTo(at); }
            p.ClosePath(); p.fillColor = fill; p.Fill(); p.strokeColor = stroke; p.lineWidth = width; p.Stroke();
        }
    }
}
