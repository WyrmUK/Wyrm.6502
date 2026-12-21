namespace Wyrm._6502;

/// <summary>
/// The bus class.
/// </summary>
public class Bus : IBus
{
    private readonly Dictionary<ushort, IList<IDevice>> _pages = [];

    /// <summary>
    /// Creates a new <see cref="Bus"/> instance.
    /// </summary>
    /// <param name="_6502">An <see cref="IEmulator6502"/> instance.</param>
    /// <param name="devices">An <see cref="IEnumerable{T}"/> of <see cref="IDevice"/> instances.</param>
    public Bus(IEmulator6502 _6502, IEnumerable<IDevice> devices)
    {
        _6502.Read += _6502_Read;
        _6502.Write += _6502_Write;
        SetDevices(devices);
    }

    private void SetDevices(IEnumerable<IDevice> devices)
    {
        foreach (var device in devices)
        {
            foreach (var page in GetMemoryPages(device))
            {
                _pages.TryAdd(page, []);
                _pages[page].Add(device);
            }
        }
    }

    private static IEnumerable<ushort> GetMemoryPages(IDevice device) =>
        Enumerable.Range(device.AddressStart >> 8, (device.Size >> 8) + ((device.Size & 0xFF) == 0 ? 0 : 1))
                  .Select(i => (ushort)(i << 8));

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
}
