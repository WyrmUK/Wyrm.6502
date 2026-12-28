namespace Wyrm._6502;

/// <summary>
/// Additional interface for a device requiring a Synchronise callback from the CPU.
/// </summary>
public interface ISynchronise
{
    /// <summary>
    /// The Synchronise callback.
    /// </summary>
    void Synchronise();
}
