using UnityEngine;

// Put on the ExitDoor object. Reaching it WITH the secret file wins the game.
public class ExitTrigger : MonoBehaviour
{
    [Tooltip("The Spy must be this close (m, on the floor plane) to the exit")]
    public float exitRadius = 1.8f;

    private Transform player;

    void Update()
    {
        GameManager game = GameManager.Instance;
        if (game == null || game.State != GameManager.GameState.Playing) return;

        if (player == null)
        {
            player = PlayerLocator.Find();
            if (player == null) return;
        }

        Vector3 delta = player.position - transform.position;
        delta.y = 0f;
        if (delta.magnitude > exitRadius) return;

        if (game.HasFile) game.ReachedExit();
        else game.ShowPrompt("Locked: you need the secret file first");
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, exitRadius);
    }
}