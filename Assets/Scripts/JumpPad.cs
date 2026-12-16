using UnityEngine;

public class JumpPad : MonoBehaviour
{
    // Control how fast the player is launched upwards.
    public float bounceSpeed = 18f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Find the PlayerController when an object enters the trigger.
        PlayerController player = other.GetComponentInParent<PlayerController>();


        // Make sure the object is the player before activating the jump pad.
        if (player != null)
        {
            Debug.Log("Jump Pad Activated");

            // Call the bounce method to change the player's vertical speed.
            player.bounce(bounceSpeed);
        }
    }
}