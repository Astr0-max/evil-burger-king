using UnityEngine;

public class newplatescript : MonoBehaviour
{
    public string foodTag = "Food";
    playermvt player;

    private void Start()
    {
        player = FindAnyObjectByType<playermvt>();
    }

    private void OnCollisionEnter(Collision collision)
    {
        Rigidbody Food = collision.rigidbody;

        //check tag ignoring capital letters
        if (Food == null || !string.Equals(Food.tag, foodTag, System.StringComparison.OrdinalIgnoreCase)) return;

        if (Food.position.y < transform.position.y - 0.02f) return; // makes sure food is above plate
        if (Food.transform.parent == transform) return; // already on this plate
        if (Food.GetComponentInParent<newplatescript>() != null || Food.GetComponentInParent<platescript>() != null) return; // already on another plate

        //let go from player hand before locking it to the plate
        if (player != null)
            player.ReleaseIfHeld(Food);

        Food.isKinematic = true; //turn on kinematic 
        //Food.useGravity = false;//turn off gravity

        //turn off all colliders on the food so it doesnt bump into stuff
        foreach (Collider c in Food.GetComponentsInChildren<Collider>())
            c.enabled = false;

        Food.transform.SetParent(transform); // make food the child of plate
    }
}
