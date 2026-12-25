using UnityEngine;

/// <summary>
/// A collectable crystal. Every frame it is MOVED (bobs up/down), ROTATED (spins) and
/// SCALED (pulses) from code using Time.deltaTime.
/// Collected by walking into it (trigger) or by clicking it (see RaycastPicker).
/// Topics: Transformations (scripted translate/rotate/scale), Physics (trigger events), Particles.
/// </summary>
public class Crystal : MonoBehaviour
{
    [Header("Motion")]
    [SerializeField] private float bobHeight = 0.25f;
    [SerializeField] private float bobSpeed = 2f;
    [SerializeField] private float spinSpeed = 90f; // degrees per second
    [SerializeField] private float pulseAmount = 0.1f;
    [SerializeField] private float pulseSpeed = 3f;

    [Header("Feedback")]
    [SerializeField] private ParticleSystem collectEffectPrefab;
    [SerializeField] private AudioClip collectSound;

    private Vector3 startPosition;
    private Vector3 startScale;
    private float time;
    private bool collected;

    private void Start()
    {
        startPosition = transform.localPosition;
        startScale = transform.localScale;
        time = Random.value * 10f; // so not all crystals move in sync
    }

    private void Update()
    {
        time += Time.deltaTime;

        // TRANSLATE: up and down with a sine wave
        transform.localPosition = startPosition + Vector3.up * (Mathf.Sin(time * bobSpeed) * bobHeight);

        // ROTATE: multiply by a small quaternion each frame (spin around world up)
        transform.rotation = Quaternion.AngleAxis(spinSpeed * Time.deltaTime, Vector3.up) * transform.rotation;

        // SCALE: gentle "breathing" pulse
        transform.localScale = startScale * (1f + Mathf.Sin(time * pulseSpeed) * pulseAmount);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) Collect();
    }

    public void Collect()
    {
        if (collected) return;
        collected = true;

        if (collectEffectPrefab != null)
        {
            ParticleSystem effect = Instantiate(collectEffectPrefab, transform.position, Quaternion.identity);
            Destroy(effect.gameObject, 3f);
        }
        if (collectSound != null)
            AudioSource.PlayClipAtPoint(collectSound, transform.position);

        if (GameManager.Instance != null)
            GameManager.Instance.AddCrystal();

        Destroy(gameObject);
    }
}
