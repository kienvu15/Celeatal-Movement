using UnityEngine;

public class FallingTrap : MonoBehaviour
{
    public float fallDelay = 0.5f;

    private Rigidbody2D rb;
    private bool hasFallen = false;
    private Vector3 startPos;
    private int defaultLayer;

    public GameObject trigger;
    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        startPos = transform.position;
        defaultLayer = gameObject.layer; // lưu layer ban đầu (vd: "Trap")
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!hasFallen && collision.CompareTag("Player"))
        {
            Invoke(nameof(Fall), fallDelay);
        }
    }

    void Fall()
    {
        rb.bodyType = RigidbodyType2D.Dynamic;
        hasFallen = true;
    }

    public bool dealDamage = true;
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.collider.CompareTag("Player") && dealDamage)
        {
            PlayerDeath death = collision.collider.GetComponent<PlayerDeath>();
            if (death != null)
            {
                death.Die();
            }
        }

        if (collision.collider.CompareTag("Ground"))
        {
            dealDamage = false; //
            rb.bodyType = RigidbodyType2D.Static;
            trigger.SetActive(false);
            gameObject.layer = LayerMask.NameToLayer("Ground");

        }
    }

    // --- Hàm reset trap khi Player respawn ---
    public void ResetTrap()
    {
        rb.bodyType = RigidbodyType2D.Kinematic;
        dealDamage = true;
        trigger.SetActive(true);
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;

        transform.position = startPos;
        hasFallen = false;

        // Trả layer về ban đầu
        gameObject.layer = defaultLayer;
    }
}
