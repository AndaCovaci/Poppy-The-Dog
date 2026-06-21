using UnityEngine;
using TMPro;

[System.Serializable]
public class DialogueLine
{
    [Tooltip("The name of the character speaking. Leave empty to hide the nameplate.")]
    public string SpeakerName;
    [TextArea(2, 4)]
    public string Text;
}

[CreateAssetMenu(fileName = "NewDialogueStyle", menuName = "Dialogue/Dialogue Style")]
public class DialogueSettings : ScriptableObject
{
    public TMP_FontAsset CustomFont;
    public Color TextColor = Color.white;
    public Color NamePlateColor = new Color(1f, 0.8f, 0.2f, 1f); // Golden/yellow for the name plate text
    public Color BackgroundColor = new Color(0f, 0f, 0f, 0.78f);
    public float TypewriterSpeed = 0.05f; // seconds per character
    public float SecondsPerLine = 2f;     // delay after typing finishes
    public AudioClip DialogueSound;
}
