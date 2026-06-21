public interface Interactable
{
    void Interact();
    void ShowPopup();
    void HidePopup();
    // New methods for the highlight
    void SetHighlight(bool active);
}