namespace Wyrm._6502.Constants;

/// <summary>
/// The Status Register flags.
/// </summary>
[Flags]
public enum StatusFlag : byte
{
    /// <summary>
    /// Set if there's an arithmetic carry, no borrow, or shift out 1.
    /// Cleared if there is a borrow or shift out 0.
    /// </summary>
    Carry = 1,
    /// <summary>
    /// Set if the result is 0.
    /// Cleared if the result is not 0.
    /// </summary>
    Zero = 2,
    /// <summary>
    /// If set then maskable interrupts are ignored.
    /// If cleared then maskable interrupts are processed.
    /// </summary>
    InterruptDisable = 4,
    /// <summary>
    /// If set then arithmetic is perfomed as BCD.
    /// If cleared then arithmetic is performed as binary.
    /// </summary>
    DecimalMode = 8,
    /// <summary>
    /// Set if a BRK has last occurred.
    /// Cleared if an NMI, IRQ has last occurred.
    /// </summary>
    Break = 16,
    /// <summary>
    /// Unused.
    /// Always pushed as 1 to the stack.
    /// </summary>
    Unused = 32,
    /// <summary>
    /// Set if signed arithmetic overflows or bit 6 is set in a BIT operation.
    /// Cleared if no signed overflow.
    /// </summary>
    Overflow = 64,
    /// <summary>
    /// Set if the result has bit 7 set.
    /// Cleared if the result has bit 7 cleared.
    /// </summary>
    Negative = 128
}
