using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class ZombieSpawner : MonoBehaviour
{
    [Header("Zombie Prefab")]
    [Tooltip("The zombie prefab (should have ZombieBehav + NavMeshAgent).")]
    [SerializeField] GameObject zombiePrefab;

    [Header("Spawn Points")]
    [Tooltip("Objects named 'Zombie Spawn 2' and 'Zombie Spawn 3' in the scene.")]
    [SerializeField] Transform[] spawnPoints; // drag the two spawn objects here

    [Header("Spawning")]
    [SerializeField] float spawnInterval = 8f;      // seconds between spawns
    [SerializeField] int maxZombies = 15;           // cap to avoid lag
    [SerializeField] bool spawnOnStart = true;

    [Header("Spread")]
    [SerializeField] float spawnRadius = 2f;        // random offset around spawn point
    [SerializeField] float minDistanceBetween = 1.5f; // avoid stacking

    List<GameObject> activeZombies = new List<GameObject>();
    float spawnTimer;
    int spawnPointIndex = 0;

    void Start()
    {
        // Auto-find spawn points by name if not assigned in Inspector
        if (spawnPoints == null || spawnPoints.Length == 0)
        {
            GameObject sp2 = GameObject.Find("Zombie Spawn 2");
            GameObject sp3 = GameObject.Find("Zombie Spawn 3");
            var list = new List<Transform>();
            if (sp2 != null) list.Add(sp2.transform);
            if (sp3 != null) list.Add(sp3.transform);
            spawnPoints = list.ToArray();
            Debug.Log($"ZombieSpawner: Auto-found {spawnPoints.Length} spawn points.");
        }

        if (zombiePrefab == null)
            Debug.LogError("ZombieSpawner: No zombiePrefab assigned!", this);

        // Start at 0 so first spawn happens after ONE full interval
        spawnTimer = 0f;
    }

    void Update()
    {
        if (zombiePrefab == null || spawnPoints == null || spawnPoints.Length == 0) return;

        // Clean up null entries (dead zombies)
        activeZombies.RemoveAll(z => z == null);

        // Cap check
        if (activeZombies.Count >= maxZombies) return;

        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval)
        {
            spawnTimer = 0f;
            SpawnOne();
        }
    }

    void SpawnOne()
    {
        // Pick next spawn point (alternates between 2 and 3)
        Transform spawnPoint = spawnPoints[spawnPointIndex % spawnPoints.Length];
        spawnPointIndex++;

        // Random offset around spawn point so they don't stack perfectly
        Vector3 spawnPos = spawnPoint.position;
        Vector2 randCircle = Random.insideUnitCircle * spawnRadius;
        spawnPos += new Vector3(randCircle.x, 0f, randCircle.y);

        // Ensure position is on NavMesh
        if (UnityEngine.AI.NavMesh.SamplePosition(spawnPos, out UnityEngine.AI.NavMeshHit hit, 3f, UnityEngine.AI.NavMesh.AllAreas))
            spawnPos = hit.position;
        else
        {
            Debug.LogWarning($"ZombieSpawner: Spawn point {spawnPoint.name} not on NavMesh! Skipping.");
            return;
        }

        // SAFETY: Don't spawn near the player!
        GameObject player = GameObject.FindGameObjectWithTag("Player");
        float minDistFromPlayer = 10f; // minimum 10 units from player
        if (player != null && Vector3.Distance(player.transform.position, spawnPos) < minDistFromPlayer)
        {
            Debug.Log($"ZombieSpawner: Spawn pos too close to player ({Vector3.Distance(player.transform.position, spawnPos):F1}m), skipping.");
            return;
        }

        // Check not too close to existing zombies
        foreach (var z in activeZombies)
        {
            if (z != null && Vector3.Distance(z.transform.position, spawnPos) < minDistanceBetween)
            {
                // Too close, skip this spawn
                return;
            }
        }

        // Instantiate
        GameObject zombie = Instantiate(zombiePrefab, spawnPos, Quaternion.identity);
        zombie.name = $"Zombie_{spawnPointIndex}";

        // Make sure it has ZombieBehav and targets the player
        var behav = zombie.GetComponent<ZombieBehav>();
        if (behav != null && behav.playerTarget == null)
        {
            if (player != null) behav.playerTarget = player.transform;
        }

        activeZombies.Add(zombie);
        Debug.Log($"Spawned {zombie.name} at {spawnPoint.name} pos={spawnPos} (total: {activeZombies.Count})");
    }

    // Call this to force a spawn (e.g., from a trigger or event)
    public void ForceSpawn()
    {
        spawnTimer = spawnInterval;
    }

    void OnDrawGizmosSelected()
    {
        if (spawnPoints != null)
        {
            Gizmos.color = Color.green;
            foreach (var sp in spawnPoints)
            {
                if (sp != null)
                {
                    Gizmos.DrawWireSphere(sp.position, spawnRadius);
                    Gizmos.DrawIcon(sp.position, "d_AI NavMeshAgent Icon.png", true);
                }
            }
        }
    }
}