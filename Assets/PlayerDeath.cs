using System.Collections;
using UnityEngine;

public class PlayerDeath : MonoBehaviour
{
    private bool isDead = false;
    private Vector3 respawnPoint;
    private Collider2D respawnRoom;   // NEW: room tại checkpoint

    [Header("Respawn Settings")]
    public float respawnDelay = 2f;

    private Rigidbody2D rb;
    private Collider2D col;
    private Animator anim;
    private Movement movement;

    private CameraFollow camFollow; // tham chiếu camera script

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        col = GetComponent<Collider2D>();
        anim = GetComponent<Animator>();
        movement = GetComponent<Movement>();

        respawnPoint = transform.position;

        // tìm camera follow
        if (Camera.main != null)
            camFollow = Camera.main.GetComponent<CameraFollow>();

        // nếu trong scene đã có roomCollider mặc định thì gán vào
        var startRoom = FindFirstObjectByType<RoomTrigger>();
        if (startRoom != null && startRoom.roomCollider != null)
        {
            respawnRoom = startRoom.roomCollider;
            if (camFollow != null) camFollow.SetBounds(respawnRoom.bounds);
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("DeathZone"))
        {
            Die();
        }
    }

    public void Die()
    {
        if (isDead) return;
        isDead = true;

        if (movement != null) movement.enabled = false;
        if (col != null) col.enabled = false;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        if (anim != null) anim.SetTrigger("Die");

        Debug.Log("Player died!");

        StartCoroutine(RespawnCoroutine());
    }

    IEnumerator RespawnCoroutine()
    {
        yield return new WaitForSeconds(respawnDelay);
        Respawn();
    }

    public void Respawn()
    {
        // Reset traps
        FallingTrap[] traps = FindObjectsByType<FallingTrap>(FindObjectsSortMode.None);
        foreach (var trap in traps) trap.ResetTrap();

        // Đưa player về checkpoint
        transform.position = respawnPoint;

        // Cập nhật camera room bound
        if (respawnRoom != null && camFollow != null)
        {
            camFollow.SetBounds(respawnRoom.bounds);
        }

        if (col != null) col.enabled = true;
        if (movement != null) movement.enabled = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;

        isDead = false;
        Debug.Log("Player respawned!");
    }

    // NEW: checkpoint kèm room
    public void SetCheckpoint(Vector3 newPoint, Collider2D roomCollider)
    {
        respawnPoint = newPoint;
        respawnRoom = roomCollider;

        if (camFollow != null && respawnRoom != null)
            camFollow.SetBounds(respawnRoom.bounds);

        Debug.Log("Checkpoint set at " + newPoint);
    }
}
