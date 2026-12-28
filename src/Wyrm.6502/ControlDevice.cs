using Wyrm._6502.Events;

namespace Wyrm._6502;

/// <summary>
/// Abstract class for control devices.
/// </summary>
public abstract class ControlDevice : IDevice
{
    /// <inheritdoc/>
    public abstract ushort AddressStart { get; }

    /// <inheritdoc/>
    public abstract ushort Size { get; }

    /// <inheritdoc/>
    public abstract byte Read(ushort address);

    /// <inheritdoc/>
    public abstract void Write(ushort address, byte value);

    internal event Callback? ResetEvent;

    /// <summary>
    /// Triggers the CPU reset sequence.
    /// Set false to start the reset sequence.
    /// The reset sequence then proceeds when this is set to true.
    /// </summary>
    internal protected bool Reset
    {
        get;
        protected set
        {
            field = value;
            ResetEvent?.Invoke();
        }
    } = true;

    internal event Callback? NonMaskableInterruptEvent;

    /// <summary>
    /// Triggers a CPU non-maskable interrupt (edge triggered true to false).
    /// This is triggered after the current operation is executed.
    /// </summary>
    internal protected bool NonMaskableInterrupt
    {
        get;
        protected set
        {
            field = value;
            NonMaskableInterruptEvent?.Invoke();
        }
    } = true;

    internal event Callback? InterruptEvent;

    /// <summary>
    /// Triggers a CPU maskable interrupt when false (level triggered).
    /// This is triggered after the current operation is executed.
    /// This only triggers if the Status Register has I = 0.
    /// </summary>
    internal protected bool Interrupt
    {
        get;
        protected set
        {
            field = value;
            InterruptEvent?.Invoke();
        }
    } = true;

    internal event Callback? ReadyEvent;

    /// <summary>
    /// Sets the CPU ready state.
    /// If set to false then the next (or current) read cycle (fetching data from the bus) repeats until set to true.
    /// </summary>
    internal protected bool Ready
    {
        get;
        protected set
        {
            field = value;
            ReadyEvent?.Invoke();
        }
    } = true;
}
