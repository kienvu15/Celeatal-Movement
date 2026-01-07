using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    public Collider2D roomCollider; // Gán trong Inspector

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            PlayerDeath pd = collision.GetComponent<PlayerDeath>();
            if (pd != null)
            {
                pd.SetCheckpoint(transform.position, roomCollider);
            }
        }
    }
}
