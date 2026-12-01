using UnityEngine;

// =============================================================================
// AlyssaObjectiveHint
// Author: Hamitha Viyyapu
//
// Highlights the broken console when the player rolls HINT.
// =============================================================================
public class AlyssaObjectiveHint : MonoBehaviour
{
    [SerializeField] private AlyssaFateEffectController fate;
    [SerializeField] private RepairPanel          panel;

    [SerializeField] private float pulseSpeed  = 4f;
    [SerializeField] private float pulseAmount = 0.12f;
    [SerializeField] private Color hintColor   = new Color(0.55f, 1f, 0.8f);

    private Transform      current;
    private SpriteRenderer currentRenderer;
    private Vector3        baseScale;
    private Color          baseColor;

    public Transform CurrentTarget => current;

    private void Update()
    {
        Transform target = fate != null && fate.HintActive && panel != null && !panel.IsRepaired
            ? panel.transform : null;
        if (target != current) Highlight(target);
        if (current == null) return;

        float t = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
        current.localScale = baseScale * (1f + pulseAmount * t);
        if (currentRenderer != null) currentRenderer.color = Color.Lerp(baseColor, hintColor, t);
    }

    private void Highlight(Transform target)
    {
        // put the old target back to normal
        if (current != null)
        {
            current.localScale = baseScale;
            if (currentRenderer != null) currentRenderer.color = baseColor;
        }

        current = target;
        currentRenderer = null;
        if (current == null) return;

        baseScale       = current.localScale;
        currentRenderer = current.GetComponent<SpriteRenderer>();
        baseColor       = currentRenderer != null ? currentRenderer.color : Color.white;
    }

    private void OnDisable() => Highlight(null);
}
