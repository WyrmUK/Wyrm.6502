namespace Wyrm._6502;

/// <summary>
/// The ROM device class.
/// </summary>
/// <remarks>
/// Creates a new <see cref="Rom"/> device.
/// </remarks>
/// <param name="addressStart">The starting address on the bus.</param>
/// <param name="contents">The contents of the ROM.</param>
public class Rom(ushort addressStart, byte[] contents) : IDevice
{
    /// <summary>
    /// The memory space.
    /// </summary>
    protected readonly byte[] _memory = contents;

    /// <inheritdoc/>
    public virtual ushort AddressStart { get; } = addressStart;

    /// <inheritdoc/>
    public virtual ushort Size => (ushort)_memory.Length;

    /// <inheritdoc/>
    public virtual byte Read(ushort address) =>
        _memory[address - AddressStart];

    /// <summary>
    /// Does nothing.
    /// </summary>
    /// <param name="address">Ignored.</param>
    /// <param name="value">Ignored.</param>
    public virtual void Write(ushort address, byte value)
    {
    }
}
