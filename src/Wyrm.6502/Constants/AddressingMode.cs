namespace Wyrm._6502.Constants;

internal enum AddressingMode : byte
{
    Implied,
    Accumulator,
    Number,
    Absolute,
    ZeroPage,
    Relative,
    AbsoluteIndirect,
    AbsoluteIndexedX,
    AbsoluteIndexedY,
    ZeroPageIndexedX,
    ZeroPageIndexedY,
    ZeroPageIndexedXIndirect,
    ZeroPageIndirectIndexedY
}
