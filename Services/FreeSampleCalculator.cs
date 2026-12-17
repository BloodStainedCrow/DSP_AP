using System;

namespace DSP_AP.Services;

public static class FreeSampleCalculator
{
    public static int GetExtraCount(int mode, int stackSize, int craftCount, int vanillaCount)
    {
        int desired;
        switch (mode)
        {
            case 0:
                return 0;
            case 1:
                desired = craftCount;
                break;
            case 2:
                desired = (stackSize + 1) / 2;
                break;
            case 3:
                desired = stackSize;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(mode));
        }
        return Math.Max(0, desired - vanillaCount);
    }
}
