using UnityEngine;
using UnityEngine.UI;

public sealed class HealthBarUI : MonoBehaviour
{
    private static Sprite heroFill;
    private static Sprite enemyFill;
    private Image fill;
    private Text label;

    public static HealthBarUI Create(Transform parent, Vector3 position, bool player)
    {
        var root = new GameObject("HealthBar", typeof(RectTransform), typeof(Canvas));
        root.transform.SetParent(parent, false);
        root.transform.localPosition = position;
        root.transform.localScale = Vector3.one * (player ? 0.001f : 0.0012f);
        root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
        var bar = root.AddComponent<HealthBarUI>();
        string variant = player ? "hero" : "enemy";
        AddImage(root.transform, "Frame", variant, Vector2.zero, new Vector2(640f, 176f), false);
        bar.fill = AddImage(root.transform, "Fill", variant,
            player ? new Vector2(-3f, -2f) : new Vector2(-11f, 1f),
            player ? new Vector2(500f, 18f) : new Vector2(345f, 24f), true);

        if (player)
        {
            var textObject = new GameObject("HealthLabel", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(root.transform, false);
            bar.label = textObject.GetComponent<Text>();
            bar.label.rectTransform.sizeDelta = new Vector2(420f, 44f);
            bar.label.rectTransform.anchoredPosition = new Vector2(0f, 47f);
            bar.label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            bar.label.fontSize = 30;
            bar.label.alignment = TextAnchor.MiddleCenter;
            bar.label.raycastTarget = false;
        }

        return bar;
    }

    private static Image AddImage(Transform parent, string part, string variant,
        Vector2 position, Vector2 size, bool isFill)
    {
        var element = new GameObject(part, typeof(RectTransform), typeof(Image));
        element.transform.SetParent(parent, false);
        var image = element.GetComponent<Image>();
        image.rectTransform.sizeDelta = size;
        image.rectTransform.anchoredPosition = position;
        image.raycastTarget = false;
        string path = $"HealthBar/Health_{part}_{variant}";
        image.sprite = Resources.Load<Sprite>(path);
        if (isFill)
        {
            Sprite source = image.sprite;
            if (source != null)
            {
                Rect bounds = variant == "hero"
                    ? new Rect(149f, 195f, 1288f, 42f)
                    : new Rect(339f, 195f, 869f, 57f);
                var texture = source.texture;
                float scaleX = texture.width / 1600f;
                float scaleY = texture.height / 440f;
                bounds = new Rect(bounds.x * scaleX, bounds.y * scaleY,
                    bounds.width * scaleX, bounds.height * scaleY);
                ref Sprite cropped = ref (variant == "hero" ? ref heroFill : ref enemyFill);
                if (cropped == null)
                    cropped = Sprite.Create(texture, bounds, new Vector2(0.5f, 0.5f));
                image.sprite = cropped;
            }
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
        }

        return image;
    }

    public void ShowDefeat()
    {
        label.rectTransform.sizeDelta = new Vector2(640f, 100f);
        label.rectTransform.anchoredPosition = new Vector2(0f, 270f);
        label.color = Color.white;
        label.fontSize = 42;
        label.gameObject.AddComponent<Outline>().effectDistance = new Vector2(2f, -2f);
        label.text = "Поражение\nВозвращение в лобби";
    }

    public void SetHealth(int current, int maximum)
    {
        fill.fillAmount = maximum > 0 ? Mathf.Clamp01((float)current / maximum) : 0f;
        if (label != null)
            label.text = $"Здоровье  {current} / {maximum}";
    }
}
