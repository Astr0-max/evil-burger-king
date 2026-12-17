using System.Diagnostics.Metrics;
using UnityEngine;

public class table : MonoBehaviour
{
     GameObject[] cubes;
    int[] scores;
    [SerializeField] GameObject prefab;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        cubes = new GameObject[1337];

        scores = new int[1337];

        for (int i=0; i< scores.Length; i++)
            {

            cubes[i] = Instantiate(prefab);
            cubes[i].name = "cube " + i;
        }
        int Counter = 0;
        foreach (GameObject prefab in cubes)
            {
            if (Counter%2 == 0)
            {
                Destroy(prefab);
            }
            
        }

       
        

        
 
   







    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
