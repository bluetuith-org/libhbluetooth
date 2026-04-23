using System.Runtime.InteropServices;

namespace HBluetoothLib.Base.Models;

[Flags]
public enum FeatureFlags : uint
{
    FeatureConnection = 1 << 1,
    FeaturePairing = 1 << 2,
    FeatureSendFile = 1 << 3,
    FeatureReceiveFile = 1 << 4,
}

[StructLayout(LayoutKind.Sequential)]
public readonly struct Features(FeatureFlags flags)
{
    public readonly FeatureFlags Flags = flags;
}
