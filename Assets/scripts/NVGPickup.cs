using UnityEngine;

// Put this on the NVG goggles object in the world.
// The player walks to it and presses E (or left click) to put the goggles on.
// After that, N turns the night vision on and off like before.
public class NVGPickup : MonoBehaviour
{
    [Tooltip("The NVGController on the player camera. Found automatic if empty.")]
    public NVGController controller;
    [Tooltip("The goggles object that goes on the head. This object if empty.")]
    public Transform goggles;

    public bool Taken { get { return taken; } }

    bool taken;

    void Awake()
    {
        if (goggles == null) goggles = transform;
    }

    //called by playermvt when you press E or left click on the goggles
    public bool PickUp(playermvt player)
    {
        if (taken) return false;

        if (controller == null)
        {
            Camera cam = Camera.main;
            if (cam != null) controller = cam.GetComponent<NVGController>();
        }
        if (controller == null) return false;
        if (controller.Equipped) return false;

        taken = true;
        controller.Equip(player, goggles);
        return true;
    }
}
