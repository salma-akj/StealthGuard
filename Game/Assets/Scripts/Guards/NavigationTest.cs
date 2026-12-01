
using UnityEngine;
using UnityEngine.AI;

public class NavigationTest : MonoBehaviour
{
    private NavMeshAgent agent;

    void Start()
    {
        agent = GetComponent<NavMeshAgent>();

        if (agent == null)
        {
            Debug.LogError("No NavMeshAgent found!");
            return;
        }

        Vector3 destination = new Vector3(7, 0, -7);

        agent.SetDestination(destination);

        Debug.Log("Guard is moving to the test destination!");
    }
}
