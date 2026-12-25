using UnityEngine;

/// <summary>
/// A crate/barrel with a Rigidbody. When it hits something hard enough it plays a
/// sound and spawns a small dust puff.
/// Topic: Animation and Simulation (rigidbodies, gravity, collision events).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PhysicsCrate : MonoBehaviour
{
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private ParticleSystem dustPrefab;
    [SerializeField] private float minImpactSpeed = 1.5f;

    private void OnCollisionEnter(Collision collision)
    {
        float impactSpeed = collision.relativeVelocity.magnitude;
        if (impactSpeed < minImpactSpeed || collision.contactCount == 0) return;

        Vector3 contactPoint = collision.GetContact(0).point;

        if (hitSound != null)
            AudioSource.PlayClipAtPoint(hitSound, contactPoint, Mathf.Clamp01(impactSpeed / 8f));

        if (dustPrefab != null)
        {
            ParticleSystem dust = Instantiate(dustPrefab, contactPoint, Quaternion.identity);
            Destroy(dust.gameObject, 2f);
        }
    }
}
