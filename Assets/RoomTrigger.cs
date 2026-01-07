using UnityEngine;

public class RoomTrigger : MonoBehaviour
{
    public Collider2D roomCollider;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Player"))
        {
            CameraFollow cam = Camera.main.GetComponent<CameraFollow>();
            Bounds b = roomCollider.bounds;
            cam.SetBounds(b);
        }
    }
}