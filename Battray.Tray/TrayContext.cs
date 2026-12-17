using Battray.Providers;
using Microsoft.Win32;

namespace Battray.Tray;

/// <summary>
/// Um ícone na bandeja por dispositivo. Atualiza a cada <see cref="Interval"/>,
/// ou na hora ao clicar com o botão esquerdo em qualquer ícone.
/// </summary>
internal sealed class TrayContext : ApplicationContext
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(2);

    // Quem não respondeu (ex.: dongle ainda não pronto logo após o login) é
    // consultado de novo a cada 5 s, por até 12 vezes; depois, só no ritmo normal.
    private static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(5);
    private const int MaxRetries = 12;

    private const IconStyle Style = IconStyle.Block;

    private readonly List<(IBatteryProvider Provider, NotifyIcon Icon)> _items = [];
    private readonly ToolStripMenuItem _lastRead = new("Última leitura: --") { Enabled = false };
    private readonly System.Windows.Forms.Timer _timer;
    private readonly System.Windows.Forms.Timer _retryTimer;
    private readonly HashSet<NotifyIcon> _missing = []; // sem resposta na última leitura
    private int _retriesLeft = MaxRetries;
    private bool _busy;

    public TrayContext()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add(_lastRead);
        menu.Items.Add("Atualizar agora", null, (_, _) => RefreshNow());
        var autoStart = new ToolStripMenuItem("Iniciar com o Windows") { Checked = AutoStart.IsEnabled, CheckOnClick = true };
        autoStart.CheckedChanged += (_, _) => AutoStart.Set(autoStart.Checked);
        menu.Items.Add(autoStart);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Sair", null, (_, _) => ExitThread());

        // Ordem de criação = ordem na bandeja (mouse à esquerda, teclado à direita).
        IBatteryProvider[] devices =
        [
            new DellBatteryProvider(DellPeripheral.Mouse),
            new DellBatteryProvider(DellPeripheral.Keyboard),
        ];
        foreach (var provider in devices)
        {
            var icon = new NotifyIcon
            {
                Icon = IconRenderer.Render(null, Style),
                Text = $"{provider.Name}: lendo…",
                ContextMenuStrip = menu,
                Visible = true,
            };
            icon.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) RefreshNow(); };
            _items.Add((provider, icon));
        }

        _timer = new System.Windows.Forms.Timer { Interval = (int)Interval.TotalMilliseconds };
        _timer.Tick += (_, _) => RefreshAll();
        _timer.Start();

        _retryTimer = new System.Windows.Forms.Timer { Interval = (int)RetryInterval.TotalMilliseconds };
        _retryTimer.Tick += (_, _) => RefreshAll(onlyMissing: true);

        // Ao mudar a escala (DPI) o tamanho do ícone muda: redesenha.
        SystemEvents.DisplaySettingsChanged += OnDisplayChanged;

        RefreshAll();
    }

    /// <summary>Pedido do usuário: lê tudo e volta a ter direito às tentativas rápidas.</summary>
    private void RefreshNow()
    {
        _retriesLeft = MaxRetries;
        RefreshAll();
    }

    private async void RefreshAll(bool onlyMissing = false)
    {
        if (_busy) return;
        _busy = true;
        _retryTimer.Stop();
        try
        {
            // Dispositivos em paralelo: um lento não segura o ícone do outro.
            await Task.WhenAll(_items
                .Where(i => !onlyMissing || _missing.Contains(i.Icon))
                .Select(i => RefreshOne(i.Provider, i.Icon)));
            _lastRead.Text = $"Última leitura: {DateTime.Now:HH:mm}";
        }
        finally { _busy = false; }

        if (_missing.Count == 0) _retriesLeft = MaxRetries;
        else if (_retriesLeft-- > 0) _retryTimer.Start();
    }

    private async Task RefreshOne(IBatteryProvider provider, NotifyIcon icon)
    {
        // A leitura HID pode levar alguns segundos: fora da thread da UI.
        BatteryReading? r;
        try { r = await Task.Run(provider.ReadBattery); }
        catch { r = null; }

        if (r is null) _missing.Add(icon);
        else _missing.Remove(icon);
        Show(icon, provider, r);
    }

    private static void Show(NotifyIcon icon, IBatteryProvider provider, BatteryReading? reading)
    {
        var old = icon.Icon;
        icon.Icon = IconRenderer.Render(reading, Style);
        old?.Dispose();

        string level = reading?.Percent is int percent
            ? $"{percent}%"
            : reading?.Detail ?? "sem leitura";
        icon.Text = $"{provider.Name}: {level}";
    }

    private void OnDisplayChanged(object? sender, EventArgs e) => RefreshAll();

    protected override void ExitThreadCore()
    {
        SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
        _timer.Stop();
        _retryTimer.Stop();
        foreach (var (_, icon) in _items)
        {
            icon.Visible = false; // remove da bandeja na hora, sem "ícone fantasma"
            icon.Icon?.Dispose();
            icon.Dispose();
        }
        base.ExitThreadCore();
    }
}

/// <summary>Liga/desliga a inicialização com o Windows (HKCU\...\Run).</summary>
internal static class AutoStart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Battray.Dell";

    public static bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key is not null && IsRegistered(key);
        }
    }

    public static void Set(bool enabled)
    {
        if (enabled)
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            key.SetValue(ValueName, StartupCommand());
            return;
        }

        using var existing = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        if (existing is not null && IsRegistered(existing))
            existing.DeleteValue(ValueName, throwOnMissingValue: false);
    }

    private static bool IsRegistered(RegistryKey key) =>
        key.GetValue(ValueName) is string command &&
        string.Equals(command, StartupCommand(), StringComparison.OrdinalIgnoreCase);

    private static string StartupCommand()
    {
        string executable = Environment.ProcessPath ??
            throw new InvalidOperationException("Não foi possível localizar o executável do Battray Dell.");

        string command = $"\"{executable}\"";
        if (string.Equals(Path.GetFileName(executable), "dotnet.exe", StringComparison.OrdinalIgnoreCase))
        {
            string assembly = Path.GetFullPath(Environment.GetCommandLineArgs()[0]);
            command += $" \"{assembly}\"";
        }

        return command;
    }
}
