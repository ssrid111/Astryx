using System.Collections;
using UnityEngine;

// =============================================================================
// CameraShake
// Author: Hamitha Viyyapu
//
// Short screen shake (Level 3 wrong button). Runs after PlayerCameraFollow,
// adds a small offset for this frame's render and takes it back off at the end
// of the frame, so the follow camera keeps full control of the position.
// =============================================================================
[DefaultExecutionOrder(100)]
public class CameraShake : MonoBehaviour
{
    private float strength;
    private float until;
    private float duration;
    private Vector3 applied;

    public void Shake(float amount, float seconds)
    {
        strength = amount;
        duration = Mathf.Max(0.01f, seconds);
        until    = Time.time + duration;
    }

    private void LateUpdate()
    {
        if (Time.time >= until) return;
        float fade = (until - Time.time) / duration;
        applied = (Vector3)(Random.insideUnitCircle * strength * fade);
        transform.position += applied;
        StartCoroutine(Undo());
    }

    private IEnumerator Undo()
    {
        yield return new WaitForEndOfFrame();
        transform.position -= applied;
        applied = Vector3.zero;
    }
}
