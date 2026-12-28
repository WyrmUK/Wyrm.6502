namespace Wyrm._6502;

/// <summary>
/// Additional interface for a device requiring a Trigger1 callback from the CPU.
/// </summary>
public interface ITrigger1
{
    /// <summary>
    /// The Trigger 1 callback.
    /// </summary>
    void Trigger1();
}
