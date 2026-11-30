using UnityEngine;

// Relays trigger callbacks from the generated beam to its scene controller.
public sealed class SecurityLaserContact : MonoBehaviour
{
    private SecurityLaser _laser;
    public void Initialize(SecurityLaser laser) => _laser = laser;
    private void OnTriggerEnter2D(Collider2D other) => _laser.Touch(other);
    private void OnTriggerStay2D(Collider2D other) => _laser.Touch(other);
}
