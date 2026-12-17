using UnityEngine;


public class AmmoPickup : MonoBehaviour
{
    public int amount = 10;   //shells you get from this pickup

    void Awake()
    {
        //without a collider the player can not aim at the bullets so add one
        if (GetComponentInChildren<Collider>() == null)
            gameObject.AddComponent<BoxCollider>();
    }

    public void PickUp(playermvt player)
    {
        if (player == null) return;

        player.AddShells(amount);
        Debug.Log("picked up " + amount + " shells, reserve: " + player.shells);

        Destroy(gameObject);
    }
}
