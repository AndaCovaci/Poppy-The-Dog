using UnityEngine;
using UnityEngine.Rendering.Universal;

public class RuntimeGlobalLightEnabler : MonoBehaviour
{
    private void Awake()
    {
        Light2D light = GetComponent<Light2D>();
        if (light != null)
        {
            light.enabled = true;
        }
    }
}
