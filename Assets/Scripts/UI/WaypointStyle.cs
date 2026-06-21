using UnityEngine;
using TMPro;

[CreateAssetMenu(fileName = "NewWaypointStyle", menuName = "Waypoint/Waypoint Style")]
public class WaypointStyle : ScriptableObject
{
    [Header("Typography")]
    public TMP_FontAsset CustomFont;
    public Color TitleColor = Color.white;
    public Color ButtonTextColor = Color.white;

    [Header("Backgrounds & Buttons")]
    public Color BackgroundColor = new Color(0, 0, 0, 0.8f);
    public Sprite ButtonSprite;
    public Color ButtonDefaultColor = new Color(0.2f, 0.6f, 1f, 1f); // Blueish
    public Color ButtonCurrentColor = new Color(0.2f, 0.8f, 0.3f, 1f); // Greenish

    [Header("Close Button")]
    public Sprite CloseIcon;
    public Color CloseButtonColor = new Color(0.8f, 0.2f, 0.2f, 1f);
}
