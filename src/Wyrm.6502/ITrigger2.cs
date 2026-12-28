namespace Wyrm._6502;

/// <summary>
/// Additional interface for a device requiring a Trigger2 callback from the CPU.
/// </summary>
public interface ITrigger2
{
    /// <summary>
    /// The Trigger 2 callback.
    /// </summary>
    void Trigger2();
}
