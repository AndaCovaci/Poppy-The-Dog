using UnityEngine;
using TMPro;

[CreateAssetMenu(fileName = "GlobalCustomization", menuName = "Customization/Global Customization")]
public class GlobalCustomization : ScriptableObject
{
    [Header("Typography")]
    [Tooltip("The font used for all NPC and player conversations.")]
    public TMP_FontAsset DialogueFont;
    
    [Tooltip("The font used for 3D interactions (Press E to Interact, etc.)")]
    public TMP_FontAsset InteractionFont;
    
    [Tooltip("The font used for the HUD, Waypoints, and Menus")]
    public TMP_FontAsset MainUIFont;

    [Header("Interaction Popups")]
    public Sprite InteractionBackgroundSprite;
    public Color InteractionBackgroundColor = new Color(1f, 1f, 1f, 0.9f);

    [Header("Dialogue Settings")]
    public Color DialogueTextColor = Color.white;
    public Color DialogueNamePlateColor = new Color(1f, 0.8f, 0.2f, 1f); 
    public Color DialogueBackgroundColor = new Color(0f, 0f, 0f, 0.78f);
    public float TypewriterSpeed = 0.05f;
    public float SecondsPerLine = 2f;
    public AudioClip DialogueSound;

    [Header("Waypoint UI Settings")]
    public Color WaypointTitleColor = Color.white;
    public Color WaypointButtonTextColor = Color.white;
    public Color WaypointBackgroundColor = new Color(0, 0, 0, 0.8f);
    public Sprite WaypointButtonSprite;
    public Color WaypointButtonDefaultColor = new Color(0.2f, 0.6f, 1f, 1f);
    public Color WaypointButtonCurrentColor = new Color(0.2f, 0.8f, 0.3f, 1f);
    public Sprite WaypointCloseIcon;
    public Color WaypointCloseButtonColor = new Color(0.8f, 0.2f, 0.2f, 1f);
}
