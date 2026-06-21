using UnityEngine;
using UnityEngine.InputSystem;

public class TutorialTrigger : MonoBehaviour
{
    public enum TriggerType { Dash, Bark, DropDown, Dig, EnterCheckpoint, EatMushroom }
    
    [Header("Tutorial Settings")]
    public TriggerType TutorialType;
    public string PopupText;
    [Tooltip("If true, the popup will float above Poppy's head instead of the trigger object.")]
    public bool AttachToPlayer = false;
    
    private GameObject _popup;
    private bool _playerInside = false;
    private PlayerWalk _player;
    private bool _completed = false;

    private string PrefsKey => "TutorialDone_" + TutorialType.ToString();

    private void Start()
    {
        if (PlayerPrefs.GetInt(PrefsKey, 0) == 1)
        {
            _completed = true;
            return;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (_completed || PlayerPrefs.GetInt(PrefsKey, 0) == 1) 
        {
            _completed = true;
            return;
        }
        
        PlayerWalk pw = collision.GetComponent<PlayerWalk>();
        if (pw != null)
        {
            _playerInside = true;
            _player = pw;
            
            if (_popup == null)
            {
                Transform parent = AttachToPlayer ? pw.transform : this.transform;
                _popup = InteractionUtils.CreatePopup(parent, PopupText, new Vector3(0, 1.5f, 0));
            }
            
            _popup.SetActive(true);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (_completed) return;
        
        PlayerWalk pw = collision.GetComponent<PlayerWalk>();
        if (pw != null)
        {
            _playerInside = false;
            if (_popup != null) _popup.SetActive(false);
        }
    }

    private void Update()
    {
        if (!_playerInside || _completed || _popup == null) return;

        // Special check: Do not show Bark tutorial until Dash is done
        if (TutorialType == TriggerType.Bark && PlayerPrefs.GetInt("TutorialDone_Dash", 0) == 0)
        {
            if (_popup.activeSelf) _popup.SetActive(false);
            return;
        }
        else if (TutorialType == TriggerType.Bark && !_popup.activeSelf)
        {
            _popup.SetActive(true);
        }

        if (!_popup.activeSelf) return;

        bool actionPerformed = false;

        switch (TutorialType)
        {
            case TriggerType.Dash:
                if (Keyboard.current != null && Keyboard.current.shiftKey.wasPressedThisFrame) actionPerformed = true;
                break;
            case TriggerType.Bark:
                if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) actionPerformed = true;
                break;
            case TriggerType.DropDown:
                if (Keyboard.current != null && Keyboard.current.sKey.isPressed) actionPerformed = true;
                break;
            case TriggerType.Dig:
            case TriggerType.EnterCheckpoint:
            case TriggerType.EatMushroom:
                if (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) actionPerformed = true;
                break;
        }

        if (actionPerformed)
        {
            _completed = true;
            PlayerPrefs.SetInt(PrefsKey, 1);
            PlayerPrefs.Save();
            
            if (_popup != null) Destroy(_popup);
        }
    }
}
