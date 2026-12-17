using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(CharacterController))]
public class playermvt : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 6f;
    public float gravity = -20f;

    [Header("Look")]
    public Transform cam;            //the camera, as a child of this object
    public float sensitivity = 2f;

    [Header("Pickup")]
    public KeyCode pickupKey = KeyCode.E;
    public float pickupRange = 4f;       //how far grab
    public float holdDistance = 2.5f;    //how farblock float
    public float followSpeed = 15f;      //how hard the block is pulled to the hold point
    public float maxCarrySpeed = 20f;    //top speed the block can move at while carried
    
    public float throwForce = 15f;       //speed of a thrown block
    public LayerMask pickupLayers = ~0;  //everything by default

    [Header("Shotgun")]
    public int shells = 0;                //reserve shells you carry
    public Shotgun equippedShotgun;       //the shotgun in your hands

    [Header("Life")]
    public bool dead;                     //set by the gun easter egg (K, then left click) or by a zombie touch

    CharacterController controller;
    float xRotation;
    float yVelocity;

    //camera shake, the shotgun calls this when it shoots
    Vector3 camHome;
    bool camHomeSet;
    float shakeTimer;
    float shakeLength;
    float shakeStrength;

    //the block u are carrying
    Rigidbody held;
    bool heldHadGravity;
    Collider[] heldColliders;

    private void Start()
    {
        controller = GetComponent<CharacterController>();

        //use the main camera if none is assigned
        if (cam == null)
            cam = Camera.main.transform;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if (dead) return;

        Look();
        Move();
        PickupInput();
    }

    private void FixedUpdate()
    {
        CarryBlock();
    }

    //small kick of the camera. this runs after Look so the shake is not overwritten
    private void LateUpdate()
    {
        if (!camHomeSet)
        {
            camHome = cam.localPosition;
            camHomeSet = true;
        }

        if (shakeTimer <= 0f) return;

        if (dead)
        {
            shakeTimer = 0f;
            return;
        }

        shakeTimer -= Time.deltaTime;
        float k = Mathf.Clamp01(shakeTimer / shakeLength);
        Vector3 offset = Random.insideUnitSphere * shakeStrength * k;

        cam.localPosition = camHome + offset;
        cam.localRotation = cam.localRotation * Quaternion.Euler(-offset.y * 400f, offset.x * 400f, Random.Range(-1f, 1f) * 60f * k);

        if (shakeTimer <= 0f)
            cam.localPosition = camHome;
    }

    public void AddCameraShake(float strength, float length)
    {
        shakeStrength = strength;
        shakeLength = Mathf.Max(0.01f, length);
        shakeTimer = shakeLength;
    }

    private void Look()
    {
        //mouse input, no deltatime
        float mouseX = Input.GetAxisRaw("Mouse X") * sensitivity;
        float mouseY = Input.GetAxisRaw("Mouse Y") * sensitivity;

        //turn the body left and right
        transform.Rotate(Vector3.up * mouseX);

        //tilt the camera up and down
        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);
        cam.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
    }

    private void Move()
    {
        float x = Input.GetAxisRaw("Horizontal");
        float z = Input.GetAxisRaw("Vertical");

        Vector3 move = (transform.right * x + transform.forward * z).normalized * moveSpeed;

        //gravity so stay on the floor
        if (controller.isGrounded && yVelocity < 0)
            yVelocity = -2f;

        yVelocity += gravity * Time.deltaTime;
        move.y = yVelocity;

        controller.Move(move * Time.deltaTime);
    }

    // pickup

    private void PickupInput()
    {
        //the shotgun reads the mouse by itself while it is in your hands
        if (equippedShotgun != null)
        {
            if (Input.GetKeyDown(pickupKey))
                equippedShotgun.DropFromHands();
            return;
        }

        //E picks up bullets, equips a shotgun, or puts on the NVG
        if (Input.GetKeyDown(pickupKey))
        {
            if (TryPickupAmmo()) return;
            if (TryEquipShotgun()) return;
            if (TryEquipNVG()) return;
            Debug.Log("E: nothing to pick up in front of you");
        }

        //left click pickup. bullets, the shotgun and the NVG come first, then the normal block carry
        if (Input.GetMouseButtonDown(0))
        {
            if (held != null)
                Drop();
            else if (!TryPickupAmmo() && !TryEquipShotgun() && !TryEquipNVG())
                TryPickup();
        }

        //left click throw
        if (held != null && Input.GetMouseButtonDown(1))
            Throw();
    }

    //E on the bullets, or E while carrying them
    private bool TryPickupAmmo()
    {
        if (held != null)
        {
            AmmoPickup carried = held.GetComponent<AmmoPickup>();
            if (carried == null)
                carried = held.GetComponentInChildren<AmmoPickup>();

            if (carried != null)
            {
                Drop();
                carried.PickUp(this);
                return true;
            }
        }

        AmmoPickup ammo;
        if (!FindPickup(out ammo)) return false;

        ammo.PickUp(this);
        return true;
    }

    //E on the shotgun puts it in your hands, ready to shoot
    private bool TryEquipShotgun()
    {
        Shotgun gun;
        if (!FindPickup(out gun)) return false;
        if (gun.Equipped) return false;

        if (held != null)
            Drop();

        gun.Equip(this);
        return true;
    }

    //E on the NVG goggles puts them on the head and turns the night vision on
    private bool TryEquipNVG()
    {
        NVGPickup nvg;
        if (!FindPickup(out nvg)) return false;
        if (nvg.Taken) return false;

        if (held != null)
            Drop();

        return nvg.PickUp(this);
    }

    //looks for a pickup of type T. a ray first, then the nearest one in front of you.
    //the second try works for thin objects and for objects without a collider.
    private bool FindPickup<T>(out T found) where T : Component
    {
        found = null;

        RaycastHit[] hits = Physics.RaycastAll(cam.position, cam.forward, pickupRange, pickupLayers, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider == null) continue;
            if (hit.collider.transform.IsChildOf(transform)) continue;

            T c = hit.collider.GetComponentInParent<T>();
            if (c != null)
            {
                found = c;
                return true;
            }
        }

        float bestDot = 0.5f;   //only things in the front half of your view
        foreach (T candidate in Object.FindObjectsByType<T>(FindObjectsInactive.Exclude))
        {
            Transform t = candidate.transform;
            if (t.IsChildOf(transform)) continue;

            Vector3 to = t.position - cam.position;
            if (to.magnitude > pickupRange) continue;

            float dot = Vector3.Dot(cam.forward, to.normalized);
            if (dot <= bestDot) continue;

            bestDot = dot;
            found = candidate;
        }

        return found != null;
    }

    public void AddShells(int amount)
    {
        shells += Mathf.Max(0, amount);
    }

    //takes shells out of the reserve, returns how many were taken
    public int UseShells(int amount)
    {
        int take = Mathf.Clamp(amount, 0, shells);
        shells -= take;
        return take;
    }

    //the shotgun calls this when it is picked up or let go
    public void SetEquipped(Shotgun gun)
    {
        equippedShotgun = gun;
    }

    //easter egg: the gun shot you. the player stops moving and falls to the floor
    public void Die()
    {
        if (dead) return;
        dead = true;
        Debug.Log($"playermvt.Die() called — dead={dead}");

        if (held != null)
            Drop();

        if (equippedShotgun != null)
            equippedShotgun.DropFromHands();

        StartCoroutine(DeathRoutine());
    }

    IEnumerator DeathRoutine()
    {
        // Camera fall animation
        Vector3 startPos = cam.localPosition;
        Quaternion startRot = cam.localRotation;
        Vector3 floorPos = new Vector3(startPos.x + 0.3f, 0.3f, startPos.z);

        float animDuration = 1.5f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / animDuration)
        {
            float k = Mathf.Clamp01(t);
            cam.localPosition = Vector3.Lerp(startPos, floorPos, k);
            cam.localRotation = Quaternion.Slerp(startRot, startRot * Quaternion.Euler(20f, 0f, 70f), k);
            yield return null;
        }

        // Show the death screen. the buttons restart the night or go to the menu.
        if (DeathScreen.Instance != null)
        {
            DeathScreen.Show();
        }
        else
        {
            //fallback when the scene has no death screen
            Debug.LogWarning("DeathScreen missing, reloading the scene.");
            int index = SceneManager.GetActiveScene().buildIndex;
            if (index >= 0)
                SceneManager.LoadScene(index);
            else
                Debug.LogWarning("Scene not in Build Settings!");
        }
    }

    private void TryPickup()
    {
        //look at a block
        if (!Physics.Raycast(cam.position, cam.forward, out RaycastHit hit, pickupRange, pickupLayers))
            return;

        //needs a rigidbody
        Rigidbody block = hit.rigidbody;
        if (block == null || block.isKinematic)
            return;

        held = block;
        Debug.Log("picked up " + block.name);
        heldHadGravity = block.useGravity;
        block.useGravity = false;
        block.freezeRotation = true;

        //no block colide with player
        heldColliders = block.GetComponentsInChildren<Collider>();
        foreach (Collider c in heldColliders)
            Physics.IgnoreCollision(controller, c, true);
    }

    private void CarryBlock()
    {
        if (dead || held == null) return;

        //if something else locked it (like a plate), drop it
        if (held.isKinematic)
        {
            Drop();
            return;
        }

        //pull the block towards the point in front of the camera
        Vector3 target = cam.position + cam.forward * holdDistance;
        Vector3 toTarget = target - held.position;

        //let go if the block gets stuck far away (behind a wall for example)
        if (toTarget.magnitude > pickupRange + 1f)
        {
            Drop();
            return;
        }

        held.linearVelocity = Vector3.ClampMagnitude(toTarget * followSpeed, maxCarrySpeed);
    }

    private void Drop()
    {
        held.useGravity = heldHadGravity;
        held.freezeRotation = false;

        //dont fling block crazy when droppped (skip if kinematic)
        if (!held.isKinematic)
            held.linearVelocity = Vector3.ClampMagnitude(held.linearVelocity, 5f);

        foreach (Collider c in heldColliders)
        {
            if (c != null)
                Physics.IgnoreCollision(controller, c, false);
        }

        held = null;
    }

    private void Throw()
    {
        Rigidbody thrown = held;
        Drop();

        //velocity change so the speed is the same for light and heavy blocks
        thrown.AddForce(cam.forward * throwForce, ForceMode.VelocityChange);
    }


    //npcs call when taking food
    public void ReleaseIfHeld(Rigidbody rb)
    {
        if (held == rb)
            Drop();
    }


}