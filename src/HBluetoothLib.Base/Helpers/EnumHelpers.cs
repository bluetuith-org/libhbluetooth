using DotNext.Numerics;

namespace HBluetoothLib.Base.Helpers;

public static class EnumHelpers
{
    public static bool EnumHasFlag<TE>(this TE prop, TE value)
        where TE : struct, Enum
    {
        var p = new Enum<TE>(prop);
        var v = new Enum<TE>(value);

        return (p & v) == v;
    }
}
