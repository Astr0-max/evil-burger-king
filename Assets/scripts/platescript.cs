using UnityEngine;

public class platescript : MonoBehaviour
{
    public string foodTag = "Food"; //the tag your food objects have

    private void OnCollisionEnter(Collision collision)
    {
        //the rigidbody object is the food, the collider can be on a child
        Rigidbody food = collision.rigidbody;
        //tag check that ignores capital letters, so Food and food both work
        if (food == null || !string.Equals(food.tag, foodTag, System.StringComparison.OrdinalIgnoreCase)) return;

        //only food that lands on top of the plate
        if (food.position.y < transform.position.y) return;

        //already locked to this plate
        if (food.transform.parent == transform) return;

        //lock it to the plate so they move together
        food.isKinematic = true;
        food.transform.SetParent(transform);
    }
}