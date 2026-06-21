using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class HouseEntrance : MonoBehaviour, Interactable
{
    [Header("Traversal")]
    public string TargetScene = "House";
    
    [Header("UI")]
    public GameObject PopupE;
    public Material HighlightMat;
    
    private SpriteRenderer _sprite;
    private Material _defaultMat;

    private void Start()
    {
        _sprite = GetComponent<SpriteRenderer>();
        if (_sprite != null) 
        {
            _defaultMat = _sprite.material;
        }

        if (PopupE != null) 
        {
            PopupE.SetActive(false);
        }
    }

    public void Interact()
    {
        Debug.Log("HouseEntrance: Poppy entered the house!");
        
        // Ensure the player is not forcefully respawned at a checkpoint inside the house
        if (GameManager.instance != null)
        {
            GameManager.instance.SpawnAtCheckpoint = false;
            GameManager.instance.ReturningToHouse = true;
        }

        SceneManager.LoadScene(TargetScene);
    }

    public void ShowPopup()
    {
        if (PopupE != null) 
        {
            PopupE.SetActive(true);
        }
    }

    public void HidePopup()
    {
        if (PopupE != null) 
        {
            PopupE.SetActive(false);
        }
    }

    public void SetHighlight(bool active)
    {
        if (_sprite != null && HighlightMat != null)
        {
            _sprite.material = active ? HighlightMat : _defaultMat;
        }
    }
}
