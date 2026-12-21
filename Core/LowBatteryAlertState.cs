using System;

namespace BudsConnect.Core;

public sealed class LowBatteryAlertState
{
    private bool alerted;
    private int previousThreshold = 20;

    public bool ShouldNotify(int? level, int threshold, bool enabled)
    {
        threshold = Math.Clamp(threshold, 1, 99);
        if (threshold != previousThreshold)
        {
            alerted = false;
            previousThreshold = threshold;
        }
        if (level >= Math.Min(100, threshold + 5)) alerted = false;
        if (!enabled || !level.HasValue || level >= threshold || alerted) return false;
        alerted = true;
        return true;
    }
}
