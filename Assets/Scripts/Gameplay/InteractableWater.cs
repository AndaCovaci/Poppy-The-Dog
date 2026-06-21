using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class InteractableWater : MonoBehaviour
{
    [Header("Visuals")]
    [Tooltip("The material to use for the water (should be transparent/blue)")]
    public Material WaterMaterial;
    [Tooltip("Particle system prefab to spawn when something hits the water")]
    public GameObject SplashParticles;
    [Tooltip("How many points make up the water surface. Higher = smoother waves.")]
    public int Resolution = 50;

    [Header("Spring Physics")]
    public float SpringConstant = 0.02f;
    public float Damping = 0.04f;
    public float Spread = 0.05f;
    [Tooltip("How strongly objects hitting the water affect the waves")]
    public float ImpactForceMultiplier = 0.15f;

    [Header("Sorting")]
    public string SortingLayerName = "Default";
    public int OrderInLayer = 5;

    private float[] _yPositions;
    private float[] _velocities;
    private float[] _accelerations;

    private Mesh _mesh;
    private Vector3[] _vertices;
    private BoxCollider2D _boxColl;
    private float _waterTop;
    private float _width;
    private float _height;

    private void Awake()
    {
        _boxColl = GetComponent<BoxCollider2D>();
        
        // Only set to trigger in play mode to avoid weird editor physics behavior
        if (Application.isPlaying)
        {
            _boxColl.isTrigger = true;
        }

        MeshRenderer mr = GetComponent<MeshRenderer>();
        if (mr != null)
        {
            mr.sortingLayerName = SortingLayerName;
            mr.sortingOrder = OrderInLayer;
            
            if (WaterMaterial != null)
            {
                mr.sharedMaterial = WaterMaterial;
            }
        }

        InitializeWater();
    }

    private void Update()
    {
        // Physics update moved to FixedUpdate.
    }

    private void InitializeWater()
    {
        _width = _boxColl.size.x;
        _height = _boxColl.size.y;
        _waterTop = _height / 2f;

        _yPositions = new float[Resolution];
        _velocities = new float[Resolution];
        _accelerations = new float[Resolution];

        if (_mesh == null)
        {
            _mesh = new Mesh();
            _mesh.name = "WaterMesh";
            // CRITICAL FIX: HideAndDontSave prevents Unity from trying to save this generated mesh into the scene file or asset database!
            _mesh.hideFlags = HideFlags.HideAndDontSave; 
            _mesh.MarkDynamic();
            
            if (Application.isPlaying)
                GetComponent<MeshFilter>().mesh = _mesh;
            else
                GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        _vertices = new Vector3[Resolution * 2];
        Vector2[] uv = new Vector2[Resolution * 2];
        int[] triangles = new int[(Resolution - 1) * 6];

        for (int i = 0; i < Resolution; i++)
        {
            float xPos = (i / (float)(Resolution - 1)) * _width - (_width / 2f);
            _yPositions[i] = _waterTop;
            _velocities[i] = 0;
            _accelerations[i] = 0;

            // Top vertex
            _vertices[i] = new Vector3(xPos, _waterTop, 0);
            uv[i] = new Vector2((float)i / (Resolution - 1), 1);

            // Bottom vertex
            _vertices[i + Resolution] = new Vector3(xPos, -_height / 2f, 0);
            uv[i + Resolution] = new Vector2((float)i / (Resolution - 1), 0);
        }

        int t = 0;
        for (int i = 0; i < Resolution - 1; i++)
        {
            triangles[t++] = i;
            triangles[t++] = i + Resolution;
            triangles[t++] = i + 1;

            triangles[t++] = i + 1;
            triangles[t++] = i + Resolution;
            triangles[t++] = i + Resolution + 1;
        }

        _mesh.vertices = _vertices;
        _mesh.uv = uv;
        _mesh.triangles = triangles;
        _mesh.RecalculateNormals();
        _mesh.RecalculateBounds();
    }

    private void FixedUpdate()
    {

        if (_yPositions == null || _yPositions.Length != Resolution) return;

        // 1. Hooke's Law (Springs)
        for (int i = 0; i < Resolution; i++)
        {
            float displacement = _yPositions[i] - _waterTop;
            _accelerations[i] = -SpringConstant * displacement - Damping * _velocities[i];
            _velocities[i] += _accelerations[i];
            _yPositions[i] += _velocities[i];
        }

        // 2. Wave Propagation
        float[] leftDeltas = new float[Resolution];
        float[] rightDeltas = new float[Resolution];

        for (int j = 0; j < 8; j++)
        {
            for (int i = 0; i < Resolution; i++)
            {
                if (i > 0)
                {
                    leftDeltas[i] = Spread * (_yPositions[i] - _yPositions[i - 1]);
                    _velocities[i - 1] += leftDeltas[i];
                }
                if (i < Resolution - 1)
                {
                    rightDeltas[i] = Spread * (_yPositions[i] - _yPositions[i + 1]);
                    _velocities[i + 1] += rightDeltas[i];
                }
            }

            for (int i = 0; i < Resolution; i++)
            {
                if (i > 0) _yPositions[i - 1] += leftDeltas[i];
                if (i < Resolution - 1) _yPositions[i + 1] += rightDeltas[i];
            }
        }

        // 3. Update Mesh
        for (int i = 0; i < Resolution; i++)
        {
            _vertices[i].y = _yPositions[i];
        }
        _mesh.vertices = _vertices;
    }

    public void Splash(float worldXPosition, float velocity)
    {
        if (_velocities == null || _velocities.Length != Resolution) return;

        float localX = worldXPosition - transform.position.x;
        int index = Mathf.RoundToInt(((localX + _width / 2f) / _width) * (Resolution - 1));

        if (index >= 0 && index < Resolution)
        {
            _velocities[index] = velocity;
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!Application.isPlaying) return;

        Rigidbody2D rb = collision.GetComponentInParent<Rigidbody2D>();
        if (rb != null)
        {
            // Calculate splash force based on fall speed
            float impactForce = rb.linearVelocity.y * ImpactForceMultiplier;
            // Clamp it so it doesn't get ridiculously large
            impactForce = Mathf.Clamp(impactForce, -1.5f, 1.5f);
            
            Splash(collision.transform.position.x, impactForce);

            // Spawn Particles
            if (SplashParticles != null)
            {
                // Spawn exactly at the water's surface level
                float waterSurfaceWorldY = transform.position.y + _waterTop;
                Vector3 spawnPos = new Vector3(collision.transform.position.x, waterSurfaceWorldY, 0f);
                
                GameObject splash = Instantiate(SplashParticles, spawnPos, Quaternion.identity);
                Destroy(splash, 2.0f);
            }
        }
    }
}
