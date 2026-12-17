using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class Gamemanager : MonoBehaviour
{

    public const int TotalClients = 10; //clients per night

    [SerializeField]
    GameObject NPC_prefab;

    [SerializeField]
    GameObject Target;          //the counter
    [SerializeField]
    GameObject TableTarget;     //the big table where they eat
    [SerializeField]
    GameObject DropoffTarget;   //where the used plate goes
    [SerializeField]
    GameObject ExitTarget;      // where they walk to leave

    [SerializeField]
    TMP_Text counterText;       //top right text shows how many clients left out of TotalClients

    GameObject[] aiman;

    Queue<GameObject> npcs;

    [SerializeField] float spawnInterval = 30f; //seconds between clients
    float timer;
    int clientsLeft = 0;


    void Start()
    {

        aiman = new GameObject[TotalClients];

        npcs = new Queue<GameObject>();

        for (int i = 0; i < TotalClients; i++)
        {
            GameObject go = Instantiate(NPC_prefab);
            //keep clients waiting in the pool hidden, so they do not push each other around
            go.SetActive(false);
            npcs.Enqueue(go);

            aiman[i] = go;

        }

        //find the counter text by name if it was not set in the editor
        if (counterText == null)
        {
            GameObject counterObj = GameObject.Find("CustomerCounterText");
            if (counterObj != null)
                counterText = counterObj.GetComponent<TMP_Text>();
        }

        UpdateCounter();
    }

    void UpdateCounter()
    {
        if (counterText != null)
            counterText.text = "CUSTOMERS " + clientsLeft + " / " + TotalClients;
    }

    //a client finished and left the restaurant
    public void ClientLeft()
    {
        clientsLeft++;

        UpdateCounter();

        //all clients of the night are done and the player is still alive
        if (clientsLeft >= TotalClients)
        {
            if (DeathScreen.Instance == null || !DeathScreen.Instance.overlay.activeSelf)
                WinScreen.Show();
        }
    }

    void Update()
    {

        //a new client comes over every spawnInterval seconds
        timer += Time.deltaTime;

        if (timer >= spawnInterval && npcs.Count > 0)
        {
            timer = 0f;

            //next client in line
            GameObject Next_client = npcs.Dequeue();

            //show the client now that it is its turn
            Next_client.SetActive(true);

            Transform exit = ExitTarget != null ? ExitTarget.transform : null;

            npcbehav behaviour = Next_client.GetComponent<npcbehav>();
            if (behaviour != null && Target != null && TableTarget != null && DropoffTarget != null)
            {
                behaviour.StartVisit(Target.transform, TableTarget.transform, DropoffTarget.transform, exit);
            }
            else
            {
                Debug.LogWarning("Gamemanager: a client cannot start. Check Target, TableTarget and DropoffTarget.");
            }
        }

    }
}
