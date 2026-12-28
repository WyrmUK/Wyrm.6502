namespace Wyrm._6502;

/// <summary>
/// Interface to the address bus.
/// </summary>
public interface IBus
{
    /// <summary>
    /// Performs a CPU cycle.
    /// This also can trigger the devices.
    /// This should be called every microsecond for a 1MHz CPU.
    /// </summary>
    void PerformCpuCycle();
}
