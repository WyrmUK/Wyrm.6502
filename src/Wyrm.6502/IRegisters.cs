namespace Wyrm._6502;

/// <summary>
/// Read-only interface for the 6502 registers.
/// </summary>
public interface IRegisters
{
    /// <summary>
    /// Gets the value of the Accumulator.
    /// </summary>
    byte Accumulator { get; }

    /// <summary>
    /// Gets the value of the X register.
    /// </summary>
    byte XRegister { get; }

    /// <summary>
    /// Gets the value of the Y register.
    /// </summary>
    byte YRegister { get; }

    /// <summary>
    /// Gets the value of the Stack Pointer.
    /// It is implied that the address is 0x0100 + SP.
    /// The SP is decremented when pushing and incremented when pulling.
    /// </summary>
    byte StackPointer { get; }

    /// <summary>
    /// Gets the value of the Program Counter.
    /// This is the address of the next byte (opcode or operand) to be fetched.
    /// </summary>
    ushort ProgramCounter { get; }

    /// <summary>
    /// Gets the value of the status register.
    /// You can use the <see cref="Constants.StatusFlag"/> enum to examine the individual flags.
    /// </summary>
    byte StatusRegister { get; }
}
