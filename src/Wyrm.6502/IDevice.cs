namespace Wyrm._6502;

/// <summary>
/// The interface to a device.
/// </summary>
public interface IDevice
{
    /// <summary>
    /// The address this device starts at.
    /// </summary>
    ushort AddressStart { get; }
    /// <summary>
    /// The size of the address space provided by this device.
    /// </summary>
    ushort Size { get; }
    /// <summary>
    /// Reads from the device at a specific address.
    /// </summary>
    /// <param name="address">The address to read from.</param>
    /// <returns>The value at that address.</returns>
    byte Read(ushort address);
    /// <summary>
    /// Writes a value to a specific address.
    /// </summary>
    /// <param name="address">The address to write to.</param>
    /// <param name="value">The value to write.</param>
    void Write(ushort address, byte value);

    /* TODO:
     * Reset => false to reset
     * NonMaskableInterrupt => to false to trigger
     * Interrupt => false to trigger
     * Ready => false to pause
    */
}
