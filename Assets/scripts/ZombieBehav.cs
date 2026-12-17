using UnityEngine;
using UnityEngine.AI;

/// copy of npcbehav made for zombies
/// Zombie AI: uses NavMesh to chase the player.
/// If it touches the player, triggers game over (handled by playermvt.Die()).

public class ZombieBehav : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("The player transform to chase. Auto-finds if empty.")]
    public Transform playerTarget;

    [Header("Movement")]
    [SerializeField] float moveSpeed = 4f;
    [SerializeField] float arriveDistance = 1f;      // how close before "touching"
    [SerializeField] float retargetInterval = 0.5f;  // how often to update path

    [Header("Damage")]
    [SerializeField] int contactDamage = 1; // not used directly, just triggers Die()

    [Header("Sound")]
    [Tooltip("Distance where the player stops hearing this zombie.")]
    [SerializeField] float hearDistance = 18f;
    [Tooltip("Distance where the zombie sound is at full volume.")]
    [SerializeField] float fullVolumeDistance = 3f;
    [Tooltip("Loudest volume of the zombie sound.")]
    [SerializeField, Range(0f, 1f)] float maxVolume = 1f;

    NavMeshAgent agent;
    playermvt playerScript;
    float retargetTimer;
    AudioSource zombieSound;
    AudioListener listener;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        agent.speed = moveSpeed;
        agent.stoppingDistance = arriveDistance * 0.5f;

        //sound: the script controls the volume by distance, so keep it 2D
        zombieSound = GetComponent<AudioSource>();
        if (zombieSound != null)
        {
            zombieSound.playOnAwake = true;
            zombieSound.loop = true;
            zombieSound.spatialBlend = 0f;
            zombieSound.volume = 0f;
        }

        // Auto-find player by tag if not assigned OR if reference is missing (prefab can't hold scene refs)
        if (playerTarget == null || playerTarget.Equals(null))
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) playerTarget = playerObj.transform;
        }

        if (playerTarget != null)
            playerScript = playerTarget.GetComponent<playermvt>();
    }

    void Start()
    {
        //find the ears of the scene (the AudioListener)
        listener = FindAnyObjectByType<AudioListener>();

        //start the sound loop if it is not playing yet
        if (zombieSound != null && !zombieSound.isPlaying)
            zombieSound.Play();

        // Ensure we have a valid target after spawn (in case Awake ran before player existed)
        if (playerTarget == null || playerTarget.Equals(null))
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                playerTarget = playerObj.transform;
                playerScript = playerTarget.GetComponent<playermvt>();
            }
        }
    }

    void Update()
    {
        UpdateSoundVolume();

        if (playerTarget == null || playerScript == null || playerScript.dead) return;

        // Periodically update destination so zombie tracks moving player
        retargetTimer += Time.deltaTime;
        if (retargetTimer >= retargetInterval)
        {
            retargetTimer = 0f;
            agent.SetDestination(playerTarget.position);
        }

        // Check actual distance to player (more reliable than remainingDistance)
        float distToPlayer = Vector3.Distance(transform.position, playerTarget.position);

      

        // Check if reached player (close enough to "touch")
        // Use BOTH remainingDistance AND actual distance for safety
        if (!agent.pathPending 
            && agent.remainingDistance <= agent.stoppingDistance + arriveDistance
            && distToPlayer <= arriveDistance + 0.5f) // small buffer
        {
            OnReachedPlayer();
        }
    }

    //louder when the zombie is close, silent past hearDistance
    void UpdateSoundVolume()
    {
        if (zombieSound == null) return;

        if (listener == null) listener = FindAnyObjectByType<AudioListener>();
        if (listener == null)
        {
            zombieSound.volume = 0f;
            return;
        }

        float dist = Vector3.Distance(transform.position, listener.transform.position);
        float vol = Mathf.InverseLerp(hearDistance, fullVolumeDistance, dist);
        zombieSound.volume = maxVolume * Mathf.Clamp01(vol);
    }

    void OnReachedPlayer()
    {
        if (playerScript != null && !playerScript.dead)
        {
            float dist = Vector3.Distance(transform.position, playerTarget.position);
            Debug.Log($"Zombie {name} caught the player! (dist={dist:F1}) — calling Die()");
            playerScript.Die(); // triggers "end of shift" + scene restart
        }
        else
        {
            Debug.LogWarning($"Zombie {name} tried to kill but playerScript null or already dead: playerScript={playerScript}, dead={playerScript?.dead}");
        }
    }

    // Optional: visual debug in Scene view
    void OnDrawGizmosSelected()
    {
        if (agent != null && agent.hasPath)
        {
            Gizmos.color = Color.red;
            Vector3[] corners = agent.path.corners;
            for (int i = 1; i < corners.Length; i++)
                Gizmos.DrawLine(corners[i - 1], corners[i]);
        }
        if (playerTarget != null)
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(playerTarget.position, arriveDistance);
        }
    }
}