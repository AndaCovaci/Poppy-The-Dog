using UnityEngine;
using UnityEngine.UIElements;

public class ParallaxController : MonoBehaviour
{
    //Code for this part of Poppy The Dog was done with the help of following tutorial: https://www.youtube.com/watch?v=ZYZfKbLxoHI

    Transform cam; //main camera
    Vector3 camStartPos;
    float distance; //distance between camera start position and its current position 

    GameObject[] backgrounds;
    Material[] mat;
    float[] backSpeed;
    float farthestBack;

    [Range(0.01f,0.05f)]
    public float parallaxSpeed;
    
    [Range(0f, 0.05f)]
    public float maxBlur = 0.02f;
    
    void Start()
    {
        cam = Camera.main.transform;
        camStartPos = cam.position;

        int backCount = transform.childCount;
        mat=new Material[backCount];
        backSpeed= new float[backCount];
        backgrounds= new GameObject[backCount];

        for (int i = 0; i < backCount; i++)
        {
            backgrounds[i] = transform.GetChild(i).gameObject;
            mat[i] = backgrounds[i].GetComponent<Renderer>().material;
        }

        BackSpeedCalculate(backCount);

        Shader blurShader = Shader.Find("Custom/ParallaxBlur");
        if (blurShader != null)
        {
            for (int i = 0; i < backCount; i++)
            {
                mat[i].shader = blurShader;
                float blurAmount = (1f - backSpeed[i]) * maxBlur;
                mat[i].SetFloat("_BlurSize", blurAmount);
            }
        }
    }

    void BackSpeedCalculate(int backCount)
    {
        for (int i = 0; i < backCount; i++) //find the farthest bg
        {
            if ((backgrounds[i].transform.position.z - cam.position.z) > farthestBack)
            {
                farthestBack = backgrounds[i].transform.position.z - cam.position.z;

            }
        }

        for (int i = 0; i < backCount; i++) //set the speed of backgrounds
        {
            backSpeed[i] = 1 - (backgrounds[i].transform.position.z - cam.position.z) / farthestBack;
        }
    }

    private void LateUpdate()
    {
        distance = cam.position.x - camStartPos.x;
        transform.position = new Vector3(cam.position.x, transform.position.y, 0);
        for (int i = 0; i < backgrounds.Length; i++)
        {
            float speed = backSpeed[i] * parallaxSpeed;
            mat[i].SetTextureOffset("_MainTex", new Vector2(distance, 0) * speed);

        }

    }
}
