using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MatchGraphs : MonoBehaviour
{
    LineGraph army, earned;
    Text armyMax, earnedMax, armyEnd, earnedEnd, legend;
    System.Func<int, string> nameOf;

    public static MatchGraphs Build(Transform parent, Font font, System.Func<int, string> nameOf)
    {
        var root = new GameObject("Graphs", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(parent, false);
        var g = root.gameObject.AddComponent<MatchGraphs>();
        g.nameOf = nameOf;
        (g.army, g.armyMax, g.armyEnd) = Chart(root, font, "ARMY VALUE", -430f);
        (g.earned, g.earnedMax, g.earnedEnd) = Chart(root, font, "CREDITS EARNED", 430f);
        g.legend = MakeText(root, font, "", 22, TextAnchor.MiddleCenter, Color.white, new Vector2(0f, -222f), new Vector2(1700f, 40f));
        g.legend.supportRichText = true;
        root.gameObject.SetActive(false);
        return g;
    }

    static (LineGraph, Text, Text) Chart(Transform root, Font font, string title, float x)
    {
        const float w = 780f, h = 290f, y = -20f;
        MakeText(root, font, title, 20, TextAnchor.MiddleLeft, new Color(0.6f, 0.68f, 0.8f), new Vector2(x, y + h / 2f + 22f), new Vector2(w, 30f));
        var frame = new GameObject("Frame", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        frame.transform.SetParent(root, false);
        frame.rectTransform.anchoredPosition = new Vector2(x, y);
        frame.rectTransform.sizeDelta = new Vector2(w, h);
        frame.color = new Color(0.04f, 0.06f, 0.12f, 0.85f);
        frame.raycastTarget = false;
        for (int i = 1; i < 4; i++)
        {
            var line = new GameObject("Grid", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            line.transform.SetParent(frame.transform, false);
            line.rectTransform.anchoredPosition = new Vector2(0f, -h / 2f + h * i / 4f);
            line.rectTransform.sizeDelta = new Vector2(w, 1f);
            line.color = new Color(0.4f, 0.6f, 1f, 0.12f);
            line.raycastTarget = false;
        }
        var graph = new GameObject("Lines", typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<LineGraph>();
        graph.transform.SetParent(frame.transform, false);
        graph.rectTransform.sizeDelta = new Vector2(w - 16f, h - 16f);
        graph.raycastTarget = false;
        var max = MakeText(root, font, "", 16, TextAnchor.UpperLeft, HoloUI.Muted, new Vector2(x + 10f, y + h / 2f - 16f), new Vector2(w - 20f, 24f));
        var end = MakeText(root, font, "", 16, TextAnchor.MiddleRight, HoloUI.Muted, new Vector2(x, y - h / 2f - 14f), new Vector2(w, 24f));
        MakeText(root, font, "0:00", 16, TextAnchor.MiddleLeft, HoloUI.Muted, new Vector2(x, y - h / 2f - 14f), new Vector2(w, 24f));
        return (graph, max, end);
    }

    static Text MakeText(Transform parent, Font font, string text, int size, TextAnchor align, Color color, Vector2 pos, Vector2 box)
    {
        var t = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
        t.transform.SetParent(parent, false);
        t.font = font;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.text = text;
        t.raycastTarget = false;
        t.rectTransform.anchoredPosition = pos;
        t.rectTransform.sizeDelta = box;
        return t;
    }

    public void Show(bool on)
    {
        gameObject.SetActive(on);
        if (!on) return;
        float endTime = 1f;
        int armyTop = 1, earnedTop = 1;
        army.lines.Clear();
        earned.lines.Clear();
        var names = new System.Text.StringBuilder();
        foreach (var s in MatchStats.Timeline)
        {
            Color c = Net.ColorOf(s.team);
            army.lines.Add((c, s.army));
            earned.lines.Add((c, s.earned));
            foreach (var p in s.army) { endTime = Mathf.Max(endTime, p.x); armyTop = Mathf.Max(armyTop, (int)p.y); }
            foreach (var p in s.earned) earnedTop = Mathf.Max(earnedTop, (int)p.y);
            names.Append($"<color=#{ColorUtility.ToHtmlStringRGB(c)}><b>{nameOf(s.team)}</b></color>      ");
        }
        float start = MatchStats.Timeline.Count > 0 && MatchStats.Timeline[0].army.Count > 0 ? MatchStats.Timeline[0].army[0].x : 0f;
        Set(army, armyMax, armyEnd, start, endTime, Nice(armyTop));
        Set(earned, earnedMax, earnedEnd, start, endTime, Nice(earnedTop));
        legend.text = MatchStats.Timeline.Count > 0 ? names.ToString() : "<color=#6A7690>No data yet: the graphs fill in every 5 seconds of play.</color>";
    }

    static void Set(LineGraph g, Text max, Text end, float start, float endTime, int top)
    {
        g.minX = start;
        g.maxX = Mathf.Max(start + 1f, endTime);
        g.maxY = top;
        g.SetVerticesDirty();
        max.text = $"${top:N0}";
        end.text = $"{(int)endTime / 60}:{(int)endTime % 60:00}";
    }

    static int Nice(int v)
    {
        int step = 1;
        while (true)
        {
            foreach (int m in new[] { 1, 2, 5 }) if (step * m >= v) return step * m;
            step *= 10;
        }
    }
}

public class LineGraph : MaskableGraphic
{
    public readonly List<(Color color, List<Vector2> points)> lines = new();
    public float minX, maxX = 1f, maxY = 1f, width = 3f;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        var r = rectTransform.rect;
        Vector2 P(Vector2 p) => new(r.xMin + (p.x - minX) / Mathf.Max(0.001f, maxX - minX) * r.width, r.yMin + p.y / Mathf.Max(1f, maxY) * r.height);
        foreach (var (c, pts) in lines)
            for (int i = 1; i < pts.Count; i++) Segment(vh, P(pts[i - 1]), P(pts[i]), c);
    }

    void Segment(VertexHelper vh, Vector2 a, Vector2 b, Color c)
    {
        Vector2 dir = b - a;
        if (dir.sqrMagnitude < 0.0001f) return;
        Vector2 n = Vector2.Perpendicular(dir.normalized) * width * 0.5f;
        int i = vh.currentVertCount;
        vh.AddVert(a - n, c, Vector2.zero);
        vh.AddVert(a + n, c, Vector2.zero);
        vh.AddVert(b + n, c, Vector2.zero);
        vh.AddVert(b - n, c, Vector2.zero);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i, i + 2, i + 3);
    }
}
