using System.Collections.Generic;
using UnityEngine;

public class pile : MonoBehaviour
{
    Vector3 originalposition = new Vector3(-14.89114f, 1.033889f, 18.585f);
    float thickness = 0.0316320f;

    //how far the top plate can be from the pile before it counts as taken
    [SerializeField] float takenDistance = 0.5f;

    //seconds between new plates
    [SerializeField] float spawnInterval = 45f;
    float spawnTimer = 0f;

    [SerializeField] GameObject PlatePrefab;
    Stack<GameObject> pilePlates;

    void Start()
    {
        pilePlates = new Stack<GameObject>();

        addPlates(pilePlates);
        addPlates(pilePlates);
    }

    void addPlates(Stack<GameObject> Pile)
    {
        //forget plates that were picked up or destroyed
        RemoveTakenPlates(Pile);

        //place it on top of the pile once, after that physics moves it
        Vector3 position = originalposition + Vector3.up * (thickness * (Pile.Count + 1) + 0.005f);

        GameObject plate = Instantiate(PlatePrefab, position, Quaternion.identity);
        plate.name = "aPlate" + (Pile.Count + 1);

        float r, g, b;
        r = Random.Range(0f, 1f);
        g = Random.Range(0f, 1f);
        b = Random.Range(0f, 1f);
        //the renderer can be on a child of the plate
        Renderer plateRenderer = plate.GetComponentInChildren<Renderer>();
        if (plateRenderer != null)
            plateRenderer.material.color = new Color(r, g, b);

        Pile.Push(plate);
    }

    //the top plate can be picked up, so take it out of the stack when it leaves the pile
    void RemoveTakenPlates(Stack<GameObject> Pile)
    {
        while (Pile.Count > 0)
        {
            GameObject top = Pile.Peek();

            //where the top plate should be if it is still on the pile
            Vector3 expected = originalposition + Vector3.up * thickness * Pile.Count;

            //destroyed, or moved away from the pile
            if (top == null || Vector3.Distance(top.transform.position, expected) > takenDistance)
                Pile.Pop();
            else
                break;
        }
    }

    void Update()
    {
        //spawn one plate every spawnInterval seconds
        spawnTimer += Time.deltaTime;
        if (spawnTimer >= spawnInterval)
        {
            spawnTimer -= spawnInterval;
            addPlates(pilePlates);
        }
        if (Input.GetKeyDown(KeyCode.L))
        {
            removePlate(pilePlates);
        }

        //dont explode pile when u take a plate
        RemoveTakenPlates(pilePlates);
    }

    private void removePlate(Stack<GameObject> pilePlates)
    {
        RemoveTakenPlates(pilePlates);

        //nothing to remove
        if (pilePlates.Count == 0) return;

        //take the top plate off and delete it
        GameObject plate = pilePlates.Pop();
        Destroy(plate);
    }
}