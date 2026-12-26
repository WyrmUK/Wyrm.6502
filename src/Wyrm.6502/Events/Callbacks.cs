namespace Wyrm._6502.Events;

/// <summary>
/// A simple callback.
/// </summary>
public delegate void Callback();

/// <summary>
/// A callback to read a value from the bus.
/// </summary>
/// <param name="address">The address to read from.</param>
/// <returns>The value at the address.</returns>
public delegate byte ReadCallback(ushort address);

/// <summary>
/// A callback to write a value to the bus.
/// </summary>
/// <param name="address">The address to write to.</param>
/// <param name="value">The value to write.</param>
public delegate void WriteCallback(ushort address, byte value);
