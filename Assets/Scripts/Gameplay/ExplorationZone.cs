using UnityEngine;

public class ExplorationZone : MonoBehaviour
{
    [Tooltip("This MUST match the name of the 'Fog' object in your Map UI.")]
    public string RegionName;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            if (MapManager.instance != null)
            {
                MapManager.instance.DiscoverRegion(RegionName);
            }
        }
    }
}
