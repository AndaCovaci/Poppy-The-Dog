using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class DogHouseTutorial : MonoBehaviour
{
    private GameObject _popup;
    private int _tutorialStep = 0; // 0 = Press M, 1 = Drop item text

    private void Start()
    {
        StartCoroutine(TutorialSequence());
    }

    private IEnumerator TutorialSequence()
    {
        // Wait a tiny bit for the player and scene to be fully ready
        yield return new WaitForSeconds(0.5f);

        PlayerWalk player = Object.FindFirstObjectByType<PlayerWalk>();
        if (player == null)
        {
            Destroy(gameObject);
            yield break;
        }

        // Step 1: Show "Press M to open the map"
        _popup = InteractionUtils.CreatePopup(player.transform, "Press M to open the map", new Vector3(0, 1.5f, 0));
        _popup.SetActive(true);
        _tutorialStep = 0;

        // Wait until M is pressed
        while (_tutorialStep == 0)
        {
            if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
            {
                _tutorialStep = 1;
            }
            yield return null;
        }

        // Wait for Map Panel to open completely
        yield return new WaitForSeconds(0.2f);

        // Step 2: Show "Remember, you can drops items inside the checkpoint to store"
        if (_popup != null) Destroy(_popup);
        
        _popup = InteractionUtils.CreatePopup(player.transform, "Remember, you can drop items inside the checkpoint to store", new Vector3(0, 1.5f, 0));
        _popup.SetActive(true);

        // Wait a few seconds for the player to read it
        yield return new WaitForSeconds(5f);

        if (_popup != null) Destroy(_popup);

        // Mark as done
        PlayerPrefs.SetInt("DogHouseTutorialDone", 1);
        PlayerPrefs.Save();
        
        Destroy(gameObject);
    }
}
