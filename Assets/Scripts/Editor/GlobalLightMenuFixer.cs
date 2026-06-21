using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public class GlobalLightMenuFixer
{
    [MenuItem("Tools/Fix Global Lights For Build")]
    public static void FixAllScenes()
    {
        string[] scenePaths = new string[]
        {
            "Assets/Scenes/Hills/Hills.unity",
            "Assets/Scenes/Caves/Caves.unity",
            "Assets/Scenes/House/House.unity"
        };

        foreach (string path in scenePaths)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            
            Light2D[] lights = Object.FindObjectsByType<Light2D>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            bool modified = false;
            foreach (Light2D light in lights)
            {
                if (light.lightType == Light2D.LightType.Global)
                {
                    if (light.enabled)
                    {
                        light.enabled = false;
                        modified = true;
                    }
                    if (light.gameObject.GetComponent<RuntimeGlobalLightEnabler>() == null)
                    {
                        light.gameObject.AddComponent<RuntimeGlobalLightEnabler>();
                        modified = true;
                    }
                }
            }

            if (modified)
            {
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"Fixed Global Lights in {path}");
            }
        }
        
        Debug.Log("All scenes fixed! You can now Build the game.");
    }
}
