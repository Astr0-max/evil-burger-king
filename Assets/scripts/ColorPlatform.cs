using System.Collections.Generic;
using UnityEngine;

public class ColorPlatform : MonoBehaviour
{
    public Color platformColor = Color.red; //color (chsnge in inspector)
    public float cookTime = 5f; //seconds an object has to stay on the platform

    //when each object started cooking
    Dictionary<Transform, float> cooking = new Dictionary<Transform, float>();
    List<Transform> finished = new List<Transform>();

    private void Start()
    {
        //paint the platform itself so it matches
        Renderer platformRenderer = GetComponentInParent<Renderer>();
        if (platformRenderer != null)
            platformRenderer.material.color = platformColor;
    }

    private void OnTriggerEnter(Collider other)
    {
        

        Transform root = GetRoot(other);


        //start the timer
        if (!cooking.ContainsKey(root))
            cooking.Add(root, Time.time);

    }

    private void OnTriggerExit(Collider other)
    {
        //left early, the timer is gone
        cooking.Remove(GetRoot(other));


    }


    private void Update()
    {
        //check every object that is cooking (not in OnTriggerStay, it stops being called when a block falls asleep)
        finished.Clear();

        foreach (KeyValuePair<Transform, float> item in cooking)
        {


            //object was destroyed or the time is up
            if (item.Key == null || Time.time - item.Value >= cookTime)
                finished.Add(item.Key);
        }

        foreach (Transform t in finished)
        {

            cooking.Remove(t);

            if (t == null) continue;

            //paint the whole object
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>())
                r.material.color = platformColor;

        }
    }

    //the collider can be on a child, so use the rigidbody object
    private Transform GetRoot(Collider other)
    {

        return other.attachedRigidbody != null ? other.attachedRigidbody.transform : other.transform;
    }
}