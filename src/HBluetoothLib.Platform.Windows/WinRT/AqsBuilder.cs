using DotNext.Buffers;
using HBluetoothLib.Base.Generic;
using HBluetoothLib.Base.Logging;
using HBluetoothLib.Base.Models;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

namespace HBluetoothLib.Platform.Windows.WinRT;

internal ref struct AqsBuilder(int initialCapacity) : IDisposable
{
    private const int MinimumQuerySize = 250;

    internal BufferWriterSlim<char> Buffer = new(initialCapacity);

    private static ScopedValue<AqsBuilder> Create(int capacity)
    {
        var holder = ScopedValue<AqsBuilder>.Create(new AqsBuilder(capacity));

        return holder;
    }

    internal static string CreateForAnyBluetoothDevice()
    {
        using var instance = Create(MinimumQuerySize);

        return instance
            .ValueRef.WriteString(
                "System.Devices.DevObjectType:=5 AND System.Devices.Aep.ProtocolId:=\"{E0CBF06C-CD8B-4647-BB8A-263B43F0F974}\""
            )
            .And()
            .StartGroup()
            .StartGroup()
            .WriteString("System.Devices.Aep.IsPaired:=System.StructuredQueryType.Boolean#False")
            .Or()
            .WriteString("System.Devices.Aep.IsPaired:=System.StructuredQueryType.Boolean#True")
            .EndGroup()
            .Or()
            .WriteString(
                "System.Devices.Aep.Bluetooth.IssueInquiry:=System.StructuredQueryType.Boolean#False"
            )
            .EndGroup()
            .GetString();
    }

    internal static string CreateForBluetoothDevice(scoped ref DeviceId deviceId, bool isLe)
    {
        using var instance = Create(MinimumQuerySize);

        _ = instance
            .ValueRef.WriteString(
                "System.Devices.DevObjectType:=5 AND System.Devices.Aep.ProtocolId:=\"{E0CBF06C-CD8B-4647-BB8A-263B43F0F974}\""
            )
            .And()
            .StartGroup()
            .WriteProperty(
                "System.Devices.Aep.AepId",
                (deviceId, isLe),
                static (ref arg, ref sb) =>
                {
                    const string aepPrefixClassic = "Bluetooth#Bluetooth";
                    const string aepPrefixLe = "BluetoothLE#BluetoothLE";

                    var deviceIdArg = arg.deviceId;
                    var isLeArg = arg.isLe;

                    if (isLeArg)
                    {
                        sb.Write(aepPrefixLe);
                    }
                    else
                    {
                        sb.Write(aepPrefixClassic);
                    }

                    deviceIdArg.AppendToBuffer(ref sb);
                }
            )
            .Or()
            .WriteString(
                "System.Devices.Aep.Bluetooth.IssueInquiry:=System.StructuredQueryType.Boolean#False"
            )
            .EndGroup();

        return instance.ValueRef.GetString();
    }

    internal static bool CreateForDeviceIdFromSelector(
        BluetoothDevice device,
        string selector,
        out string deviceId
    )
    {
        deviceId = "";

        try
        {
            if (
                !device.DeviceInformation.Properties.TryGetValue(
                    "System.Devices.Aep.ContainerId",
                    out var value
                )
                || value == null
            )
            {
                return false;
            }

            using var instance = Create(MinimumQuerySize);
            var aqs = instance
                .ValueRef.WriteString(selector)
                .And()
                .WriteProperty(
                    "System.Devices.ContainerId",
                    (Guid)value,
                    static (ref guid, ref sb) =>
                    {
                        sb.Write(guid.ToString("b"));
                    }
                )
                .GetString();

            IReadOnlyList<DeviceInformation> list = DeviceInformation.FindAllAsync(aqs).RunSync();
            if (list is not { Count: 1 })
            {
                return false;
            }

            deviceId = list[0].Id;

            return true;
        }
        catch (Exception ex)
        {
            ExceptionLogger.Log(ex);
            return false;
        }
    }

    public void Dispose() => Buffer.Dispose();
}

internal delegate void AqsWriterAction<T>(ref T arg, ref BufferWriterSlim<char> sb);

internal static class AqsBuilderStatic
{
    extension(ref AqsBuilder builder)
    {
        internal ref AqsBuilder WriteString(ReadOnlySpan<char> content)
        {
            builder.Buffer.Write(content);

            return ref builder;
        }

        internal ref AqsBuilder WriteProperty<T>(
            ReadOnlySpan<char> propertyName,
            T arg,
            AqsWriterAction<T> action
        )
        {
            builder.Buffer.Write(propertyName);
            builder.Buffer.Write(":=\"");
            action(ref arg, ref builder.Buffer);
            builder.Buffer.Write("\"");

            return ref builder;
        }

        internal ref AqsBuilder StartGroup()
        {
            builder.Buffer.Write("(");
            return ref builder;
        }

        internal ref AqsBuilder EndGroup()
        {
            builder.Buffer.Write(")");
            return ref builder;
        }

        internal ref AqsBuilder And()
        {
            builder.Buffer.Write(" AND ");
            return ref builder;
        }

        internal ref AqsBuilder Or()
        {
            builder.Buffer.Write(" OR ");
            return ref builder;
        }

        public string GetString() => builder.Buffer.ToString();
    }
}
