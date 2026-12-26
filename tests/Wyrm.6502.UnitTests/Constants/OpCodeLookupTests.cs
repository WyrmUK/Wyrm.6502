using Shouldly;
using Wyrm._6502.Constants;
using Wyrm._6502.Models;

namespace Wyrm._6502.UnitTests.Constants;

public class OpCodeLookupTests
{
    [Theory]
    [MemberData(nameof(OpCodeLookups))]
    internal void OpCodeLookup_Should_Have_OpCode_Same_As_Key((byte Code, byte OpCode, byte AddressingMode) lookup)
    {
        var codeEnumValue = (AddressingMode)lookup.AddressingMode switch
        {
            AddressingMode.Implied => ((OpCodeImplied)lookup.Code).ToString(),
            AddressingMode.Accumulator => ((OpCodeAccumulator)lookup.Code).ToString(),
            AddressingMode.Number => ((OpCodeNumber)lookup.Code).ToString(),
            AddressingMode.Absolute => ((OpCodeAbsolute)lookup.Code).ToString(),
            AddressingMode.ZeroPage => ((OpCodeZeroPage)lookup.Code).ToString(),
            AddressingMode.Relative => ((OpCodeRelative)lookup.Code).ToString(),
            AddressingMode.AbsoluteIndirect => ((OpCodeAbsoluteIndirect)lookup.Code).ToString(),
            AddressingMode.AbsoluteIndexedX => ((OpCodeAbsoluteIndexedX)lookup.Code).ToString(),
            AddressingMode.AbsoluteIndexedY => ((OpCodeAbsoluteIndexedY)lookup.Code).ToString(),
            AddressingMode.ZeroPageIndexedX => ((OpCodeZeroPageIndexedX)lookup.Code).ToString(),
            AddressingMode.ZeroPageIndexedY => ((OpCodeZeroPageIndexedY)lookup.Code).ToString(),
            AddressingMode.ZeroPageIndexedXIndirect => ((OpCodeZeroPageIndexedXIndirect)lookup.Code).ToString(),
            AddressingMode.ZeroPageIndirectIndexedY => ((OpCodeZeroPageIndirectIndexedY)lookup.Code).ToString(),
            _ => throw new ArgumentException("Unknown AddressingMode")
        };

        codeEnumValue.ShouldBe(((OpCode)lookup.OpCode).ToString());
    }

    #region Test Data

    public static readonly TheoryData<(byte, byte, byte)> OpCodeLookups =
        [.. OpCodeLookup.OpCodeLookupTable.Select(l => (l.Key, (byte)l.Value.OpCode, (byte)l.Value.AddressingMode)).ToList()];

    #endregion
}
