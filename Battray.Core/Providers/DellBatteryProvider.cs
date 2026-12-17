using System.Text;
using HidSharp;

namespace Battray.Providers;

public enum DellPeripheral : byte
{
    Keyboard = 0x01,
    Mouse = 0x02,
}

/// <summary>Lê a bateria do kit Dell KM5221W pelo receptor USB.</summary>
public sealed class DellBatteryProvider : IBatteryProvider
{
    private const int VendorId = 0x413C;
    private const int ProductId = 0x2514;
    private const int ReportLength = 32;
    private const byte ReportId = 0x08;
    private const byte ReadSlot = 0x03;
    private const byte ReadPercent = 0x10;
    private const byte BatteryCapability = 0x10;
    private const int SlotCount = 6;

    private readonly DellPeripheral _peripheral;
    private readonly string _model;

    public DellBatteryProvider(DellPeripheral peripheral)
    {
        _peripheral = peripheral;
        (Name, _model) = peripheral switch
        {
            DellPeripheral.Mouse => ("Mouse Dell MS3121W", "MS3121W"),
            DellPeripheral.Keyboard => ("Teclado Dell KB3121W", "KB3121W"),
            _ => throw new ArgumentOutOfRangeException(nameof(peripheral)),
        };
    }

    public string Name { get; }

    public BatteryReading? ReadBattery()
    {
        // O receptor compartilha a resposta HID entre as duas consultas da bandeja e do CLI.
        using var receiver = new Mutex(false, @"Local\Battray.DellReceiver.413C2514");
        try
        {
            if (!receiver.WaitOne(TimeSpan.FromSeconds(2))) return null;
        }
        catch (AbandonedMutexException)
        {
            // A instância anterior saiu e o sistema já concedeu o mutex a esta.
        }

        try
        {
            var device = DeviceList.Local.GetHidDevices(VendorId, ProductId)
                .FirstOrDefault(IsManagementCollection);
            if (device is null || !device.TryOpen(out var stream)) return null;

            using (stream)
            {
                for (byte slot = 1; slot <= SlotCount; slot++)
                {
                    var record = Query(stream, ReadSlot, slot);
                    if (record is null || record[3] != (byte)_peripheral) continue;

                    string model = Encoding.ASCII.GetString(record, 8, 20).TrimEnd('\0');
                    if (!string.Equals(model, _model, StringComparison.OrdinalIgnoreCase)) continue;

                    if ((record[30] & BatteryCapability) == 0)
                        return new BatteryReading(Name, null, ChargeStatus.Unknown, "bateria indisponível");

                    var battery = Query(stream, ReadPercent, slot);
                    if (battery is not null && battery[3] <= 100)
                        return new BatteryReading(Name, battery[3], ChargeStatus.Unknown);
                }
            }

            return null;
        }
        catch (IOException)
        {
            return null;
        }
        finally
        {
            receiver.ReleaseMutex();
        }
    }

    private static bool IsManagementCollection(HidDevice device) =>
        device.DevicePath.Contains("&mi_02&col02#", StringComparison.OrdinalIgnoreCase) &&
        device.GetMaxFeatureReportLength() == ReportLength &&
        device.GetReportDescriptor().FeatureReports.Any(report => report.ReportID == ReportId);

    // https://github.com/michaelknap/dell-rf/blob/main/docs/PROTOCOL-4503.md
    private static byte[]? Query(HidStream stream, byte command, byte slot)
    {
        var request = new byte[ReportLength];
        request[0] = ReportId;
        request[1] = command;
        request[2] = slot;
        stream.SetFeature(request);

        var response = new byte[ReportLength];
        response[0] = ReportId;
        stream.GetFeature(response);

        return response[0] == ReportId && response[1] == command && response[2] == slot
            ? response
            : null;
    }
}
