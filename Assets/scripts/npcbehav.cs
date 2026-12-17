using UnityEngine;
using UnityEngine.AI;
using TMPro;

public class npcbehav : MonoBehaviour
{
    enum State { Idle, GoingToCounter, WaitingForFood, GoingToTable, Eating, GoingToDropoff, Leaving }
    State state = State.Idle;

    NavMeshAgent agent;

    //where to go, the gamemanager sets these
    Transform counter;
    Transform table;
    Transform dropoff;
    Transform exit;

    //what this client wants
    FoodColor wantedColor;
    FoodShape wantedShape;

    [Header("Settings")]
    [SerializeField] float eatTime = 10f;        //seconds at the table
    [SerializeField] float serveRadius = 3.5f;   //how close to the counter/NPC a plate has to be
    [SerializeField] float arriveDistance = 0.6f;
    [SerializeField] float dropHeight = 1.2f;    //how high above the dropoff point the plate is put down
    [SerializeField] float maxTravelTime = 25f;  //safety: a client that cannot reach a point jumps there after this time

    [Header("References")]
    [SerializeField] Transform plateHolder;      //empty child where the plate is carried
    [SerializeField] TMP_Text orderText;         //optional text above the head

    GameObject plate;
    Collider[] plateColliders;
    float eatTimer;
    float travelTimer;
    Vector3 travelTarget;
    float nextMismatchLogTime;
    playermvt player;
    Gamemanager manager;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
    }

    void Start()
    {
        player = FindAnyObjectByType<playermvt>();
        manager = FindAnyObjectByType<Gamemanager>();

        if (orderText != null)
            orderText.text = "";
    }

    //the gamemanager calls this when it is this clients turn
    public void StartVisit(Transform counterPoint, Transform tablePoint, Transform dropoffPoint, Transform exitPoint)
    {
        counter = counterPoint;
        table = tablePoint;
        dropoff = dropoffPoint;
        exit = exitPoint;

        state = State.GoingToCounter;
        GoTo(counter.position);
    }

    //always sets a valid destination, also when the agent fell off the NavMesh
    void GoTo(Vector3 position)
    {
        travelTarget = position;
        travelTimer = 0f;

        if (agent == null) return;

        if (!agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 8f, NavMesh.AllAreas))
                agent.Warp(hit.position);
        }

        if (agent.isOnNavMesh)
            agent.SetDestination(position);
    }

    void Update()
    {
        //safety: if a client cannot reach its target (stuck on the table, blocked, no path),
        //put it on the NavMesh near the target so the night always moves forward
        if (state == State.GoingToCounter || state == State.GoingToTable
            || state == State.GoingToDropoff || state == State.Leaving)
        {
            travelTimer += Time.deltaTime;

            if (travelTimer >= maxTravelTime)
            {
                travelTimer = 0f;
                Debug.LogWarning(name + " took too long to reach " + travelTarget + ", moving it closer.");

                if (agent != null)
                {
                    if (!agent.isOnNavMesh)
                    {
                        Vector3 pos = transform.position;
                        if (NavMesh.SamplePosition(travelTarget, out NavMeshHit hit, 6f, NavMesh.AllAreas))
                            pos = hit.position;
                        agent.Warp(pos);
                    }

                    //move the agent to the NavMesh point near the target
                    if (agent.isOnNavMesh && NavMesh.SamplePosition(travelTarget, out NavMeshHit nearHit, 4f, NavMesh.AllAreas))
                        agent.Warp(nearHit.position);

                    if (agent.isOnNavMesh)
                        agent.SetDestination(travelTarget);
                }
            }
        }

        switch (state)
        {
            case State.GoingToCounter:
                if (Arrived())
                {
                    MakeOrder();
                    state = State.WaitingForFood;
                }
                break;

            case State.WaitingForFood:
                LookForPlate();
                break;

            case State.GoingToTable:
                if (Arrived())
                {
                    eatTimer = eatTime;
                    state = State.Eating;
                }
                break;

            case State.Eating:
                eatTimer -= Time.deltaTime;
                if (eatTimer <= 0f)
                    FinishEating();
                break;

            case State.GoingToDropoff:
                if (Arrived())
                    DropPlate();
                break;

            case State.Leaving:
                if (Arrived())
                {
                    if (manager != null) manager.ClientLeft();
                    Destroy(gameObject);
                }
                break;
        }
    }

    bool Arrived()
    {
        if (agent == null) return true;
        if (!agent.isOnNavMesh) return false;
        if (agent.pathPending) return false;

        //no valid path: not arrived yet, GoTo or the travel timeout will fix it
        if (agent.pathStatus == NavMeshPathStatus.PathInvalid) return false;

        if (agent.hasPath && agent.remainingDistance <= agent.stoppingDistance + arriveDistance)
            return true;

        //fallback: horizontal distance to the target (works when the path is short or blocked)
        Vector3 to = travelTarget - transform.position;
        to.y = 0f;
        return to.magnitude <= arriveDistance + 0.75f;
    }

    //random color and shape, one item only
    void MakeOrder()
    {
        wantedColor = (FoodColor)Random.Range(1, 4);   //skips None
        wantedShape = (FoodShape)Random.Range(0, 3);

        Debug.Log(name + " wants " + wantedColor + " " + wantedShape);

        if (orderText != null)
            orderText.text = wantedColor + " " + wantedShape;
    }

    //check the plates near the npc and the counter for the food this client wants
    void LookForPlate()
    {
        //check around the npc first (counter top is close to npc height)
        if (TryFindMatchingPlate(transform.position))
            return;

        //also check around the counter point just in case
        if (counter != null)
            TryFindMatchingPlate(counter.position);
    }

    bool TryFindMatchingPlate(Vector3 center)
    {
        Collider[] hits = Physics.OverlapSphere(center, serveRadius);

        foreach (Collider hit in hits)
        {
            GameObject plateObj = GetPlateObject(hit);
            if (plateObj == null) continue;

            //skip if another npc is already carrying it
            if (plateObj.GetComponentInParent<npcbehav>() != null) continue;

            FoodItem food = plateObj.GetComponentInChildren<FoodItem>();
            if (food == null) continue;

            if (food.GetColor() == wantedColor && food.shape == wantedShape)
            {
                TakePlate(plateObj);
                return true;
            }

            //log wrong plate once every 2s so console doesnt get spammed
            if (Time.time >= nextMismatchLogTime)
            {
                nextMismatchLogTime = Time.time + 2f;
                Debug.Log($"{name} saw {plateObj.name} with {food.GetColor()} {food.shape}, but wants {wantedColor} {wantedShape}");
            }
        }

        return false;
    }

    //supports both newplatescript and old platescript
    GameObject GetPlateObject(Collider hit)
    {
        newplatescript newPlate = hit.GetComponentInParent<newplatescript>();
        if (newPlate != null) return newPlate.gameObject;

        platescript oldPlate = hit.GetComponentInParent<platescript>();
        if (oldPlate != null) return oldPlate.gameObject;

        return null;
    }

    void TakePlate(GameObject p)
    {
        Debug.Log($"{name} picked up plate {p.name} ({wantedColor} {wantedShape})");
        plate = p;
        Rigidbody plateRb = p.GetComponent<Rigidbody>();

        //take it out of the players hands if they are still holding it
        if (player != null && plateRb != null)
            player.ReleaseIfHeld(plateRb);

        //carry it, no physics and no colliders while carried
        if (plateRb != null)
            plateRb.isKinematic = true;

        plateColliders = p.GetComponentsInChildren<Collider>();
        foreach (Collider c in plateColliders)
            c.enabled = false;

        if (plateHolder != null)
        {
            p.transform.SetParent(plateHolder);
            p.transform.localPosition = Vector3.zero;
        }
        else
        {
            p.transform.SetParent(transform);
            p.transform.localPosition = new Vector3(0f, 1f, 0.6f);
        }
        p.transform.localRotation = Quaternion.identity;

        if (orderText != null)
            orderText.text = "";

        //go eat at the table
        state = State.GoingToTable;
        GoTo(table.position);
    }

    void FinishEating()
    {
        //the food is eaten, destroy all food on the plate
        if (plate != null)
        {
            foreach (FoodItem food in plate.GetComponentsInChildren<FoodItem>())
                Destroy(food.gameObject);
        }

        //pay the player based on what they ordered
        PayPlayer();

        state = State.GoingToDropoff;
        GoTo(dropoff.position);
    }

    void PayPlayer()
    {
        if (player == null) return;

        if (MenuPricing.Instance != null && MenuPricing.Instance.TryGetPrice(wantedColor, wantedShape, out int reward))
        {
            player.AddShells(reward);
            Debug.Log($"{name} paid {reward} shells for {wantedColor} {wantedShape}!");
        }
        else
        {
            //fallback: flat reward
            player.AddShells(5);
            Debug.Log($"{name} paid 5 shells (fallback).");
        }
    }

    void DropPlate()
    {
        if (plate != null)
        {
            //put the used plate down at the dropoff point, keep it above the floor
            plate.transform.SetParent(null);
            Vector3 dropPos = dropoff.position + Vector3.up * dropHeight;
            float minSafeY = transform.position.y - 0.5f;
            if (dropPos.y < minSafeY)
                dropPos.y = minSafeY;
            plate.transform.position = dropPos;

            foreach (Collider c in plateColliders)
            {
                if (c != null)
                    c.enabled = true;
            }

            Rigidbody plateRb = plate.GetComponent<Rigidbody>();
            if (plateRb != null)
                plateRb.isKinematic = false;

            plate = null;
        }

        //leave
        if (exit != null)
        {
            state = State.Leaving;
            GoTo(exit.position);
        }
        else
        {
            if (manager != null) manager.ClientLeft();
            Destroy(gameObject);
        }
    }
}