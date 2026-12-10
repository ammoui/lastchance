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
        panel.localPosition = new Vector3(-0.31f, 0.19f, 1.15f);
        panel.localScale = Vector3.one * 0.00145f;
        panel.sizeDelta = new Vector2(166f, 166f);
        root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;

        AddImage(panel, "Frame", Vector2.zero, panel.sizeDelta, new Color(0.31f, 0.24f, 0.16f));
        AddImage(panel, "Background", Vector2.zero, new Vector2(158f, 158f),
            new Color(0.07f, 0.085f, 0.09f, 0.97f));
        var points = RuneRecognizer.SparkTemplate;
        var ink = new Color(0.49f, 0.83f, 0.80f);
        Vector2 previous = Vector2.zero;
        for (int i = 0; i < points.Count; i++)
        {
            Vector2 point = points[i] * 126f + new Vector2(-47f, -63f);
            if (i > 0)
            {
                Vector2 delta = point - previous;
                var stroke = AddImage(panel, "Stroke", (point + previous) * 0.5f,
                    new Vector2(delta.magnitude + 9f, 11f), ink);
                stroke.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            }
            previous = point;
        }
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
}
