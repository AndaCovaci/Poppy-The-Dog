using UnityEngine;

// Marker component: attach this to items that Poppy VOLUNTARILY dropped.
// Only items with this tag will be accepted as seagull bribes.
public class BribeItem : MonoBehaviour
{
    // Auto-destroy the marker after 30 seconds so stale drops don't linger forever
    public float Lifetime = 30f;

    private void Start()
    {
        Destroy(this, Lifetime);
    }
}
