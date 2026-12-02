using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class OxygenMeter : MonoBehaviour
{
    [SerializeField] TMP_Text percentageLabel, statusLabel;
    [SerializeField] Image fill;
    [SerializeField, Range(0, 100)] float lowOxygenThreshold = 25f;

    public string StatusText=>statusLabel.text;

    public void Show(float oxygenPercent)
    {
        percentageLabel.text = $"OXYGEN  {Mathf.RoundToInt(oxygenPercent)}%";
        statusLabel.text = oxygenPercent <= lowOxygenThreshold ? "LOW OXYGEN" : "STABLE";
        var rect = fill.rectTransform;
        rect.anchorMax = new Vector2(Mathf.Clamp01(oxygenPercent / 100f), rect.anchorMax.y);
    }
}
