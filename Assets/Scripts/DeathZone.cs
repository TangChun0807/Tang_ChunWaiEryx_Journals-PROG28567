
using UnityEngine;

public class DeathZone : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {

        // Check if the object entering the death zone has a PlayerController.
        PlayerController player = other.GetComponent<PlayerController>();

        // Call the die method when the player touches the death zone.
        if (player != null)
        {
            player.die();
        }
    }
}
