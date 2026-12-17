using Battray.Providers;

// Lista de módulos. Para suportar um novo dispositivo, basta adicionar aqui.
IBatteryProvider[] providers =
[
    new DellBatteryProvider(DellPeripheral.Mouse),
    new DellBatteryProvider(DellPeripheral.Keyboard),
];

foreach (var provider in providers)
{
    var r = provider.ReadBattery();
    if (r is null)
    {
        Console.WriteLine($"{provider.Name}: não encontrado / sem resposta");
        continue;
    }

    string? status = r.Status switch
    {
        ChargeStatus.Discharging => "descarregando",
        ChargeStatus.Charging => "carregando",
        ChargeStatus.Full => "carga completa",
        ChargeStatus.Error => "erro de carga",
        _ => null,
    };
    string value = r.Percent is int p ? $"{p}%" : r.Detail ?? "?";
    string detail = status is null ? value : $"{value} ({status})";
    Console.WriteLine($"{r.DeviceName}: {detail}");
}
