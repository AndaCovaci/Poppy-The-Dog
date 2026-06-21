using UnityEngine;

public class SeagullSpawner : MonoBehaviour
{
    public GameObject SeagullPrefab;
    public float SpawnInterval = 8f;
    public int MaxSeagulls = 3;
    public float SpawnRadiusX = 25f;
    
    private float _timer = 0f;

    private void Update()
    {
        _timer += Time.deltaTime;
        if (_timer >= SpawnInterval)
        {
            _timer = 0f;
            CheckAndSpawn();
        }
    }

    private void CheckAndSpawn()
    {
        if (SeagullPrefab == null) return;

        SeagullEnemy[] activeSeagulls = Object.FindObjectsByType<SeagullEnemy>(FindObjectsSortMode.None);
        if (activeSeagulls.Length < MaxSeagulls)
        {
            float randomX = transform.position.x + Random.Range(-SpawnRadiusX, SpawnRadiusX);
            Vector3 spawnPos = new Vector3(randomX, transform.position.y, transform.position.z);
            
            Instantiate(SeagullPrefab, spawnPos, Quaternion.identity);
            Debug.Log("Spawned a new Seagull in the sky!");
        }
    }
    
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        // Draw a line to show where seagulls can spawn
        Gizmos.DrawLine(transform.position - new Vector3(SpawnRadiusX, 0, 0), transform.position + new Vector3(SpawnRadiusX, 0, 0));
    }
}
