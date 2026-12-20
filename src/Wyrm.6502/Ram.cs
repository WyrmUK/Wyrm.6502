namespace Wyrm._6502;

/// <summary>
/// The RAM device class.
/// </summary>
/// <remarks>
/// Creates a new <see cref="Ram"/> device.
/// </remarks>
/// <param name="addressStart">The starting address on the bus.</param>
/// <param name="size">The size of the RAM.</param>
public class Ram(ushort addressStart, ushort size) : Rom(addressStart, new byte[size])
{
    /// <inheritdoc cref="IDevice.Write(ushort, byte)"/>
    public override void Write(ushort address, byte value) =>
        _memory[address - AddressStart] = value;
}
