namespace Wyrm._6502;

/// <summary>
/// The bus class.
/// </summary>
public class Bus : IBus, IDisposable
{
    private readonly IEmulator6502 _emulator6502;
    private readonly Dictionary<ushort, List<IDevice>> _pages = [];
    private readonly List<IDevice> _unaddressedDevices = [];

    /// <summary>
    /// Creates a new <see cref="Bus"/> instance.
    /// </summary>
    /// <param name="_6502">An <see cref="IEmulator6502"/> instance.</param>
    /// <param name="devices">An <see cref="IEnumerable{T}"/> of <see cref="IDevice"/> instances.</param>
    public Bus(IEmulator6502 _6502, IEnumerable<IDevice> devices)
    {
        _emulator6502 = _6502;
        _emulator6502.Read += _6502_Read;
        _emulator6502.Write += _6502_Write;
        SetDevices(devices);
    }

    private void SetDevices(IEnumerable<IDevice> devices)
    {
        foreach (var device in devices)
        {
            var memoryPages = GetMemoryPages(device);
            foreach (var page in memoryPages)
            {
                _pages.TryAdd(page, []);
                _pages[page].Add(device);
            }
            if (!memoryPages.Any())
            {
                _unaddressedDevices.Add(device);
            }
            BindDevice(device);
        }
    }

    private static IEnumerable<ushort> GetMemoryPages(IDevice device) =>
        device.Size == 0 ? []
                         : Enumerable.Range(device.AddressStart >> 8, GetMemoryPageSize(device))
                                     .Select(i => (ushort)(i << 8));

    private static int GetMemoryPageSize(IDevice device) =>
        (device.Size >> 8) + ((device.Size & 0xFF) == 0 ? 0 : 1);

    /// <inheritdoc/>
    public virtual void PerformCpuCycle() =>
        _emulator6502.PerformCpuCycle();

    private byte _6502_Read(ushort address)
    {
        if (!_pages.TryGetValue((ushort)(address & 0xFF00), out var devices)) return 0;

        return devices
            .Where(d => d.AddressStart <= address && address < (d.AddressStart + d.Size))
            .Select(d => d.Read(address)).Aggregate((b1, b2) => (byte)(b1 | b2));
    }

    private void _6502_Write(ushort address, byte value)
    {
        if (!_pages.TryGetValue((ushort)(address & 0xFF00), out var devices)) return;

        foreach (var device in devices)
        {
            if (device.AddressStart > address || address >= (device.AddressStart + device.Size)) continue;
            device.Write(address, value);
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Override to perform your own dispose actions.
    /// </summary>
    /// <param name="disposing">True if disposing managed resources.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing) return;

        foreach (var device in GetAllDevices())
        {
            UnbindDevice(device);
        }
        _emulator6502.Write -= _6502_Write;
        _emulator6502.Read -= _6502_Read;
    }

    private IEnumerable<IDevice> GetAllDevices() =>
        _unaddressedDevices.Concat(_pages.SelectMany(x => x.Value));

    private void BindDevice(IDevice device)
    {
        if (device is ITrigger1 trigger1)
        {
            _emulator6502.Trigger1 += trigger1.Trigger1;
        }
        if (device is ITrigger2 trigger2)
        {
            _emulator6502.Trigger2 += trigger2.Trigger2;
        }
        if (device is ISynchronise synchronise)
        {
            _emulator6502.Synchronise += synchronise.Synchronise;
        }
        if (device is ControlDevice controlDevice)
        {
            controlDevice.ResetEvent += Reset;
            controlDevice.NonMaskableInterruptEvent += NonMaskableInterrupt;
            controlDevice.InterruptEvent += Interrupt;
            controlDevice.ReadyEvent += Ready;
        }
    }

    private void Reset()
    {
        _emulator6502.Reset = GetAllControlDevices().All(c => c.Reset);
    }

    private void NonMaskableInterrupt()
    {
        _emulator6502.NonMaskableInterrupt = GetAllControlDevices().All(c => c.NonMaskableInterrupt);
    }

    private void Interrupt()
    {
        _emulator6502.Interrupt = GetAllControlDevices().All(c => c.Interrupt);
    }

    private void Ready()
    {
        _emulator6502.Ready = GetAllControlDevices().All(c => c.Ready);
    }

    private IEnumerable<ControlDevice> GetAllControlDevices() =>
        _unaddressedDevices.Where(x => x is ControlDevice)
                           .Concat(_pages.SelectMany(x => x.Value).Where(x => x is ControlDevice))
                           .Select(x => (ControlDevice)x);

    private void UnbindDevice(IDevice device)
    {
        if (device is ITrigger1 trigger1)
        {
            _emulator6502.Trigger1 -= trigger1.Trigger1;
        }
        if (device is ITrigger2 trigger2)
        {
            _emulator6502.Trigger2 -= trigger2.Trigger2;
        }
        if (device is ISynchronise synchronise)
        {
            _emulator6502.Synchronise -= synchronise.Synchronise;
        }
        if (device is ControlDevice controlDevice)
        {
            controlDevice.ResetEvent -= Reset;
            controlDevice.NonMaskableInterruptEvent -= NonMaskableInterrupt;
            controlDevice.InterruptEvent -= Interrupt;
            controlDevice.ReadyEvent -= Ready;
        }
    }
}
