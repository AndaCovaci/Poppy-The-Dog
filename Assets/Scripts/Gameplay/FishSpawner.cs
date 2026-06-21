using UnityEngine;

public class FishSpawner : MonoBehaviour
{
    public GameObject FishPrefab;
    public int TargetFishCount = 5;
    public float SpawnInterval = 2f;
    private float _timer = 0f;
    private Collider2D _spawnArea;

    void Start()
    {
        _spawnArea = GetComponent<Collider2D>();
    }

    void Update()
    {
        _timer += Time.deltaTime;
        if (_timer >= SpawnInterval)
        {
            _timer = 0f;
            CheckAndSpawnFish();
        }
    }

    private void CheckAndSpawnFish()
    {
        FishInteraction[] activeFish = Object.FindObjectsByType<FishInteraction>(FindObjectsSortMode.None);
        
        if (activeFish.Length < TargetFishCount && FishPrefab != null && _spawnArea != null)
        {
            SpawnFish();
        }
    }

    private void SpawnFish()
    {
        Bounds bounds = _spawnArea.bounds;
        float randomX = Random.Range(bounds.min.x, bounds.max.x);
        float randomY = Random.Range(bounds.min.y, bounds.max.y);
        
        Vector3 spawnPosition = new Vector3(randomX, randomY, transform.position.z);
        
        Instantiate(FishPrefab, spawnPosition, Quaternion.identity);
    }
}
