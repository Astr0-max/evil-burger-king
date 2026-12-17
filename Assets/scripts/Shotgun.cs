using System.Collections;
using UnityEngine;

// put this on the shotgun object. the gun needs a Rigidbody so it can be picked up and thrown.
// left click -> shoot, R -> reload, right click -> throw the gun away, E (in playermvt) -> equip / put down
[RequireComponent(typeof(Rigidbody))]
public class Shotgun : MonoBehaviour
{
    [Header("Hitscan")]
    public float range = 30f;            //how far a shot reaches
    public float damage = 100f;          //the npc dies from one hit, so this is not used yet
    public LayerMask hitLayers = ~0;

    [Header("Ammo")]
    public int magazineSize = 6;         //shells in the gun
    public int shellsInGun = 6;
    public float reloadTime = 2.2f;
    public float fireDelay = 0.2f;       //minimum time between two shots

    [Header("Pump")]
    public Transform barrelGuard;                     //the child named barrelguard, found automatic
    public float pumpStartDelay = 0.1f;
    public float pumpTime = 0.35f;
    public Vector3 pumpOffset = new Vector3(0f, 0f, -0.12f);  //local move of the guard, change it if it pumps the wrong way

    [Header("Hold position (in front of the camera)")]
    public Vector3 holdLocalPosition = new Vector3(0.25f, -0.22f, 0.55f);
    public Vector3 holdLocalEuler = new Vector3(0f, 0f, 0f);

    [Header("Muzzle flash")]
    public Transform muzzle;                                  //the end of the barrel, found automatic if empty
    public Color flashColor = new Color(1f, 0.85f, 0.25f);    //yellow
    public float flashSize = 0.18f;

    [Header("Recoil")]
    public float shakeAmount = 0.03f;   //how far the camera jumps, in meters
    public float shakeTime = 0.18f;

    [Header("Throw")]
    public float throwForce = 8f;
    public float throwUpForce = 1.5f;

    [Header("Sound")]
    public AudioClip shootSound;
    public AudioClip reloadSound;
    public AudioClip emptySound;
    public AudioClip aimSound;           //played when K turns the gun to you, and when it turns back
    public float volume = 0.8f;

    [Header("Blood")]
    public Color bloodColor = new Color(0.55f, 0f, 0f, 1f);

    [Header("Easter egg: shoot yourself")]
    public KeyCode suicideKey = KeyCode.K;
    public float suicideAimTime = 0.5f;                     //how long the gun takes to turn around
    public Vector3 suicideAimEuler = Vector3.zero;          //turns the muzzle, change it if the gun points wrong

    public bool Equipped { get { return equipped; } }
    public int ReserveShells { get { return player != null ? player.shells : 0; } }

    Rigidbody rb;
    Collider[] colliders;
    AudioSource audioSource;
    playermvt player;
    Transform cam;
    Vector3 originalScale;

    bool equipped;
    int equipFrame;                  //frame when the gun was equipped, so the same click does not shoot
    bool busy;                       //true while shooting pump or reload runs
    bool aimingAtSelf;               //the gun points at your own head
    Coroutine aimRoutine;

    Vector3 guardHome;
    Vector3 muzzleLocal;
    Vector3 muzzleLocalDir = Vector3.forward;
    Coroutine pumpRoutine;
    GUIStyle ammoStyle;

    void Awake()
    {
        originalScale = transform.localScale;

        rb = GetComponent<Rigidbody>();
        EnsurePhysicsColliders();
        colliders = GetComponentsInChildren<Collider>();

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;   //2D sound, it is your own gun

        //if the fields are empty, try Assets/Resources/shoot and Assets/Resources/reload
        if (shootSound == null) shootSound = Resources.Load<AudioClip>("shoot");
        if (reloadSound == null) reloadSound = Resources.Load<AudioClip>("reload");
        if (aimSound == null) aimSound = Resources.Load<AudioClip>("aim");

        FindBarrelGuard();
        FindMuzzle();
    }

    //the end of the barrel: a child called muzzle, or the longest end of the model
    void FindMuzzle()
    {
        if (muzzle == null)
        {
            foreach (Transform child in GetComponentsInChildren<Transform>())
            {
                string n = child.name.ToLower();
                if (child != transform && (n.Contains("muzzle") || n.Contains("barreltip") || n.Contains("flash")))
                {
                    muzzle = child;
                    break;
                }
            }
        }

        if (muzzle != null)
        {
            muzzleLocal = muzzle.localPosition;
            muzzleLocalDir = muzzleLocal.z >= 0f ? Vector3.forward : Vector3.back;
            return;
        }

        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers)
            b.Encapsulate(r.bounds);

        Vector3 localMin = transform.InverseTransformPoint(b.min);
        Vector3 localMax = transform.InverseTransformPoint(b.max);

        float front = Mathf.Abs(localMax.z) >= Mathf.Abs(localMin.z) ? localMax.z : localMin.z;
        muzzleLocal = new Vector3(0f, (localMin.y + localMax.y) * 0.5f, front);
        muzzleLocalDir = front >= 0f ? Vector3.forward : Vector3.back;
    }

    //yellow flash at the end of the barrel plus a small camera shake
    void DoMuzzleFlash()
    {
        Vector3 pos = transform.TransformPoint(muzzleLocal);
        Vector3 dir = transform.TransformDirection(muzzleLocalDir);
        MuzzleFlash.Play(pos, dir, flashColor, flashSize);

        if (player != null)
            player.AddCameraShake(shakeAmount, shakeTime);
    }

    //a non convex mesh collider can not move with a rigidbody, so add a box collider when there is none usable
    void EnsurePhysicsColliders()
    {
        Collider[] found = GetComponentsInChildren<Collider>();
        bool usable = false;

        foreach (Collider c in found)
        {
            if (c is BoxCollider || c is SphereCollider || c is CapsuleCollider)
                usable = true;
            else if (c is MeshCollider mc && mc.convex)
                usable = true;
        }

        if (usable) return;

        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers)
            b.Encapsulate(r.bounds);

        BoxCollider box = gameObject.AddComponent<BoxCollider>();
        Vector3 scale = transform.lossyScale;
        box.center = transform.InverseTransformPoint(b.center);
        box.size = new Vector3(b.size.x / Mathf.Max(0.0001f, scale.x),
                               b.size.y / Mathf.Max(0.0001f, scale.y),
                               b.size.z / Mathf.Max(0.0001f, scale.z));
    }

    void FindBarrelGuard()
    {
        if (barrelGuard == null)
        {
            foreach (Transform child in GetComponentsInChildren<Transform>())
            {
                string n = child.name.ToLower().Replace(" ", "");
                if (child != transform && n.Contains("barrelguard") && !n.Contains("rail"))
                {
                    barrelGuard = child;
                    break;
                }
            }
        }

        if (barrelGuard != null)
            guardHome = barrelGuard.localPosition;
    }

    //called by playermvt when you press E on the gun
    public void Equip(playermvt newPlayer)
    {
        if (equipped || newPlayer == null) return;

        player = newPlayer;
        cam = player.cam;
        equipped = true;
        //left click also picks up the gun, so ignore mouse input on this frame
        equipFrame = Time.frameCount;

        //carried by the player, so no physics
        rb.isKinematic = true;
        rb.useGravity = false;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        foreach (Collider c in colliders)
            if (c != null) c.enabled = false;

        transform.SetParent(cam, false);
        transform.localPosition = holdLocalPosition;
        transform.localRotation = Quaternion.Euler(holdLocalEuler);
        transform.localScale = originalScale;

        player.SetEquipped(this);
    }

    //take the gun out of the hands, the gun is free again
    void Detach()
    {
        equipped = false;
        busy = false;
        aimingAtSelf = false;

        if (aimRoutine != null)
        {
            StopCoroutine(aimRoutine);
            aimRoutine = null;
        }

        if (pumpRoutine != null)
        {
            StopCoroutine(pumpRoutine);
            pumpRoutine = null;
        }
        if (barrelGuard != null)
            barrelGuard.localPosition = guardHome;

        transform.SetParent(null);
        transform.localScale = originalScale;

        foreach (Collider c in colliders)
            if (c != null) c.enabled = true;

        rb.isKinematic = false;
        rb.useGravity = true;

        if (player != null)
        {
            player.SetEquipped(null);
            player = null;
        }
        cam = null;
    }

    //right click: throw the gun away
    public void ThrowAway()
    {
        if (!equipped) return;

        Transform c = cam;
        Detach();

        transform.position = c.position + c.forward * 0.7f;
        rb.linearVelocity = c.forward * throwForce + Vector3.up * throwUpForce;
        rb.angularVelocity = Random.insideUnitSphere * 6f;
    }

    //E while holding: put the gun down without throwing it
    public void DropFromHands()
    {
        if (!equipped) return;

        Vector3 place = cam.position + cam.forward * 0.9f;
        Detach();

        transform.position = place;
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }

    void Update()
    {
        if (!equipped || busy) return;

        //do not shoot or throw on the frame the gun was picked up
        if (Time.frameCount == equipFrame) return;

        if (Input.GetKeyDown(suicideKey))
        {
            ToggleSelfAim();
            return;
        }

        if (Input.GetMouseButtonDown(0))
        {
            if (aimingAtSelf)
                FireAtSelf();
            else
                Fire();
        }
        else if (Input.GetMouseButtonDown(1))
            ThrowAway();
        else if (Input.GetKeyDown(KeyCode.R))
            TryReload();
    }

    void Fire()
    {
        if (Time.time < nextFireTime) return;
        nextFireTime = Time.time + fireDelay;

        if (shellsInGun <= 0)
        {
            PlaySound(emptySound);
            return;
        }

        shellsInGun--;
        PlaySound(shootSound);
        DoMuzzleFlash();

        //hitscan: one ray from the eye. skip the gun and the player itself
        RaycastHit[] hits = Physics.RaycastAll(cam.position, cam.forward, range, hitLayers, QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null) continue;
            if (hit.collider.transform.IsChildOf(transform)) continue;
            if (player != null && hit.collider.transform.IsChildOf(player.transform)) continue;

            HitSomething(hit);
            break;
        }

        if (pumpRoutine == null)
            pumpRoutine = StartCoroutine(PumpRoutine());
    }

    //K turns the gun to your own head, K again turns it back. then left click to kys
    void ToggleSelfAim()
    {
        PlaySound(aimSound);

        if (aimRoutine != null)
            StopCoroutine(aimRoutine);

        aimRoutine = StartCoroutine(SelfAimRoutine(!aimingAtSelf));
    }

    IEnumerator SelfAimRoutine(bool toSelf)
    {
        busy = true;
        aimingAtSelf = toSelf;

        Vector3 startPos = transform.localPosition;
        Quaternion startRot = transform.localRotation;

        Vector3 aimPos = new Vector3(0f, -0.22f, 0.4f);
        Quaternion holdRot = Quaternion.Euler(holdLocalEuler);
        Vector3 head = cam.position - cam.up * 0.15f;

        for (float t = 0f; t < suicideAimTime; t += Time.deltaTime)
        {
            float k = Mathf.Clamp01(t / Mathf.Max(0.01f, suicideAimTime));

            if (toSelf)
            {
                //move in front of the eye and point the muzzle at the head
                transform.localPosition = Vector3.Lerp(startPos, aimPos, k);
                Quaternion aim = Quaternion.LookRotation(head - transform.position, cam.up) * Quaternion.Euler(suicideAimEuler);
                transform.rotation = Quaternion.Slerp(transform.rotation, aim, 10f * Time.deltaTime);
            }
            else
            {
                //back to the normal hold pose
                transform.localPosition = Vector3.Lerp(startPos, holdLocalPosition, k);
                transform.rotation = Quaternion.Slerp(transform.rotation, cam.rotation * holdRot, 10f * Time.deltaTime);
            }

            yield return null;
        }

        if (toSelf)
        {
            transform.localPosition = aimPos;
            Quaternion aim = Quaternion.LookRotation(head - transform.position, cam.up) * Quaternion.Euler(suicideAimEuler);
            transform.rotation = aim;
        }
        else
        {
            transform.localPosition = holdLocalPosition;
            transform.localRotation = holdRot;
        }

        busy = false;
        aimRoutine = null;
    }

    //left click while the gun points at you: blood, then you die
    void FireAtSelf()
    {
        if (Time.time < nextFireTime) return;
        nextFireTime = Time.time + fireDelay;

        if (shellsInGun <= 0)
        {
            PlaySound(emptySound);
            return;
        }

        shellsInGun--;
        PlaySound(shootSound);
        DoMuzzleFlash();

        Vector3 head = cam.position - cam.up * 0.15f;
        BloodEffect.Play(head, cam.forward, bloodColor);

        if (player != null)
            player.Die();
    }

    float nextFireTime;

    void HitSomething(RaycastHit hit)
    {
        // Regular NPCs (customers) die from one shot
        npcbehav npc = hit.collider.GetComponentInParent<npcbehav>();
        if (npc != null)
        {
            BloodEffect.Play(hit.point, hit.normal, bloodColor);
            Destroy(npc.gameObject);
            return;
        }

        // ZOMBIES die from one shot too
        ZombieBehav zombie = hit.collider.GetComponentInParent<ZombieBehav>();
        if (zombie != null)
        {
            BloodEffect.Play(hit.point, hit.normal, bloodColor);
            Destroy(zombie.gameObject);
            return;
        }

        // Other damageable things can be added here
    }

    //after a shot the barrelguard goes back and forth one time
    IEnumerator PumpRoutine()
    {
        busy = true;
        yield return new WaitForSeconds(pumpStartDelay);

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / Mathf.Max(0.01f, pumpTime);
            if (barrelGuard != null)
                barrelGuard.localPosition = guardHome + pumpOffset * Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
            yield return null;
        }

        if (barrelGuard != null)
            barrelGuard.localPosition = guardHome;

        busy = false;
        pumpRoutine = null;
    }

    void TryReload()
    {
        if (busy || player == null) return;
        if (shellsInGun >= magazineSize) return;

        if (player.shells <= 0)
        {
            PlaySound(emptySound);
            return;
        }


        StartCoroutine(ReloadRoutine());
    }

    //the gun tilts down, shells go in, then it comes back up
    IEnumerator ReloadRoutine()
    {
        busy = true;
        PlaySound(reloadSound);

        Quaternion start = transform.localRotation;
        Quaternion down = start * Quaternion.Euler(55f, 0f, 0f);
        float half = Mathf.Max(0.01f, reloadTime * 0.5f);

        for (float t = 0f; t < half; t += Time.deltaTime)
        {
            transform.localRotation = Quaternion.Slerp(start, down, t / half);
            yield return null;
        }
        transform.localRotation = down;

        //take shells from the inventory
        int need = magazineSize - shellsInGun;
        int take = player.UseShells(need);
        shellsInGun += take;
        Debug.Log("reloaded " + take + " shells, reserve: " + player.shells);

        for (float t = 0f; t < half; t += Time.deltaTime)
        {
            transform.localRotation = Quaternion.Slerp(down, start, t / half);
            yield return null;
        }
        transform.localRotation = start;

        busy = false;
    }

    void PlaySound(AudioClip clip)
    {
        if (clip != null && audioSource != null)
            audioSource.PlayOneShot(clip, volume);
    }

    //simple ammo count on the screen when gun in hand
    void OnGUI()
    {
        if (!equipped) return;

        if (ammoStyle == null)
        {
            ammoStyle = new GUIStyle(GUI.skin.label);
            ammoStyle.fontSize = 22;
            ammoStyle.normal.textColor = Color.white;
        }

        int reserve = player != null ? player.shells : 0;
        GUI.Label(new Rect(25f, Screen.height - 70f, 400f, 40f), "Shells " + shellsInGun + " / " + reserve, ammoStyle);
    }

    void OnDestroy()
    {
        if (equipped && player != null)
            player.SetEquipped(null);
    }

}
