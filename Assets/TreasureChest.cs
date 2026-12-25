using System.Collections;
using UnityEngine;

/// <summary>
/// The goal of the game. When the player walks into the trigger (after the gate is open)
/// the lid opens with a keyframe animation, sparkles play, and the win screen appears.
/// Topics: Animation (keyframe clip via Animator trigger), Particles, Physics (trigger).
/// </summary>
public class TreasureChest : MonoBehaviour
{
    [SerializeField] private Animator chestAnimator;   // has an "Open" trigger
    [SerializeField] private ParticleSystem sparkles;
    [SerializeField] private float winDelay = 2f;      // let the animation play first

    private static readonly int OpenHash = Animator.StringToHash("Open");
    private bool opened;

    private void OnTriggerEnter(Collider other)
    {
        if (opened || !other.CompareTag("Player")) return;

        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.GateOpen) return;

        opened = true;
        if (chestAnimator != null) chestAnimator.SetTrigger(OpenHash);
        if (sparkles != null) sparkles.Play();
        StartCoroutine(WinAfterDelay(gm));
    }

    private IEnumerator WinAfterDelay(GameManager gm)
    {
        yield return new WaitForSeconds(winDelay);
        gm.Win();
    }
}
