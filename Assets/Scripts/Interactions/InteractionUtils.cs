using UnityEngine;
using UnityEngine.UI;
using TMPro;

public static class InteractionUtils
{
    public static GameObject CreatePopup(Transform parent, string text, Vector3 localPos)
    {
        GlobalCustomization gc = Resources.Load<GlobalCustomization>("GlobalCustomization");

        GameObject canvasGO = new GameObject("PopupCanvas");
        canvasGO.transform.SetParent(parent);
        canvasGO.transform.localPosition = localPos;
        
        // Compensate for parent's scale so the text is ALWAYS the exact same global size!
        Vector3 pScale = parent.lossyScale;
        canvasGO.transform.localScale = new Vector3(0.004f / pScale.x, 0.004f / pScale.y, 0.004f / pScale.z);

        // Add our anti-flip script so it constantly stays upright even if the parent turns around
        canvasGO.AddComponent<KeepUnflipped>();

        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        
        // Bundle the object and the popup into a single Sorting Group!
        // This guarantees the popup is always in front of the object, 
        // but obeys the exact same depth-sorting as the object relative to Poppy!
        SpriteRenderer parentSr = parent.GetComponentInChildren<SpriteRenderer>();
        if (parentSr != null)
        {
            UnityEngine.Rendering.SortingGroup sg = parent.gameObject.GetComponent<UnityEngine.Rendering.SortingGroup>();
            if (sg == null)
            {
                sg = parent.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
                sg.sortingLayerID = parentSr.sortingLayerID;
                sg.sortingOrder = parentSr.sortingOrder;
            }
            canvas.sortingLayerID = parentSr.sortingLayerID;
            canvas.sortingOrder = parentSr.sortingOrder + 1;
        }
        else
        {
            canvas.sortingOrder = 10;
        }

        // Background Image
        GameObject bgGO = new GameObject("Background");
        bgGO.transform.SetParent(canvasGO.transform, false);
        Image bgImg = bgGO.AddComponent<Image>();
        bgImg.type = Image.Type.Sliced;
        
        if (gc != null && gc.InteractionBackgroundSprite != null) 
            bgImg.sprite = gc.InteractionBackgroundSprite;
        
        if (gc != null) 
            bgImg.color = gc.InteractionBackgroundColor;
        else 
            bgImg.color = new Color(1, 1, 1, 0.9f);

        // Layout components to auto-fit text
        HorizontalLayoutGroup hlg = bgGO.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.padding = new RectOffset(40, 40, 20, 20); // Thick padding so the bubble looks nice
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        
        ContentSizeFitter csf = bgGO.AddComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // Text
        GameObject textGO = new GameObject("Text");
        textGO.transform.SetParent(bgGO.transform, false);
        TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = 28; // Large enough to be crisp
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.black;
        
        if (gc != null && gc.InteractionFont != null) 
            tmp.font = gc.InteractionFont;

        canvasGO.SetActive(false);
        return canvasGO;
    }
}

public class KeepUnflipped : MonoBehaviour
{
    private void LateUpdate()
    {
        if (transform.parent != null)
        {
            Vector3 pScale = transform.parent.lossyScale;
            float pX = pScale.x != 0 ? pScale.x : 1f;
            float pY = pScale.y != 0 ? pScale.y : 1f;
            float pZ = pScale.z != 0 ? pScale.z : 1f;

            // Divide by the actual scale (including negative sign) 
            // so that if parent is negative, child is negative, making the world scale strictly positive!
            transform.localScale = new Vector3(
                0.004f / pX,
                0.004f / pY,
                0.004f / pZ
            );
        }
    }
}
