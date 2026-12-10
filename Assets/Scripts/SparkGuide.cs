using UnityEngine;
using UnityEngine.UI;

internal static class SparkGuide
{
    internal static void Create(Transform camera)
    {
        if (camera.Find("SparkGuide") != null)
            return;
        var root = new GameObject("SparkGuide", typeof(RectTransform), typeof(Canvas));
        var panel = (RectTransform)root.transform;
        panel.SetParent(camera, false);
        panel.localPosition = new Vector3(0.31f, -0.07f, 1.15f);
        panel.localScale = Vector3.one * 0.00072f;
        panel.sizeDelta = new Vector2(280f, 262f);
        root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

        AddImage(panel, "Background", Vector2.zero, panel.sizeDelta, new Color(0.03f, 0.06f, 0.09f, 0.95f));
        AddText(panel, "ИСКРА", 106f, 28);
        AddText(panel, "Зажми правый курок", -62f, 24);
        AddText(panel, "Обведи одним штрихом", -89f, 23);
        AddText(panel, "Отпусти для выстрела", -115f, 23);

        var points = RuneRecognizer.SparkTemplate;
        var ink = new Color(0.27f, 0.94f, 1f);
        Vector2 previous = Vector2.zero;
        for (int i = 0; i < points.Count; i++)
        {
            Vector2 point = points[i] * 126f + new Vector2(-47f, -42f);
            if (i > 0)
            {
                Vector2 delta = point - previous;
                var stroke = AddImage(panel, "Stroke", (point + previous) * 0.5f,
                    new Vector2(delta.magnitude + 6f, 8f), ink);
                stroke.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            }
            previous = point;
        }
        AddImage(panel, "Start", points[0] * 126f + new Vector2(-47f, -42f),
            new Vector2(15f, 15f), Color.white);
    }

    private static RectTransform AddImage(Transform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        var item = new GameObject(name, typeof(RectTransform), typeof(Image));
        item.transform.SetParent(parent, false);
        var image = item.GetComponent<Image>();
        image.rectTransform.sizeDelta = size;
        image.rectTransform.anchoredPosition = position;
        image.color = color;
        image.raycastTarget = false;
        return image.rectTransform;
    }

    private static void AddText(Transform parent, string caption, float y, int size)
    {
        var item = new GameObject(caption, typeof(RectTransform), typeof(Text));
        item.transform.SetParent(parent, false);
        var text = item.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = caption;
        text.fontSize = size;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.rectTransform.sizeDelta = new Vector2(272f, 32f);
        text.rectTransform.anchoredPosition = new Vector2(0f, y);
    }
}
