using Wyrm._6502.Events;

namespace Wyrm._6502;

/// <summary>
/// Interface to the 6502 software emulator.
/// </summary>
public interface IEmulator6502
{
    /// <summary>
    /// Performs a CPU cycle.
    /// This is a Fetch - Decode - Execute cycle.
    /// This should be called every microsecond for a 1MHz CPU.
    /// </summary>
    void PerformCpuCycle();

    /// <summary>
    /// Phase 1 trigger.
    /// Triggered at the start of the CPU cycle.
    /// You should return immediately so long-running events should be run asynchronously.
    /// </summary>
    event Callback? Trigger1;

    /// <summary>
    /// Phase 2 trigger.
    /// Triggered on a separate thread after the Fetch and Decode parts of the CPU cycle.
    /// You should return immediately so long-running events should be run asynchronously.
    /// </summary>
    event Callback? Trigger2;

    /// <summary>
    /// Triggers the reset sequence.
    /// Set false to start the reset sequence.
    /// The reset sequence then proceeds when this is set to true.
    /// Reset sequence:
    /// Sets the A, X, and Y registers to 0.
    /// Sets the Stack Pointer to 0xFD.
    /// Sets the Status Register with U = 1 and I = 1.
    /// Loads the Program Counter with the vector at 0xFFFC/0xFFFD (lo/hi).
    /// This takes 8 CPU cycles.
    /// </summary>
    bool Reset { get; set; }

    /// <summary>
    /// Triggers a non-maskable interrupt (edge triggered true to false).
    /// This is triggered after the current operation is executed.
    /// Sequence:
    /// Pushes the Program Counter onto the stack hi byte first.
    /// Sets the Status Register with U = 1, B = 0.
    /// Pushes the Status Register onto the stack.
    /// Sets the Status Register with I = 1.
    /// Loads the Program Counter with the vector at 0xFFFA/0xFFFB (lo/hi).
    /// This takes 8 CPU cycles.
    /// </summary>
    bool NonMaskableInterrupt { get; set; }

    /// <summary>
    /// Triggers a maskable interrupt when false (level triggered).
    /// This is triggered after the current operation is executed.
    /// This only triggers if the Status Register has I = 0.
    /// Sequence:
    /// Pushes the Program Counter onto the stack hi byte first.
    /// Sets the Status Register with U = 1, B = 0.
    /// Pushes the Status Register onto the stack.
    /// Sets the Status Register with I = 1.
    /// Loads the Program Counter with the vector at 0xFFFE/0xFFFF (lo/hi).
    /// This takes 7 CPU cycles.
    /// </summary>
    bool Interrupt { get; set; }

    /// <summary>
    /// Sets the ready state.
    /// If set to false then the next (or current) read cycle (fetching data from the bus) repeats until set to true.
    /// </summary>
    bool Ready { get; set; }

    /// <summary>
    /// Triggered when an opcode is fetched.
    /// </summary>
    event Callback? Synchronise;

    /// <summary>
    /// Triggered when a byte is to be read from the bus.
    /// </summary>
    event ReadCallback Read;

    /// <summary>
    /// Triggered when a byte is to be written on the bus.
    /// </summary>
    event WriteCallback Write;

    /// <summary>
    /// Sets the Status Register with O = 1.
    /// </summary>
    void SetOverflow();

    /// <summary>
    /// Gets the 6502 registers.
    /// </summary>
    IRegisters Registers { get; }
}
