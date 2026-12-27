using Shouldly;
using Wyrm._6502.Constants;

namespace Wyrm._6502.UnitTests;

public class Emulator6502Tests
{
    [Fact]
    public void Constructor_Plus_One_Cycle_Should_Setup_Emulator()
    {
        _emulator.PerformCpuCycle();

        var registers = (IRegisters)_emulator;
        registers.Accumulator.ShouldBe((byte)0);
        registers.XRegister.ShouldBe((byte)0);
        registers.YRegister.ShouldBe((byte)0);
        registers.StackPointer.ShouldBe(InitialStackPointer);
        registers.ProgramCounter.ShouldBe(ResetAddress);
        registers.StatusRegister.ShouldBe(InitialStatus);
    }

    #region Implied

    [Fact]
    public void Brk_Should_Push_PC_And_SP_With_B_And_Set_I()
    {
        RunTest(BrkTestCode, BrkTestCycles);

        var registers = (IRegisters)_emulator;
        registers.StackPointer.ShouldBe((byte)(InitialStackPointer - 3));
        registers.ProgramCounter.ShouldBe(IrqAddress);
        registers.StatusRegister.ShouldBe(InitialStatus);

        var returnProgramCounter = (ushort)(ResetAddress + BrkTestCode.Length);
        _stack[registers.StackPointer + 3].ShouldBe((byte)(returnProgramCounter >> 8));
        _stack[registers.StackPointer + 2].ShouldBe((byte)(returnProgramCounter & 0xFF));
        _stack[registers.StackPointer + 1].ShouldBe((byte)(StatusFlag.Unused | StatusFlag.Break));
    }

    [Fact]
    public void Php_Should_Push_SR_With_B()
    {
        RunTest(PhpTestCode, PhpTestCycles);

        var registers = (IRegisters)_emulator;
        registers.StackPointer.ShouldBe((byte)(InitialStackPointer - 1));
        registers.StatusRegister.ShouldBe(InitialStatus);

        _stack[registers.StackPointer + 1].ShouldBe((byte)(InitialStatus | (byte)StatusFlag.Break));
    }

    [Fact]
    public void Clc_Should_Clear_C()
    {
        RunTest(ClcTestCode, ClcTestCycles);

        var registers = (IRegisters)_emulator;
        registers.StatusRegister.ShouldBe(InitialStatus);
    }

    [Fact]
    public void Plp_Should_Pull_SR_Ignoring_B()
    {
        RunTest(PlpTestCode, PlpTestCycles);

        var registers = (IRegisters)_emulator;
        registers.StackPointer.ShouldBe(InitialStackPointer);
        registers.StatusRegister.ShouldBe(InitialStatus);
    }

    [Fact]
    public void Sec_Should_Set_C()
    {
        RunTest(SecTestCode, SecTestCycles);

        var registers = (IRegisters)_emulator;
        registers.StatusRegister.ShouldBe((byte)(InitialStatus | (byte)StatusFlag.Carry));
    }

    [Fact]
    public void Rti_Should_Pull_SR_Ignoring_B_And_PC()
    {
        RunTest(BrkTestCode, BrkTestCycles + RtiTestCycles, RtiTestCode);

        var registers = (IRegisters)_emulator;
        registers.StackPointer.ShouldBe(InitialStackPointer);
        registers.ProgramCounter.ShouldBe((ushort)(ResetAddress + BrkTestCode.Length));
        registers.StatusRegister.ShouldBe((byte)StatusFlag.Unused);
    }

    [Fact]
    public void Pha_Should_Push_Accumulator()
    {
        RunTest(PhaTestCode, PhaTestCycles);

        var registers = (IRegisters)_emulator;
        registers.StackPointer.ShouldBe((byte)(InitialStackPointer - 1));

        _stack[registers.StackPointer + 1].ShouldBe(registers.Accumulator);
    }

    [Fact]
    public void Cli_Should_Clear_I()
    {
        RunTest(CliTestCode, CliTestCycles);

        var registers = (IRegisters)_emulator;
        registers.StatusRegister.ShouldBe((byte)StatusFlag.Unused);
    }

    [Fact]
    public void Rts_Should_Pull_PC()
    {
        RunTest(RtsTestCode, RtsTestCycles);

        var registers = (IRegisters)_emulator;
        registers.StackPointer.ShouldBe(InitialStackPointer);
        registers.ProgramCounter.ShouldBe((ushort)(ResetAddress + 3));
    }

    [Theory]
    [MemberData(nameof(PlaData))]
    public void Pla_Should_Pull_Accumulator_With_NZ(byte[] code, int cycles, byte accumulator, byte stackPointer, byte statusRegister)
    {
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.Accumulator.ShouldBe(accumulator);
        registers.StackPointer.ShouldBe(stackPointer);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    [Fact]
    public void Sei_Should_Set_I()
    {
        RunTest(SeiTestCode, SeiTestCycles);

        var registers = (IRegisters)_emulator;
        registers.StatusRegister.ShouldBe(InitialStatus);
    }

    [Theory]
    [MemberData(nameof(DeyData))]
    public void Dey_Should_Dec_Y_And_Set_FlagsNZ(byte[] code, int cycles, byte yRegister, byte statusRegister)
    {
        RunTest(code, cycles);

        YRegisterAndStatusRegisterShouldBe(yRegister, statusRegister);
    }

    [Theory]
    [MemberData(nameof(TxaData))]
    public void Txa_Should_Set_A_To_X_With_Flags(byte[] code, int cycles, byte statusRegister)
    {
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.Accumulator.ShouldBe(registers.XRegister);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    [Theory]
    [MemberData(nameof(TyaData))]
    public void Tya_Should_Set_A_To_Y_With_Flags(byte[] code, int cycles, byte statusRegister)
    {
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.Accumulator.ShouldBe(registers.YRegister);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    [Fact]
    public void Txs_Should_Set_SP_To_X_No_Flags()
    {
        RunTest(TxsTestCode, TxsTestCycles);

        var registers = (IRegisters)_emulator;
        registers.StackPointer.ShouldBe(registers.XRegister);
        registers.StatusRegister.ShouldBe(InitialStatus);
    }

    [Theory]
    [MemberData(nameof(TayData))]
    public void Tay_Should_Set_Y_To_A_With_Flags(byte[] code, int cycles, byte statusRegister)
    {
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.YRegister.ShouldBe(registers.Accumulator);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    [Theory]
    [MemberData(nameof(TaxData))]
    public void Tax_Should_Set_X_To_A_With_Flags(byte[] code, int cycles, byte statusRegister)
    {
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.XRegister.ShouldBe(registers.Accumulator);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    [Fact]
    public void Clv_Should_Clear_V()
    {
        RunTest(ClvTestCode, ClvTestCycles);

        var registers = (IRegisters)_emulator;
        registers.StatusRegister.ShouldBe(InitialStatus);
    }

    [Theory]
    [MemberData(nameof(TsxData))]
    public void Tsx_Should_Set_X_To_SP_With_Flags(byte[] code, int cycles, byte statusRegister)
    {
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.XRegister.ShouldBe(registers.StackPointer);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    [Theory]
    [MemberData(nameof(InyData))]
    public void Iny_Should_Inc_Y_And_Set_FlagsNZ(byte[] code, int cycles, byte yRegister, byte statusRegister)
    {
        RunTest(code, cycles);

        YRegisterAndStatusRegisterShouldBe(yRegister, statusRegister);
    }

    [Theory]
    [MemberData(nameof(DexData))]
    public void Dex_Should_Dec_X_And_Set_FlagsNZ(byte[] code, int cycles, byte xRegister, byte statusRegister)
    {
        RunTest(code, cycles);

        XRegisterAndStatusRegisterShouldBe(xRegister, statusRegister);
    }

    [Fact]
    public void Cld_Should_Clear_D()
    {
        RunTest(CldTestCode, CldTestCycles);

        var registers = (IRegisters)_emulator;
        registers.StatusRegister.ShouldBe(InitialStatus);
    }

    [Theory]
    [MemberData(nameof(InxData))]
    public void Inx_Should_Inc_X_And_Set_FlagsNZ(byte[] code, int cycles, byte xRegister, byte statusRegister)
    {
        RunTest(code, cycles);

        XRegisterAndStatusRegisterShouldBe(xRegister, statusRegister);
    }

    [Fact]
    public void Nop_Should_Do_Nothing()
    {
        RunTest(NopTestCode, NopTestCycles);

        var registers = (IRegisters)_emulator;
        registers.Accumulator.ShouldBe((byte)0);
        registers.XRegister.ShouldBe((byte)0);
        registers.YRegister.ShouldBe((byte)0);
        registers.StackPointer.ShouldBe(InitialStackPointer);
        registers.ProgramCounter.ShouldBe((ushort)(ResetAddress + 1));
        registers.StatusRegister.ShouldBe(InitialStatus);
    }

    [Fact]
    public void Sed_Should_Set_D()
    {
        RunTest(SedTestCode, SedTestCycles);

        var registers = (IRegisters)_emulator;
        registers.StatusRegister.ShouldBe((byte)(InitialStatus | (byte)StatusFlag.DecimalMode));
    }

    #endregion

    #region Accumulator

    [Theory]
    [MemberData(nameof(AslAccData))]
    public void Asl_Acc_Should_Asl_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(RolAccData))]
    public void Rol_Acc_Should_Rol_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(LsrAccData))]
    public void Lsr_Acc_Should_Lsr_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(RorAccData))]
    public void Ror_Acc_Should_Ror_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    #endregion

    #region Number

    [Theory]
    [MemberData(nameof(OraNumData))]
    public void Ora_Num_Should_Ora_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AndNumData))]
    public void And_Num_Should_And_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(EorNumData))]
    public void Eor_Num_Should_Exor_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AdcNumData))]
    public void Adc_Num_Should_Adc_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(BitNumData))]
    public void Bit_Num_Should_Bit_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(LdyNumData))]
    public void Ldy_Num_Should_Ldy_And_Set_NZ(byte[] code, int cycles, byte yRegister, byte statusRegister)
    {
        RunTest(code, cycles);

        YRegisterAndStatusRegisterShouldBe(yRegister, statusRegister);
    }

    [Theory]
    [MemberData(nameof(LdxNumData))]
    public void Ldx_Num_Should_Ldx_And_Set_NZ(byte[] code, int cycles, byte xRegister, byte statusRegister)
    {
        RunTest(code, cycles);

        XRegisterAndStatusRegisterShouldBe(xRegister, statusRegister);
    }

    [Theory]
    [MemberData(nameof(LdaNumData))]
    public void Lda_Num_Should_Lda_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(CpyNumData))]
    public void Cpy_Num_Should_Cmpy_And_Set_Flags(byte[] code, int cycles, byte yRegister, byte statusRegister)
    {
        RunTest(code, cycles);

        YRegisterAndStatusRegisterShouldBe(yRegister, statusRegister);
    }

    [Theory]
    [MemberData(nameof(CmpNumData))]
    public void Cmp_Num_Should_Cmpa_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(CpxNumData))]
    public void Cpx_Num_Should_Cmpx_And_Set_Flags(byte[] code, int cycles, byte xRegister, byte statusRegister)
    {
        RunTest(code, cycles);

        XRegisterAndStatusRegisterShouldBe(xRegister, statusRegister);
    }

    [Theory]
    [MemberData(nameof(SbcNumData))]
    public void Sbc_Num_Should_Sbc_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    #endregion

    #region Absolute

    [Theory]
    [MemberData(nameof(OraAbsData))]
    public void Ora_Abs_Should_Ora_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(OraAbsRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AslAbsData))]
    public void Asl_Abs_Should_Asl_And_Set_Flags(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetRam(AslAbsRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Fact]
    public void Jsr_Should_Jsr()
    {
        RunTest(JsrTestCode, JsrTestCycles);

        var registers = (IRegisters)_emulator;
        _stack[InitialStackPointer].ShouldBe((byte)((ResetAddress + 2) >> 8));
        _stack[InitialStackPointer - 1].ShouldBe((byte)((ResetAddress + 2) & 0xFF));
        registers.StackPointer.ShouldBe((byte)(InitialStackPointer - 2));
        registers.ProgramCounter.ShouldBe((ushort)0xF014);
    }

    [Theory]
    [MemberData(nameof(BitAbsData))]
    public void Bit_Abs_Should_Bit_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(BitAbsRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AndAbsData))]
    public void And_Abs_Should_And_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(AndAbsRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(RolAbsData))]
    public void Rol_Abs_Should_Rol_And_Set_Flags(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetRam(RolAbsRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Fact]
    public void Jmp_Abs_Should_Jmp()
    {
        RunTest(JmpAbsTestCode, JmpAbsTestCycles);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe((ushort)0xF014);
    }

    [Theory]
    [MemberData(nameof(EorAbsData))]
    public void Eor_Abs_Should_Exor_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(EorAbsRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(LsrAbsData))]
    public void Lsr_Abs_Should_Lsr_And_Set_Flags(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetRam(LsrAbsRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AdcAbsData))]
    public void Adc_Abs_Should_Adc_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(AdcAbsRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(RorAbsData))]
    public void Ror_Abs_Should_Ror_And_Set_Flags(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetRam(RorAbsRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Fact]
    public void Sty_Abs_Should_Sty()
    {
        RunTest(StyAbsTestCode, StyAbsTestCycles);

        var registers = (IRegisters)_emulator;
        _ram[0].ShouldBe(registers.YRegister);
    }

    [Fact]
    public void Sta_Abs_Should_Sta()
    {
        RunTest(StaAbsTestCode, StaAbsTestCycles);

        var registers = (IRegisters)_emulator;
        _ram[0].ShouldBe(registers.Accumulator);
    }

    [Fact]
    public void Stx_Abs_Should_Stx()
    {
        RunTest(StxAbsTestCode, StxAbsTestCycles);

        var registers = (IRegisters)_emulator;
        _ram[0].ShouldBe(registers.XRegister);
    }

    [Theory]
    [MemberData(nameof(LdaAbsData))]
    public void Lda_Abs_Should_Lda_With_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(LdAbsTestRam);
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.Accumulator.ShouldBe(accumulator);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    [Theory]
    [MemberData(nameof(LdxAbsData))]
    public void Ldx_Abs_Should_Ldx_With_NZ(byte[] code, int cycles, byte xRegister, byte statusRegister)
    {
        SetRam(LdAbsTestRam);
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.XRegister.ShouldBe(xRegister);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    [Theory]
    [MemberData(nameof(CpyAbsData))]
    public void Cpy_Abs_Should_Cmpy_And_Set_Flags(byte[] code, int cycles, byte yRegister, byte statusRegister)
    {
        SetRam(CpyAbsRam);
        RunTest(code, cycles);

        YRegisterAndStatusRegisterShouldBe(yRegister, statusRegister);
    }

    [Theory]
    [MemberData(nameof(CmpAbsData))]
    public void Cmp_Abs_Should_Cmpa_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(CpaAbsRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(DecAbsData))]
    public void Dec_Abs_Should_Dec_And_Set_FlagsNZ(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetRam(DecAbsRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Theory]
    [MemberData(nameof(CpxAbsData))]
    public void Cpx_Abs_Should_Cmpx_And_Set_Flags(byte[] code, int cycles, byte xRegister, byte statusRegister)
    {
        SetRam(CpxAbsRam);
        RunTest(code, cycles);

        XRegisterAndStatusRegisterShouldBe(xRegister, statusRegister);
    }

    [Theory]
    [MemberData(nameof(SbcAbsData))]
    public void Sbc_Abs_Should_Sbc_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(SbcAbsRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(IncAbsData))]
    public void Inc_Abs_Should_Inc_And_Set_FlagsNZ(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetRam(IncAbsRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    #endregion

    #region Zero Page

    [Theory]
    [MemberData(nameof(OraZerData))]
    public void Ora_Zer_Should_Ora_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetZeroPage(OraZerRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AslZerData))]
    public void Asl_Zer_Should_Asl_And_Set_Flags(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetZeroPage(AslZerRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Theory]
    [MemberData(nameof(BitZerData))]
    public void Bit_Zer_Should_Bit_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetZeroPage(BitZerRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AndZerData))]
    public void And_Zer_Should_And_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetZeroPage(AndZerRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(RolZerData))]
    public void Rol_Zer_Should_Rol_And_Set_Flags(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetZeroPage(RolZerRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Theory]
    [MemberData(nameof(EorZerData))]
    public void Eor_Zer_Should_Exor_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetZeroPage(EorZerRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(LsrZerData))]
    public void Lsr_Zer_Should_Lsr_And_Set_Flags(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetZeroPage(LsrZerRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AdcZerData))]
    public void Adc_Zer_Should_Adc_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetZeroPage(AdcZerRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(RorZerData))]
    public void Ror_Zer_Should_Ror_And_Set_Flags(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetZeroPage(RorZerRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Fact]
    public void Sty_Zer_Should_Sty()
    {
        RunTest(StyZerTestCode, StyZerTestCycles);

        var registers = (IRegisters)_emulator;
        _zeroPage[0].ShouldBe(registers.YRegister);
    }

    [Fact]
    public void Sta_Zer_Should_Sta()
    {
        RunTest(StaZerTestCode, StaZerTestCycles);

        var registers = (IRegisters)_emulator;
        _zeroPage[0].ShouldBe(registers.Accumulator);
    }

    [Fact]
    public void Stx_Zer_Should_Stx()
    {
        RunTest(StxZerTestCode, StxZerTestCycles);

        var registers = (IRegisters)_emulator;
        _zeroPage[0].ShouldBe(registers.XRegister);
    }

    [Theory]
    [MemberData(nameof(LdyZerData))]
    public void Ldy_Zer_Should_Ldy_With_NZ(byte[] code, int cycles, byte yRegister, byte statusRegister)
    {
        SetZeroPage(LdZerTestRam);
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.YRegister.ShouldBe(yRegister);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    [Theory]
    [MemberData(nameof(LdaZerData))]
    public void Lda_Zer_Should_Lda_With_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetZeroPage(LdZerTestRam);
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.Accumulator.ShouldBe(accumulator);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    [Theory]
    [MemberData(nameof(LdxZerData))]
    public void Ldx_Zer_Should_Ldx_With_NZ(byte[] code, int cycles, byte xRegister, byte statusRegister)
    {
        SetZeroPage(LdZerTestRam);
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.XRegister.ShouldBe(xRegister);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    [Theory]
    [MemberData(nameof(CpyZerData))]
    public void Cpy_Zer_Should_Cmpy_And_Set_Flags(byte[] code, int cycles, byte yRegister, byte statusRegister)
    {
        SetZeroPage(CpyZerRam);
        RunTest(code, cycles);

        YRegisterAndStatusRegisterShouldBe(yRegister, statusRegister);
    }

    [Theory]
    [MemberData(nameof(CmpZerData))]
    public void Cmp_Zer_Should_Cmpa_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetZeroPage(CmpZerRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(DecZerData))]
    public void Dec_Zer_Should_Dec_And_Set_FlagsNZ(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetZeroPage(DecZerRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Theory]
    [MemberData(nameof(CpxZerData))]
    public void Cpx_Zer_Should_Cmpx_And_Set_Flags(byte[] code, int cycles, byte xRegister, byte statusRegister)
    {
        SetZeroPage(CpxZerRam);
        RunTest(code, cycles);

        XRegisterAndStatusRegisterShouldBe(xRegister, statusRegister);
    }

    [Theory]
    [MemberData(nameof(SbcZerData))]
    public void Sbc_Zer_Should_Sbc_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetZeroPage(SbcZerRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(IncZerData))]
    public void Inc_Zer_Should_Inc_And_Set_FlagsNZ(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetZeroPage(IncZerRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    #endregion

    #region Relative

    [Theory]
    [MemberData(nameof(BplRelData))]
    public void Bpl_Should_Bpl(byte[] code, int cycles, ushort programCounter)
    {
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe(programCounter);
    }

    [Theory]
    [MemberData(nameof(BmiRelData))]
    public void Bmi_Should_Bmi(byte[] code, int cycles, ushort programCounter)
    {
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe(programCounter);
    }

    [Theory]
    [MemberData(nameof(BvcRelData))]
    public void Bvc_Should_Bvc(byte[] code, int cycles, ushort programCounter)
    {
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe(programCounter);
    }

    [Theory]
    [MemberData(nameof(BvsRelData))]
    public void Bvs_Should_Bvs(byte[] code, int cycles, ushort programCounter)
    {
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe(programCounter);
    }

    [Theory]
    [MemberData(nameof(BccRelData))]
    public void Bcc_Should_Bcc(byte[] code, int cycles, ushort programCounter)
    {
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe(programCounter);
    }

    [Theory]
    [MemberData(nameof(BcsRelData))]
    public void Bcs_Should_Bcs(byte[] code, int cycles, ushort programCounter)
    {
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe(programCounter);
    }

    [Theory]
    [MemberData(nameof(BneRelData))]
    public void Bne_Should_Bne(byte[] code, int cycles, ushort programCounter)
    {
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe(programCounter);
    }

    [Theory]
    [MemberData(nameof(BeqRelData))]
    public void Beq_Should_Beq(byte[] code, int cycles, ushort programCounter)
    {
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe(programCounter);
    }

    #endregion

    #region Absolute Indirect

    [Theory]
    [MemberData(nameof(JmpAbiData))]
    public void Jmp_Abi_Should_Jmp(byte[] code, int cycles, ushort programCounter)
    {
        SetRam(JmpAbiRam);
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe(programCounter);
    }

    #endregion

    #region Absolute Indexed X

    [Theory]
    [MemberData(nameof(OraAbxData))]
    public void Ora_Abx_Should_Ora_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(OraAbxRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AslAbxData))]
    public void Asl_Abx_Should_Asl_And_Set_Flags(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetRam(AslAbxRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AndAbxData))]
    public void And_Abx_Should_And_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(AndAbxRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(RolAbxData))]
    public void Rol_Abx_Should_Rol_And_Set_Flags(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetRam(RolAbxRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Theory]
    [MemberData(nameof(EorAbxData))]
    public void Eor_Abx_Should_Exor_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(EorAbxRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(LsrAbxData))]
    public void Lsr_Abx_Should_Lsr_And_Set_Flags(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetRam(LsrAbxRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AdcAbxData))]
    public void Adc_Abx_Should_Adc_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(AdcAbxRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(RorAbxData))]
    public void Ror_Abx_Should_Ror_And_Set_Flags(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetRam(RorAbxRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Fact]
    public void Sta_Abx_Should_Sta()
    {
        RunTest(StaAbxTestCode, StaAbxTestCycles);

        var registers = (IRegisters)_emulator;
        _ram[2].ShouldBe(registers.Accumulator);
    }

    [Theory]
    [MemberData(nameof(LdyAbxData))]
    public void Ldy_Abx_Should_Ldy_With_NZ(byte[] code, int cycles, byte yRegister, byte statusRegister)
    {
        SetRam(LdAbxTestRam);
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.YRegister.ShouldBe(yRegister);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    [Theory]
    [MemberData(nameof(LdaAbxData))]
    public void Lda_Abx_Should_Lda_With_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(LdAbxTestRam);
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.Accumulator.ShouldBe(accumulator);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    [Theory]
    [MemberData(nameof(CmpAbxData))]
    public void Cmp_Abx_Should_Cmpa_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(CmpAbxRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(DecAbxData))]
    public void Dec_Abx_Should_Dec_And_Set_FlagsNZ(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetRam(DecAbxRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Theory]
    [MemberData(nameof(SbcAbxData))]
    public void Sbc_Abx_Should_Sbc_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(SbcAbxRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(IncAbxData))]
    public void Inc_Abx_Should_Inc_And_Set_FlagsNZ(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetRam(IncAbxRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    #endregion

    #region Absolute Indexed Y

    [Theory]
    [MemberData(nameof(OraAbyData))]
    public void Ora_Aby_Should_Ora_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(OraAbyRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AndAbyData))]
    public void And_Aby_Should_And_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(AndAbyRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(EorAbyData))]
    public void Eor_Aby_Should_Exor_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(EorAbyRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AdcAbyData))]
    public void Adc_Aby_Should_Adc_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(AdcAbyRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Fact]
    public void Sta_Aby_Should_Sta()
    {
        RunTest(StaAbyTestCode, StaAbyTestCycles);

        var registers = (IRegisters)_emulator;
        _ram[2].ShouldBe(registers.Accumulator);
    }

    [Theory]
    [MemberData(nameof(LdaAbyData))]
    public void Lda_Aby_Should_Lda_With_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(LdAbyTestRam);
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.Accumulator.ShouldBe(accumulator);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    [Theory]
    [MemberData(nameof(LdxAbyData))]
    public void Ldx_Aby_Should_Ldx_With_NZ(byte[] code, int cycles, byte xRegister, byte statusRegister)
    {
        SetRam(LdAbyTestRam);
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.XRegister.ShouldBe(xRegister);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    [Theory]
    [MemberData(nameof(CmpAbyData))]
    public void Cmp_Aby_Should_Cmpa_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(CmpAbyRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(SbcAbyData))]
    public void Sbc_Aby_Should_Sbc_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(SbcAbyRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    #endregion

    #region Zero Page Indexed X

    [Theory]
    [MemberData(nameof(OraZpxData))]
    public void Ora_Zpx_Should_Ora_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetZeroPage(OraZpxRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AslZpxData))]
    public void Asl_Zpx_Should_Asl_And_Set_Flags(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetZeroPage(AslZpxRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AndZpxData))]
    public void And_Zpx_Should_And_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetZeroPage(AndZpxRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(RolZpxData))]
    public void Rol_Zpx_Should_Rol_And_Set_Flags(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetZeroPage(RolZpxRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Theory]
    [MemberData(nameof(EorZpxData))]
    public void Eor_Zpx_Should_Exor_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetZeroPage(EorZpxRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(LsrZpxData))]
    public void Lsr_Zpx_Should_Lsr_And_Set_Flags(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetZeroPage(LsrZpxRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AdcZpxData))]
    public void Adc_Zpx_Should_Adc_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetZeroPage(AdcZpxRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(RorZpxData))]
    public void Ror_Zpx_Should_Ror_And_Set_Flags(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetZeroPage(RorZpxRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Fact]
    public void Sty_Zpx_Should_Sta()
    {
        RunTest(StyZpxTestCode, StyZpxTestCycles);

        var registers = (IRegisters)_emulator;
        _zeroPage[2].ShouldBe(registers.YRegister);
    }

    [Fact]
    public void Sta_Zpx_Should_Sta()
    {
        RunTest(StaZpxTestCode, StaZpxTestCycles);

        var registers = (IRegisters)_emulator;
        _zeroPage[2].ShouldBe(registers.Accumulator);
    }

    [Theory]
    [MemberData(nameof(LdyZpxData))]
    public void Ldy_Zpx_Should_Ldy_With_NZ(byte[] code, int cycles, byte yRegister, byte statusRegister)
    {
        SetZeroPage(LdZpxTestRam);
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.YRegister.ShouldBe(yRegister);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    [Theory]
    [MemberData(nameof(LdaZpxData))]
    public void Lda_Zpx_Should_Lda_With_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetZeroPage(LdZpxTestRam);
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.Accumulator.ShouldBe(accumulator);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    [Theory]
    [MemberData(nameof(CmpZpxData))]
    public void Cmp_Zpx_Should_Cmpa_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetZeroPage(CmpZpxRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(DecZpxData))]
    public void Dec_Zpx_Should_Dec_And_Set_FlagsNZ(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetZeroPage(DecZpxRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    [Theory]
    [MemberData(nameof(SbcZpxData))]
    public void Sbc_Zpx_Should_Sbc_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetZeroPage(SbcZpxRam);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(IncZpxData))]
    public void Inc_Zpx_Should_Inc_And_Set_FlagsNZ(byte[] code, int cycles, ushort address, byte value, byte statusRegister)
    {
        SetZeroPage(IncZpxRam);
        RunTest(code, cycles);

        AddressAndStatusRegisterShouldBe(address, value, statusRegister);
    }

    #endregion

    #region Zero Page Indexed Y

    [Fact]
    public void Stx_Zpy_Should_Sta()
    {
        RunTest(StxZpyTestCode, StxZpyTestCycles);

        var registers = (IRegisters)_emulator;
        _zeroPage[2].ShouldBe(registers.XRegister);
    }

    [Theory]
    [MemberData(nameof(LdxZpyData))]
    public void Ldx_Zpy_Should_Ldy_With_NZ(byte[] code, int cycles, byte xRegister, byte statusRegister)
    {
        SetZeroPage(LdZpyTestRam);
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.XRegister.ShouldBe(xRegister);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    #endregion

    #region Zero Page Indexed X Indirect

    [Theory]
    [MemberData(nameof(OraZxiData))]
    public void Ora_Zxi_Should_Ora_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(OraZxiRam);
        SetZeroPage(OraZxiZeroPage);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AndZxiData))]
    public void And_Zxi_Should_And_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(AndZxiRam);
        SetZeroPage(AndZxiZeroPage);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(EorZxiData))]
    public void Eor_Zxi_Should_Exor_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(EorZxiRam);
        SetZeroPage(EorZxiZeroPage);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AdcZxiData))]
    public void Adc_Zxi_Should_Adc_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(AdcZxiRam);
        SetZeroPage(AdcZxiZeroPage);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Fact]
    public void Sta_Zxi_Should_Sta()
    {
        SetZeroPage(StaZxiZeroPage);
        RunTest(StaZxiTestCode, StaZxiTestCycles);

        var registers = (IRegisters)_emulator;
        _ram[0].ShouldBe(registers.Accumulator);
    }

    [Theory]
    [MemberData(nameof(LdaZxiData))]
    public void Lda_Zxi_Should_Lda_With_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(LdZxiTestRam);
        SetZeroPage(LdZxiZeroPage);
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.Accumulator.ShouldBe(accumulator);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    [Theory]
    [MemberData(nameof(CmpZxiData))]
    public void Cmp_Zxi_Should_Cmpa_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(CmpZxiRam);
        SetZeroPage(CmpZxiZeroPage);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(SbcZxiData))]
    public void Sbc_Zxi_Should_Sbc_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(SbcZxiRam);
        SetZeroPage(SbcZxiZeroPage);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    #endregion

    #region Zero Page Indirect Indexed Y

    [Theory]
    [MemberData(nameof(OraZiyData))]
    public void Ora_Ziy_Should_Ora_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(OraZiyRam);
        SetZeroPage(OraZiyZeroPage);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AndZiyData))]
    public void And_Ziy_Should_And_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(AndZiyRam);
        SetZeroPage(AndZiyZeroPage);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(EorZiyData))]
    public void Eor_Ziy_Should_Exor_And_Set_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(EorZiyRam);
        SetZeroPage(EorZiyZeroPage);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(AdcZiyData))]
    public void Adc_Ziy_Should_Adc_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(AdcZiyRam);
        SetZeroPage(AdcZiyZeroPage);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Fact]
    public void Sta_Ziy_Should_Sta()
    {
        SetZeroPage(StaZiyZeroPage);
        RunTest(StaZiyTestCode, StaZiyTestCycles);

        var registers = (IRegisters)_emulator;
        _ram[2].ShouldBe(registers.Accumulator);
    }

    [Theory]
    [MemberData(nameof(LdaZiyData))]
    public void Lda_Ziy_Should_Lda_With_NZ(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(LdZiyTestRam);
        SetZeroPage(LdZiyZeroPage);
        RunTest(code, cycles);

        var registers = (IRegisters)_emulator;
        registers.Accumulator.ShouldBe(accumulator);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    [Theory]
    [MemberData(nameof(CmpZiyData))]
    public void Cmp_Ziy_Should_Cmpa_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(CmpZiyRam);
        SetZeroPage(CmpZiyZeroPage);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    [Theory]
    [MemberData(nameof(SbcZiyData))]
    public void Sbc_Ziy_Should_Sbc_And_Set_Flags(byte[] code, int cycles, byte accumulator, byte statusRegister)
    {
        SetRam(SbcZiyRam);
        SetZeroPage(SbcZiyZeroPage);
        RunTest(code, cycles);

        AccumulatorAndStatusRegisterShouldBe(accumulator, statusRegister);
    }

    #endregion

    #region Control Signals

    [Fact]
    public void Trigger1_Should_Occur_Before_PC_Inc()
    {
        var pc = 0;
        _emulator.Trigger1 += callback;
        RunTest([(byte)OpCodeImplied.NOP], 1);
        pc.ShouldBe(((IRegisters)_emulator).ProgramCounter - 1);

        return;

        void callback()
        {
            pc = ((IRegisters)_emulator).ProgramCounter;
        }
    }

    [Fact]
    public void Trigger2_Should_Occur_After_PC_Inc()
    {
        var pc = 0;
        _emulator.Trigger2 += callback;
        RunTest([(byte)OpCodeImplied.NOP], 1);

        pc.ShouldBe(((IRegisters)_emulator).ProgramCounter);
        return;

        void callback()
        {
            pc = ((IRegisters)_emulator).ProgramCounter;
        }
    }

    [Fact]
    public void Reset_False_Should_Trigger_Reset()
    {
        RunTest([(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeNumber.LDX, 0xFF, (byte)OpCodeNumber.LDY, 0xFF, (byte)OpCodeImplied.PHA, (byte)OpCodeImplied.SED, (byte)OpCodeImplied.NOP], 12);
        _emulator.Reset = false;
        ContinueTest(9);

        var registers = (IRegisters)_emulator;
        registers.Accumulator.ShouldBe((byte)0);
        registers.XRegister.ShouldBe((byte)0);
        registers.YRegister.ShouldBe((byte)0);
        registers.StackPointer.ShouldBe(InitialStackPointer);
        registers.StatusRegister.ShouldBe(InitialStatus);
        registers.ProgramCounter.ShouldBe(ResetAddress);
    }

    [Fact]
    public void Reset_False_Should_Keep_Triggerring_Reset()
    {
        RunTest([(byte)OpCodeImplied.NOP], 1);
        _emulator.Reset = false;
        ContinueTest(17);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe(ResetAddress);
    }

    [Fact]
    public void Reset_True_Should_Allow_Continue()
    {
        RunTest([(byte)OpCodeImplied.NOP], 1);
        _emulator.Reset = false;
        ContinueTest(2);
        _emulator.Reset = true;
        ContinueTest(9);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe((ushort)(ResetAddress + 1));
    }

    [Fact]
    public void NonMaskableInterrupt_False_Should_Trigger_NMI()
    {
        RunTest([(byte)OpCodeImplied.NOP, (byte)OpCodeImplied.SED, (byte)OpCodeImplied.NOP], 3);
        _emulator.NonMaskableInterrupt = false;
        ContinueTest(2);
        _emulator.NonMaskableInterrupt = true;
        ContinueTest(7);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe(NmiAddress);
        registers.StackPointer.ShouldBe((byte)(InitialStackPointer - 3));
        registers.StatusRegister.ShouldBe((byte)(InitialStatus | (byte)StatusFlag.DecimalMode));
        _stack[InitialStackPointer].ShouldBe((byte)((ResetAddress + 2) >> 8));
        _stack[InitialStackPointer - 1].ShouldBe((byte)((ResetAddress + 2) & 0xFF));
        _stack[InitialStackPointer - 2].ShouldBe((byte)(InitialStatus | (byte)StatusFlag.DecimalMode));
    }

    [Fact]
    public void NonMaskableInterrupt_False_Should_Not_Trigger_NMI_Again_If_Still_False()
    {
        RunTest([(byte)OpCodeImplied.NOP, (byte)OpCodeImplied.SED, (byte)OpCodeImplied.NOP, .. Enumerable.Range(1, 509).Select(i => (byte)i), (byte)OpCodeImplied.RTI], 3);
        _emulator.NonMaskableInterrupt = false;
        ContinueTest(17);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe((ushort)(ResetAddress + 3));
        registers.StackPointer.ShouldBe(InitialStackPointer);
        registers.StatusRegister.ShouldBe((byte)(InitialStatus | (byte)StatusFlag.DecimalMode));
    }

    [Fact]
    public void NonMaskableInterrupt_False_Should_Trigger_NMI_Again_After_Return()
    {
        RunTest([(byte)OpCodeImplied.NOP, (byte)OpCodeImplied.SED, (byte)OpCodeImplied.CLI, .. Enumerable.Range(1, 509).Select(i => (byte)i), (byte)OpCodeImplied.RTI], 3);
        _emulator.NonMaskableInterrupt = false;
        ContinueTest(2);
        _emulator.NonMaskableInterrupt = true;
        ContinueTest(14);
        _emulator.NonMaskableInterrupt = false;
        ContinueTest(9);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe(NmiAddress);
        registers.StackPointer.ShouldBe((byte)(InitialStackPointer - 3));
        registers.StatusRegister.ShouldBe((byte)(InitialStatus | (byte)StatusFlag.DecimalMode));
        _stack[InitialStackPointer].ShouldBe((byte)((ResetAddress + 3) >> 8));
        _stack[InitialStackPointer - 1].ShouldBe((byte)((ResetAddress + 3) & 0xFF));
        _stack[InitialStackPointer - 2].ShouldBe((byte)((byte)StatusFlag.Unused | (byte)StatusFlag.DecimalMode));
    }

    // TODO: Interrupt

    [Fact]
    public void Interrupt_False_Should_Trigger_IRQ()
    {
        RunTest([(byte)OpCodeImplied.CLI, (byte)OpCodeImplied.SED, (byte)OpCodeImplied.NOP], 3);
        _emulator.Interrupt = false;
        ContinueTest(2);
        _emulator.Interrupt = true;
        ContinueTest(6);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe(IrqAddress);
        registers.StackPointer.ShouldBe((byte)(InitialStackPointer - 3));
        registers.StatusRegister.ShouldBe((byte)(InitialStatus | (byte)StatusFlag.DecimalMode));
        _stack[InitialStackPointer].ShouldBe((byte)((ResetAddress + 2) >> 8));
        _stack[InitialStackPointer - 1].ShouldBe((byte)((ResetAddress + 2) & 0xFF));
        _stack[InitialStackPointer - 2].ShouldBe((byte)((byte)StatusFlag.Unused | (byte)StatusFlag.DecimalMode));
    }

    [Fact]
    public void Interrupt_False_Should_Trigger_IRQ_Again_If_Still_False()
    {
        RunTest([(byte)OpCodeImplied.CLI, (byte)OpCodeImplied.SED, (byte)OpCodeImplied.NOP, .. Enumerable.Range(1, 253).Select(i => (byte)i), (byte)OpCodeImplied.RTI], 3);
        _emulator.Interrupt = false;
        ContinueTest(21);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe(IrqAddress);
        registers.StackPointer.ShouldBe((byte)(InitialStackPointer - 3));
        registers.StatusRegister.ShouldBe((byte)(InitialStatus | (byte)StatusFlag.DecimalMode));
        _stack[InitialStackPointer].ShouldBe((byte)((ResetAddress + 2) >> 8));
        _stack[InitialStackPointer - 1].ShouldBe((byte)((ResetAddress + 2) & 0xFF));
        _stack[InitialStackPointer - 2].ShouldBe((byte)((byte)StatusFlag.Unused | (byte)StatusFlag.DecimalMode));
    }

    [Fact]
    public void Interrupt_False_Should_Not_Trigger_IRQ_If_Disabled()
    {
        RunTest([(byte)OpCodeImplied.NOP, (byte)OpCodeImplied.SED, (byte)OpCodeImplied.NOP], 3);
        _emulator.Interrupt = false;
        ContinueTest(3);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe((ushort)(ResetAddress + 3));
        registers.StackPointer.ShouldBe(InitialStackPointer);
        registers.StatusRegister.ShouldBe((byte)(InitialStatus | (byte)StatusFlag.DecimalMode));
    }

    [Fact]
    public void Ready_False_Should_Cause_Reset_To_Replay()
    {
        RunTest([(byte)OpCodeImplied.NOP], 1);
        _emulator.Reset = false;
        _emulator.Ready = false;
        ContinueTest(2);
        _emulator.Reset = true;
        ContinueTest(9);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe(ResetAddress);
    }

    [Fact]
    public void Ready_False_Should_Cause_Nmi_To_Replay()
    {
        RunTest([(byte)OpCodeImplied.NOP, (byte)OpCodeImplied.NOP], 1);
        _emulator.NonMaskableInterrupt = false;
        _emulator.Ready = false;
        ContinueTest(2);
        _emulator.NonMaskableInterrupt = true;
        ContinueTest(9);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe(NmiAddress);
    }

    [Fact]
    public void Ready_False_Should_Cause_Irq_To_Replay()
    {
        RunTest([(byte)OpCodeImplied.CLI, (byte)OpCodeImplied.NOP], 1);
        _emulator.Interrupt = false;
        _emulator.Ready = false;
        ContinueTest(2);
        _emulator.Interrupt = true;
        ContinueTest(8);

        var registers = (IRegisters)_emulator;
        registers.ProgramCounter.ShouldBe(IrqAddress);
    }

    [Theory]
    [MemberData(nameof(ReadyData))]
    public void Ready_False_Should_Cause_Read_To_Replay(byte[] code, int initialCycles, int readyCycles, ushort? programCounter, byte? stackPointer, byte? statusRegister, byte? accumulator, byte? ramValue)
    {
        RunTest(code, initialCycles);
        _emulator.Ready = false;
        ContinueTest(readyCycles);

        var registers = (IRegisters)_emulator;
        if (programCounter.HasValue)
        {
            registers.ProgramCounter.ShouldBe(programCounter.Value);
        }
        if (stackPointer.HasValue)
        {
            registers.StackPointer.ShouldBe(stackPointer.Value);
        }
        if (statusRegister.HasValue)
        {
            registers.StatusRegister.ShouldBe(statusRegister.Value);
        }
        if (accumulator.HasValue)
        {
            registers.Accumulator.ShouldBe(accumulator.Value);
        }
        if (ramValue.HasValue)
        {
            _ram[0].ShouldBe(ramValue.Value);
        }
    }

    [Fact]
    public void Synchronise_Should_Occur_Before_OpCode_Load()
    {
        var called = 0;
        _emulator.Synchronise += callback;
        RunTest([(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeNumber.LDX, 0xFF, (byte)OpCodeNumber.LDY, 0xFF], 6);

        called.ShouldBe(3);
        return;

        void callback()
        {
            ++called;
        }
    }

    [Fact]
    public void SetOverflow_Should_Set_V()
    {
        RunTest([(byte)OpCodeImplied.NOP, (byte)OpCodeImplied.NOP], 2);
        _emulator.SetOverflow();
        ContinueTest(2);

        var registers = (IRegisters)_emulator;
        (registers.StatusRegister & (byte)StatusFlag.Overflow).ShouldBe((byte)StatusFlag.Overflow);
    }

    #endregion

    #region Test Data

    private const ushort ResetAddress = 0xF010;
    private const ushort NmiAddress = 0xF210;
    private const ushort IrqAddress = 0xF110;
    private const byte InitialStackPointer = 0xFD;

    private const byte InitialStatus = (byte)StatusFlag.Unused | (byte)StatusFlag.InterruptDisable;
    private const byte InitialStatusWithDecimal = InitialStatus | (byte)StatusFlag.DecimalMode;

    private readonly byte[] _zeroPage = new byte[256];
    private readonly byte[] _stack = new byte[256];
    private readonly byte[] _ram = new byte[512];
    private byte[] _code = [];
    private byte[] _irqCode = [];

#pragma warning disable CA1859
    private readonly IEmulator6502 _emulator;
#pragma warning restore CA1859

    public Emulator6502Tests()
    {
        _emulator = new Emulator6502();
        _emulator.Read += Emulator_Read;
        _emulator.Write += Emulator_Write;
    }

    private byte Emulator_Read(ushort address)
    {
        return address switch
        {
            0xFFFA => NmiAddress & 0xFF,
            0xFFFB => NmiAddress >> 8,
            0xFFFC => ResetAddress & 0xFF,
            0xFFFD => ResetAddress >> 8,
            0xFFFE => IrqAddress & 0xFF,
            0xFFFF => IrqAddress >> 8,
            >= 0 and < 0x100 => _zeroPage[address],
            >= 0x100 and < 0x200 => _stack[address - 0x100],
            >= 0x200 and < 0x400 => _ram[address - 0x200],
            >= ResetAddress when address < (ushort)(ResetAddress + _code.Length) => _code[address - ResetAddress],
            >= IrqAddress when address < (ushort)(IrqAddress + _irqCode.Length) => _irqCode[address - IrqAddress],
            _ => throw new ArgumentException("Bad address")
        };
    }

    private void Emulator_Write(ushort address, byte value)
    {
        if (address >= 0 && address < 0x100)
        {
            _zeroPage[address] = value;
            return;
        }
        if (address >= 0x100 && address < 0x200)
        {
            _stack[address - 0x100] = value;
            return;
        }
        if (address >= 0x200 && address < 0x400)
        {
            _ram[address - 0x200] = value;
        }
    }

    private void RunTest(byte[] code, int cycles, byte[]? irqCode = null)
    {
        _code = code;
        if (irqCode != null)
        {
            _irqCode = irqCode;
        }

        _emulator.PerformCpuCycle();
        ContinueTest(cycles);
    }

    private void ContinueTest(int cycles)
    {
        while (cycles > 0)
        {
            _emulator.PerformCpuCycle();
            --cycles;
        }
    }

    private void SetZeroPage(byte[] zeroPage)
    {
        Array.Copy(zeroPage, _zeroPage, zeroPage.Length);
    }

    private void SetRam(byte[] ram)
    {
        Array.Copy(ram, _ram, ram.Length);
    }

    private void AccumulatorAndStatusRegisterShouldBe(byte accumulator, byte statusRegister)
    {
        var registers = (IRegisters)_emulator;
        registers.Accumulator.ShouldBe(accumulator);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    private void XRegisterAndStatusRegisterShouldBe(byte xRegister, byte statusRegister)
    {
        var registers = (IRegisters)_emulator;
        registers.XRegister.ShouldBe(xRegister);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    private void YRegisterAndStatusRegisterShouldBe(byte yRegister, byte statusRegister)
    {
        var registers = (IRegisters)_emulator;
        registers.YRegister.ShouldBe(yRegister);
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    private void AddressAndStatusRegisterShouldBe(ushort address, byte value, byte statusRegister)
    {
        if (address < 0x100)
        {
            _zeroPage[address].ShouldBe(value);
        }
        else
        {
            _ram[address - 0x200].ShouldBe(value);
        }
        var registers = (IRegisters)_emulator;
        registers.StatusRegister.ShouldBe(statusRegister);
    }

    #endregion

    #region Test Code Implied

    private static readonly byte[] BrkTestCode = [(byte)OpCodeImplied.CLI, (byte)OpCodeImplied.BRK, 0x01];
    private const int BrkTestCycles = 9;

    private static readonly byte[] PhpTestCode = [(byte)OpCodeImplied.PHP];
    private const int PhpTestCycles = 3;

    private static readonly byte[] ClcTestCode = [(byte)OpCodeNumber.LDA, 0x81, (byte)OpCodeAccumulator.ASL, (byte)OpCodeImplied.CLC];
    private const int ClcTestCycles = 6;

    private static readonly byte[] PlpTestCode = [(byte)OpCodeImplied.PHP, (byte)OpCodeImplied.PLP];
    private const int PlpTestCycles = 7;

    private static readonly byte[] SecTestCode = [(byte)OpCodeImplied.SEC];
    private const int SecTestCycles = 2;

    private static readonly byte[] RtiTestCode = [(byte)OpCodeImplied.NOP, (byte)OpCodeImplied.RTI];
    private const int RtiTestCycles = 8;

    private static readonly byte[] PhaTestCode = [(byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeImplied.PHA];
    private const int PhaTestCycles = 5;

    private static readonly byte[] CliTestCode = [(byte)OpCodeImplied.CLI];
    private const int CliTestCycles = 2;

    private static readonly byte[] RtsTestCode = [(byte)OpCodeAbsolute.JSR, 0x14, 0xF0, (byte)OpCodeImplied.NOP, (byte)OpCodeImplied.NOP, (byte)OpCodeImplied.RTS];
    private const int RtsTestCycles = 14;

    public static readonly TheoryData<byte[], int, byte, byte, byte> PlaData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeImplied.PHA, (byte)OpCodeNumber.LDA, 0, (byte)OpCodeImplied.PLA], 11, 1, InitialStackPointer, InitialStatus },
        { [(byte)OpCodeImplied.PHA, (byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeImplied.PLA], 9, 0, InitialStackPointer, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeImplied.PHA, (byte)OpCodeNumber.LDA, 0, (byte)OpCodeImplied.PLA], 11, 0xFF, InitialStackPointer, InitialStatus | (byte)StatusFlag.Negative }
    };

    private static readonly byte[] SeiTestCode = [(byte)OpCodeImplied.CLI, (byte)OpCodeImplied.SEI];
    private const int SeiTestCycles = 4;

    public static readonly TheoryData<byte[], int, byte, byte> DeyData = new()
    {
        { [(byte)OpCodeNumber.LDY, 1, (byte)OpCodeImplied.DEY], 4, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeImplied.DEY], 2, 255, InitialStatus | (byte)StatusFlag.Negative },
    };

    public static readonly TheoryData<byte[], int, byte> TxaData = new()
    {
        { [(byte)OpCodeImplied.TXA], 2, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0xFF, (byte)OpCodeNumber.LDA, 1, (byte)OpCodeImplied.TXA], 6, InitialStatus | (byte)StatusFlag.Negative }
    };

    public static readonly TheoryData<byte[], int, byte> TyaData = new()
    {
        { [(byte)OpCodeImplied.TYA], 2, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0xFF, (byte)OpCodeNumber.LDA, 1, (byte)OpCodeImplied.TYA], 6, InitialStatus | (byte)StatusFlag.Negative }
    };

    private static readonly byte[] TxsTestCode = [(byte)OpCodeNumber.LDX, 0xF0, (byte)OpCodeNumber.LDA, 1, (byte)OpCodeImplied.TXS];
    private const int TxsTestCycles = 6;

    public static readonly TheoryData<byte[], int, byte> TayData = new()
    {
        { [(byte)OpCodeImplied.TAY], 2, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeNumber.LDY, 1, (byte)OpCodeImplied.TAY], 6, InitialStatus | (byte)StatusFlag.Negative }
    };

    public static readonly TheoryData<byte[], int, byte> TaxData = new()
    {
        { [(byte)OpCodeImplied.TAX], 2, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeNumber.LDX, 1, (byte)OpCodeImplied.TAX], 6, InitialStatus | (byte)StatusFlag.Negative }
    };

    private static readonly byte[] ClvTestCode = [(byte)OpCodeNumber.LDA, 0x81, (byte)OpCodeNumber.ADC, 0x81, (byte)OpCodeImplied.CLC, (byte)OpCodeImplied.CLV];
    private const int ClvTestCycles = 8;

    public static readonly TheoryData<byte[], int, byte> TsxData = new()
    {
        { [(byte)OpCodeImplied.PLA, (byte)OpCodeImplied.PLA, (byte)OpCodeImplied.PLA, (byte)OpCodeImplied.TSX], 14, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeImplied.TSX], 2, InitialStatus | (byte)StatusFlag.Negative }
    };

    public static readonly TheoryData<byte[], int, byte, byte> InyData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0xFF, (byte)OpCodeImplied.INY], 4, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x7F, (byte)OpCodeImplied.INY], 4, 0x80, InitialStatus | (byte)StatusFlag.Negative },
    };

    public static readonly TheoryData<byte[], int, byte, byte> DexData = new()
    {
        { [(byte)OpCodeNumber.LDX, 1, (byte)OpCodeImplied.DEX], 4, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeImplied.DEX], 2, 255, InitialStatus | (byte)StatusFlag.Negative },
    };

    private static readonly byte[] CldTestCode = [(byte)OpCodeImplied.SED, (byte)OpCodeImplied.CLD];
    private const int CldTestCycles = 4;

    public static readonly TheoryData<byte[], int, byte, byte> InxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0xFF, (byte)OpCodeImplied.INX], 4, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x7F, (byte)OpCodeImplied.INX], 4, 0x80, InitialStatus | (byte)StatusFlag.Negative },
    };

    private static readonly byte[] NopTestCode = [(byte)OpCodeImplied.NOP];
    private const int NopTestCycles = 2;

    private static readonly byte[] SedTestCode = [(byte)OpCodeImplied.SED];
    private const int SedTestCycles = 2;

    #endregion

    #region Test Code Accumulator

    public static readonly TheoryData<byte[], int, byte, byte> AslAccData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0xC0, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeAccumulator.ASL], 6, 0x80, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x80, (byte)OpCodeAccumulator.ASL], 4, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x40, (byte)OpCodeImplied.SEC, (byte)OpCodeAccumulator.ASL], 6, 0x80, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeAccumulator.ASL], 4, 0x40, InitialStatus }
    };

    public static readonly TheoryData<byte[], int, byte, byte> RolAccData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0xC0, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeAccumulator.ROL], 6, 0x80, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0xC0, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeImplied.SEC, (byte)OpCodeAccumulator.ROL], 8, 0x81, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x80, (byte)OpCodeAccumulator.ROL], 4, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x80, (byte)OpCodeImplied.SEC, (byte)OpCodeAccumulator.ROL], 6, 1, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x40, (byte)OpCodeImplied.SEC, (byte)OpCodeAccumulator.ROL], 6, 0x81, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeAccumulator.ROL], 4, 0x40, InitialStatus }
    };

    public static readonly TheoryData<byte[], int, byte, byte> LsrAccData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0x03, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeAccumulator.LSR], 6, 0x01, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeAccumulator.LSR], 4, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeAccumulator.LSR], 6, 0x01, InitialStatus },
        { [(byte)OpCodeNumber.LDA, 0x04, (byte)OpCodeAccumulator.LSR], 4, 0x02, InitialStatus }
    };

    public static readonly TheoryData<byte[], int, byte, byte> RorAccData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0x03, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeAccumulator.ROR], 6, 0x01, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x03, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeImplied.SEC, (byte)OpCodeAccumulator.ROR], 8, 0x81, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeAccumulator.ROR], 4, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeImplied.SEC, (byte)OpCodeAccumulator.ROR], 6, 0x80, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeAccumulator.ROR], 6, 0x81, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x04, (byte)OpCodeAccumulator.ROR], 4, 0x02, InitialStatus }
    };

    #endregion

    #region Test Code Number

    public static readonly TheoryData<byte[], int, byte, byte> OraNumData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0, (byte)OpCodeNumber.LDX, 1, (byte)OpCodeNumber.ORA, 0], 6, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0x84, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeNumber.ORA, 0x01], 6, 0x85, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x24, (byte)OpCodeNumber.ORA, 0x81], 4, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeNumber.ORA, 0x22], 4, 0x33, InitialStatus }
    };

    public static readonly TheoryData<byte[], int, byte, byte> AndNumData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeNumber.AND, 0x5A], 4, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeNumber.AND, 0], 4, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0x85, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeNumber.AND, 0xF4], 6, 0x84, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x33, (byte)OpCodeNumber.AND, 0x21], 4, 0x21, InitialStatus }
    };

    public static readonly TheoryData<byte[], int, byte, byte> EorNumData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeNumber.EOR, 0xA5], 4, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0x84, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeNumber.EOR, 0x04], 6, 0x80, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x24, (byte)OpCodeNumber.EOR, 0x85], 4, 0xA1, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x33, (byte)OpCodeNumber.EOR, 0x22], 4, 0x11, InitialStatus }
    };

    public static readonly TheoryData<byte[], int, byte, byte> AdcNumData = new()
    {
        { [(byte)OpCodeNumber.ADC, 0], 2, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0xE0, (byte)OpCodeNumber.ADC, 0x20], 4, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x70, (byte)OpCodeNumber.ADC, 0x20], 4, 0x90, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeNumber.ADC, 0x8F], 4, 0x7F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeNumber.ADC, 0x1F], 4, 0x0F, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeNumber.ADC, 0x22], 6, 0x34, InitialStatus },
        { [(byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeNumber.ADC, 0x22], 4, 0x33, InitialStatus },
        { [(byte)OpCodeNumber.LDA, 0x58, (byte)OpCodeImplied.SEC, (byte)OpCodeNumber.ADC, 0x46], 6, 0x9F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },

        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.ADC, 0], 4, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x80, (byte)OpCodeNumber.ADC, 0x20], 6, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x71, (byte)OpCodeNumber.ADC, 0x22], 6, 0x93, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeNumber.ADC, 0x89], 6, 0x79, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeNumber.ADC, 0x19], 6, 0x09, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeNumber.ADC, 0x22], 8, 0x34, InitialStatusWithDecimal },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeNumber.ADC, 0x22], 6, 0x33, InitialStatusWithDecimal },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x58, (byte)OpCodeImplied.SEC, (byte)OpCodeNumber.ADC, 0x46], 8, 0x05, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x81, (byte)OpCodeNumber.ADC, 0x92], 6, 0x73, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry }
    };

    public static readonly TheoryData<byte[], int, byte, byte> BitNumData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0xE5, (byte)OpCodeNumber.BIT, 0x5A], 5, 0xE5, InitialStatus | (byte)StatusFlag.Overflow },
        { [(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeNumber.BIT, 0], 5, 0xFF, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0, (byte)OpCodeNumber.BIT, 0xFF], 5, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0x85, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeNumber.BIT, 0xF4], 7, 0x85, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x33, (byte)OpCodeNumber.BIT, 0x21], 5, 0x33, InitialStatus }
    };

    public static readonly TheoryData<byte[], int, byte, byte> LdyNumData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0], 2, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x92], 2, 0x92, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x12], 2, 0x12, InitialStatus }
    };

    public static readonly TheoryData<byte[], int, byte, byte> LdxNumData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0], 2, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x92], 2, 0x92, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x12], 2, 0x12, InitialStatus }
    };

    public static readonly TheoryData<byte[], int, byte, byte> LdaNumData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0], 2, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0x92], 2, 0x92, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x12], 2, 0x12, InitialStatus }
    };

    public static readonly TheoryData<byte[], int, byte, byte> CpyNumData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0x12, (byte)OpCodeNumber.CPY, 0x12], 4, 0x12, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x12, (byte)OpCodeNumber.CPY, 0x02], 4, 0x12, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x01, (byte)OpCodeNumber.CPY, 0x02], 4, 0x01, InitialStatus | (byte)StatusFlag.Negative }
    };

    public static readonly TheoryData<byte[], int, byte, byte> CmpNumData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeNumber.CMP, 0x12], 4, 0x12, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeNumber.CMP, 0x02], 4, 0x12, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeNumber.CMP, 0x02], 4, 0x01, InitialStatus | (byte)StatusFlag.Negative },

        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeNumber.CMP, 0x12], 6, 0x12, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeNumber.CMP, 0x02], 6, 0x12, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeNumber.CMP, 0x02], 6, 0x01, InitialStatusWithDecimal | (byte)StatusFlag.Negative }
    };

    public static readonly TheoryData<byte[], int, byte, byte> CpxNumData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x12, (byte)OpCodeNumber.CPX, 0x12], 4, 0x12, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x12, (byte)OpCodeNumber.CPX, 0x02], 4, 0x12, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x01, (byte)OpCodeNumber.CPX, 0x02], 4, 0x01, InitialStatus | (byte)StatusFlag.Negative }
    };

    public static readonly TheoryData<byte[], int, byte, byte> SbcNumData = new()
    {
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeNumber.SBC, 0], 4, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeNumber.SBC, 0x1F], 4, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeNumber.SBC, 0x90], 4, 0x8F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeImplied.SEC, (byte)OpCodeNumber.SBC, 0x8F], 6, 0x61, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeNumber.SBC, 0x3F], 4, 0x50, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeNumber.SBC, 0x12], 6, 0xFF, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeNumber.SBC, 0x12], 4, 0xFE, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x46, (byte)OpCodeImplied.SEC, (byte)OpCodeNumber.SBC, 0x12], 6, 0x34, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeNumber.SBC, 0xFF], 4, 0x01, InitialStatus },
        { [(byte)OpCodeNumber.SBC, 0xFF], 2, 0, InitialStatus | (byte)StatusFlag.Zero },

        { [(byte)OpCodeImplied.SED, (byte)OpCodeImplied.SEC, (byte)OpCodeNumber.SBC, 0], 6, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeNumber.SBC, 0x19], 6, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeNumber.SBC, 0x90], 6, 0x29, InitialStatusWithDecimal },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeImplied.SEC, (byte)OpCodeNumber.SBC, 0x29], 8, 0x61, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeNumber.SBC, 0x39], 6, 0x50, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeNumber.SBC, 0x12], 8, 0x99, InitialStatusWithDecimal | (byte)StatusFlag.Negative },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeNumber.SBC, 0x12], 6, 0x98, InitialStatusWithDecimal | (byte)StatusFlag.Negative },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x32, (byte)OpCodeNumber.SBC, 0x02], 6, 0x29, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeImplied.SEC, (byte)OpCodeNumber.SBC, 0x21], 8, 0x91, InitialStatusWithDecimal | (byte)StatusFlag.Negative }
    };

    #endregion

    #region Test Code Absolute

    private static readonly byte[] OraAbsRam = [0, 1, 0x81, 0x22];

    public static readonly TheoryData<byte[], int, byte, byte> OraAbsData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0, (byte)OpCodeNumber.LDX, 1, (byte)OpCodeAbsolute.ORA, 0, 2], 8, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0x84, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeAbsolute.ORA, 1, 2], 8, 0x85, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x24, (byte)OpCodeAbsolute.ORA, 2, 2], 6, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeAbsolute.ORA, 3, 2], 6, 0x33, InitialStatus }
    };

    private static readonly byte[] AslAbsRam = [0xC0, 0x80, 0x40, 0x20];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> AslAbsData = new()
    {
        { [(byte)OpCodeAbsolute.ASL, 0, 2], 6, 0x200, 0x80, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeAbsolute.ASL, 1, 2], 6, 0x201, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.ASL, 2, 2], 8, 0x202, 0x80, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeAbsolute.ASL, 3, 2], 6, 0x203, 0x40, InitialStatus }
    };

    private static readonly byte[] JsrTestCode = [(byte)OpCodeAbsolute.JSR, 0x14, 0xF0];
    private const int JsrTestCycles = 6;

    private static readonly byte[] BitAbsRam = [0x5A, 0, 0xFF, 0xF4, 0x21];

    public static readonly TheoryData<byte[], int, byte, byte> BitAbsData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0xE5, (byte)OpCodeAbsolute.BIT, 0, 2], 6, 0xE5, InitialStatus | (byte)StatusFlag.Overflow },
        { [(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeAbsolute.BIT, 1, 2], 6, 0xFF, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0, (byte)OpCodeAbsolute.BIT, 2, 2], 6, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0x85, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeAbsolute.BIT, 3, 2], 8, 0x85, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x33, (byte)OpCodeAbsolute.BIT, 4, 2], 6, 0x33, InitialStatus }
    };

    private static readonly byte[] AndAbsRam = [0x5A, 0, 0xF4, 0x21];

    public static readonly TheoryData<byte[], int, byte, byte> AndAbsData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeAbsolute.AND, 0, 2], 6, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeAbsolute.AND, 1, 2], 6, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0x85, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeAbsolute.AND, 2, 2], 8, 0x84, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x33, (byte)OpCodeAbsolute.AND, 3, 2], 6, 0x21, InitialStatus }
    };

    private static readonly byte[] RolAbsRam = [0xC0, 0xC0, 0x80, 0x80, 0x40, 0x20];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> RolAbsData = new()
    {
        { [(byte)OpCodeAbsolute.ROL, 0, 2], 6, 0x200, 0x80, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.ROL, 1, 2], 8, 0x201, 0x81, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeAbsolute.ROL, 2, 2], 6, 0x202, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.ROL, 3, 2], 8, 0x203, 1, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.ROL, 4, 2], 8, 0x204, 0x81, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeAbsolute.ROL, 5, 2], 6, 0x205, 0x40, InitialStatus }
    };

    private static readonly byte[] JmpAbsTestCode = [(byte)OpCodeAbsolute.JMP, 0x14, 0xF0];
    private const int JmpAbsTestCycles = 3;

    private static readonly byte[] EorAbsRam = [0xA5, 0x04, 0x85, 0x22];

    public static readonly TheoryData<byte[], int, byte, byte> EorAbsData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeAbsolute.EOR, 0, 2], 6, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0x84, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeAbsolute.EOR, 1, 2], 8, 0x80, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x24, (byte)OpCodeAbsolute.EOR, 2, 2], 6, 0xA1, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x33, (byte)OpCodeAbsolute.EOR, 3, 2], 6, 0x11, InitialStatus }
    };

    private static readonly byte[] LsrAbsRam = [0x03, 0x01, 0x02, 0x04];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> LsrAbsData = new()
    {
        { [(byte)OpCodeAbsolute.LSR, 0, 2], 6, 0x200, 0x01, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeAbsolute.LSR, 1, 2], 6, 0x201, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.LSR, 2, 2], 8, 0x202, 0x01, InitialStatus },
        { [(byte)OpCodeAbsolute.LSR, 3, 2], 6, 0x203, 0x02, InitialStatus }
    };

    private static readonly byte[] AdcAbsRam = [0, 0x20, 0x20, 0x8F, 0x1F, 0x22, 0x22, 0x46, 0, 0x20, 0x22, 0x89, 0x19, 0x22, 0x22, 0x46, 0x92];

    public static readonly TheoryData<byte[], int, byte, byte> AdcAbsData = new()
    {
        { [(byte)OpCodeAbsolute.ADC, 0, 2], 4, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0xE0, (byte)OpCodeAbsolute.ADC, 1, 2], 6, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x70, (byte)OpCodeAbsolute.ADC, 2, 2], 6, 0x90, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeAbsolute.ADC, 3, 2], 6, 0x7F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeAbsolute.ADC, 4, 2], 6, 0x0F, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.ADC, 5, 2], 8, 0x34, InitialStatus },
        { [(byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeAbsolute.ADC, 6, 2], 6, 0x33, InitialStatus },
        { [(byte)OpCodeNumber.LDA, 0x58, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.ADC, 7, 2], 8, 0x9F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },

        { [(byte)OpCodeImplied.SED, (byte)OpCodeAbsolute.ADC, 8, 2], 6, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x80, (byte)OpCodeAbsolute.ADC, 9, 2], 8, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x71, (byte)OpCodeAbsolute.ADC, 0x0A, 2], 8, 0x93, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeAbsolute.ADC, 0x0B, 2], 8, 0x79, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeAbsolute.ADC, 0x0C, 2], 8, 0x09, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.ADC, 0x0D, 2], 10, 0x34, InitialStatusWithDecimal },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeAbsolute.ADC, 0x0E, 2], 8, 0x33, InitialStatusWithDecimal },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x58, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.ADC, 0x0F, 2], 10, 0x05, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x81, (byte)OpCodeAbsolute.ADC, 0x10, 2], 8, 0x73, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry }
    };

    private static readonly byte[] RorAbsRam = [0x03, 0x03, 0x01, 0x01, 0x02, 0x04];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> RorAbsData = new()
    {
        { [(byte)OpCodeAbsolute.ROR, 0, 2], 6, 0x200, 0x01, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.ROR, 1, 2], 8, 0x201, 0x81, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeAbsolute.ROR, 2, 2], 6, 0x202, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.ROR, 3, 2], 8, 0x203, 0x80, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.ROR, 4, 2], 8, 0x204, 0x81, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeAbsolute.ROR, 5, 2], 6, 0x205, 0x02, InitialStatus }
    };

    private static readonly byte[] StyAbsTestCode = [(byte)OpCodeNumber.LDY, 0xA5, (byte)OpCodeAbsolute.STY, 0, 2];
    private const int StyAbsTestCycles = 6;

    private static readonly byte[] StaAbsTestCode = [(byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeAbsolute.STA, 0, 2];
    private const int StaAbsTestCycles = 6;

    private static readonly byte[] StxAbsTestCode = [(byte)OpCodeNumber.LDX, 0xA5, (byte)OpCodeAbsolute.STX, 0, 2];
    private const int StxAbsTestCycles = 6;

    private static readonly byte[] LdAbsTestRam = [0xA5, 0, 0x3A];

    public static readonly TheoryData<byte[], int, byte, byte> LdyAbsData = new()
    {
        { [(byte)OpCodeAbsolute.LDY, 0, 2], 4, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeAbsolute.LDY, 1, 2], 4, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeAbsolute.LDY, 2, 2], 4, 0x3A, InitialStatus }
    };

    public static readonly TheoryData<byte[], int, byte, byte> LdaAbsData = new()
    {
        { [(byte)OpCodeAbsolute.LDA, 0, 2], 4, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeAbsolute.LDA, 1, 2], 4, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeAbsolute.LDA, 2, 2], 4, 0x3A, InitialStatus }
    };

    public static readonly TheoryData<byte[], int, byte, byte> LdxAbsData = new()
    {
        { [(byte)OpCodeAbsolute.LDX, 0, 2], 4, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeAbsolute.LDX, 1, 2], 4, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeAbsolute.LDX, 2, 2], 4, 0x3A, InitialStatus }
    };

    private static readonly byte[] CpyAbsRam = [0x12, 0x02, 0x02];

    public static readonly TheoryData<byte[], int, byte, byte> CpyAbsData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0x12, (byte)OpCodeAbsolute.CPY, 0, 2], 6, 0x12, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x12, (byte)OpCodeAbsolute.CPY, 1, 2], 6, 0x12, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x01, (byte)OpCodeAbsolute.CPY, 2, 2], 6, 0x01, InitialStatus | (byte)StatusFlag.Negative }
    };

    private static readonly byte[] CpaAbsRam = [0x12, 0x02, 0x02, 0x12, 0x02, 0x02];

    public static readonly TheoryData<byte[], int, byte, byte> CmpAbsData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeAbsolute.CMP, 0, 2], 6, 0x12, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeAbsolute.CMP, 1, 2], 6, 0x12, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeAbsolute.CMP, 2, 2], 6, 0x01, InitialStatus | (byte)StatusFlag.Negative },

        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeAbsolute.CMP, 3, 2], 8, 0x12, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeAbsolute.CMP, 4, 2], 8, 0x12, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeAbsolute.CMP, 5, 2], 8, 0x01, InitialStatusWithDecimal | (byte)StatusFlag.Negative }
    };

    public static readonly byte[] DecAbsRam = [1, 0];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> DecAbsData = new()
    {
        { [(byte)OpCodeAbsolute.DEC, 0, 2], 6, 0x200, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeAbsolute.DEC, 1, 2], 6, 0x201, 255, InitialStatus | (byte)StatusFlag.Negative },
    };

    private static readonly byte[] CpxAbsRam = [0x12, 0x02, 0x02];

    public static readonly TheoryData<byte[], int, byte, byte> CpxAbsData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x12, (byte)OpCodeAbsolute.CPX, 0, 2], 6, 0x12, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x12, (byte)OpCodeAbsolute.CPX, 1, 2], 6, 0x12, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x01, (byte)OpCodeAbsolute.CPX, 2, 2], 6, 0x01, InitialStatus | (byte)StatusFlag.Negative }
    };

    private static readonly byte[] SbcAbsRam = [0, 0x1F, 0x90, 0x8F, 0x3F, 0x12, 0x12, 0x12, 0xFF, 0xFF, 0, 0x19, 0x90, 0x29, 0x39, 0x12, 0x12, 0x02, 0x21];

    public static readonly TheoryData<byte[], int, byte, byte> SbcAbsData = new()
    {
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.SBC, 0, 2], 6, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeAbsolute.SBC, 1, 2], 6, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeAbsolute.SBC, 2, 2], 6, 0x8F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.SBC, 3, 2], 8, 0x61, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeAbsolute.SBC, 4, 2], 6, 0x50, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.SBC, 5, 2], 8, 0xFF, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeAbsolute.SBC, 6, 2], 6, 0xFE, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x46, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.SBC, 7, 2], 8, 0x34, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.SBC, 8, 2], 6, 0x01, InitialStatus },
        { [(byte)OpCodeAbsolute.SBC, 9, 2], 4, 0, InitialStatus | (byte)StatusFlag.Zero },

        { [(byte)OpCodeImplied.SED, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.SBC, 0x0A, 2], 8, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeAbsolute.SBC, 0x0B, 2], 8, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeAbsolute.SBC, 0x0C, 2], 8, 0x29, InitialStatusWithDecimal },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.SBC, 0x0D, 2], 10, 0x61, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeAbsolute.SBC, 0x0E, 2], 8, 0x50, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.SBC, 0x0F, 2], 10, 0x99, InitialStatusWithDecimal | (byte)StatusFlag.Negative },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeAbsolute.SBC, 0x10, 2], 8, 0x98, InitialStatusWithDecimal | (byte)StatusFlag.Negative },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x32, (byte)OpCodeAbsolute.SBC, 0x11, 2], 8, 0x29, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsolute.SBC, 0x12, 2], 10, 0x91, InitialStatusWithDecimal | (byte)StatusFlag.Negative }
    };

    private static readonly byte[] IncAbsRam = [0xFF, 0x7F];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> IncAbsData = new()
    {
        { [(byte)OpCodeAbsolute.INC, 0, 2], 6, 0x200, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeAbsolute.INC, 1, 2], 6, 0x201, 0x80, InitialStatus | (byte)StatusFlag.Negative },
    };

    #endregion

    #region Test Code Zero Page

    private static readonly byte[] OraZerRam = [0, 1, 0x81, 0x22];

    public static readonly TheoryData<byte[], int, byte, byte> OraZerData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0, (byte)OpCodeNumber.LDX, 1, (byte)OpCodeZeroPage.ORA, 0], 7, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0x84, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeZeroPage.ORA, 1], 7, 0x85, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x24, (byte)OpCodeZeroPage.ORA, 2], 5, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPage.ORA, 3], 5, 0x33, InitialStatus }
    };

    private static readonly byte[] AslZerRam = [0xC0, 0x80, 0x40, 0x20];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> AslZerData = new()
    {
        { [(byte)OpCodeZeroPage.ASL, 0], 5, 0, 0x80, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeZeroPage.ASL, 1], 5, 1, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.ASL, 2], 7, 2, 0x80, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeZeroPage.ASL, 3], 5, 3, 0x40, InitialStatus }
    };

    private static readonly byte[] BitZerRam = [0x5A, 0, 0xFF, 0xF4, 0x21];

    public static readonly TheoryData<byte[], int, byte, byte> BitZerData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0xE5, (byte)OpCodeZeroPage.BIT, 0], 5, 0xE5, InitialStatus | (byte)StatusFlag.Overflow },
        { [(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeZeroPage.BIT, 1], 5, 0xFF, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0, (byte)OpCodeZeroPage.BIT, 2], 5, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0x85, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeZeroPage.BIT, 3], 7, 0x85, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x33, (byte)OpCodeZeroPage.BIT, 4], 5, 0x33, InitialStatus }
    };

    private static readonly byte[] AndZerRam = [0x5A, 0, 0xF4, 0x21];

    public static readonly TheoryData<byte[], int, byte, byte> AndZerData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeZeroPage.AND, 0], 5, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeZeroPage.AND, 1], 5, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0x85, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeZeroPage.AND, 2], 7, 0x84, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x33, (byte)OpCodeZeroPage.AND, 3], 5, 0x21, InitialStatus }
    };

    private static readonly byte[] RolZerRam = [0xC0, 0xC0, 0x80, 0x80, 0x40, 0x20];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> RolZerData = new()
    {
        { [(byte)OpCodeZeroPage.ROL, 0], 5, 0, 0x80, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.ROL, 1], 7, 1, 0x81, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeZeroPage.ROL, 2], 5, 2, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.ROL, 3], 7, 3, 1, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.ROL, 4], 7, 4, 0x81, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeZeroPage.ROL, 5], 5, 5, 0x40, InitialStatus }
    };

    private static readonly byte[] EorZerRam = [0xA5, 0x04, 0x85, 0x22];

    public static readonly TheoryData<byte[], int, byte, byte> EorZerData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeZeroPage.EOR, 0], 5, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0x84, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeZeroPage.EOR, 1], 7, 0x80, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x24, (byte)OpCodeZeroPage.EOR, 2], 5, 0xA1, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x33, (byte)OpCodeZeroPage.EOR, 3], 5, 0x11, InitialStatus }
    };

    private static readonly byte[] LsrZerRam = [0x03, 0x01, 0x02, 0x04];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> LsrZerData = new()
    {
        { [(byte)OpCodeZeroPage.LSR, 0], 5, 0, 0x01, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeZeroPage.LSR, 1], 5, 1, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.LSR, 2], 7, 2, 0x01, InitialStatus },
        { [(byte)OpCodeZeroPage.LSR, 3], 5, 3, 0x02, InitialStatus }
    };

    private static readonly byte[] AdcZerRam = [0, 0x20, 0x20, 0x8F, 0x1F, 0x22, 0x22, 0x46, 0, 0x20, 0x22, 0x89, 0x19, 0x22, 0x22, 0x46, 0x92];

    public static readonly TheoryData<byte[], int, byte, byte> AdcZerData = new()
    {
        { [(byte)OpCodeZeroPage.ADC, 0], 3, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDA, 0xE0, (byte)OpCodeZeroPage.ADC, 1], 5, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x70, (byte)OpCodeZeroPage.ADC, 2], 5, 0x90, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeZeroPage.ADC, 3], 5, 0x7F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeZeroPage.ADC, 4], 5, 0x0F, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.ADC, 5], 7, 0x34, InitialStatus },
        { [(byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPage.ADC, 6], 5, 0x33, InitialStatus },
        { [(byte)OpCodeNumber.LDA, 0x58, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.ADC, 7], 7, 0x9F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },

        { [(byte)OpCodeImplied.SED, (byte)OpCodeZeroPage.ADC, 8], 5, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x80, (byte)OpCodeZeroPage.ADC, 9], 7, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x71, (byte)OpCodeZeroPage.ADC, 0x0A], 7, 0x93, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeZeroPage.ADC, 0x0B], 7, 0x79, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeZeroPage.ADC, 0x0C], 7, 0x09, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.ADC, 0x0D], 9, 0x34, InitialStatusWithDecimal },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPage.ADC, 0x0E], 7, 0x33, InitialStatusWithDecimal },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x58, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.ADC, 0x0F], 9, 0x05, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x81, (byte)OpCodeZeroPage.ADC, 0x10], 7, 0x73, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry }
    };

    private static readonly byte[] RorZerRam = [0x03, 0x03, 0x01, 0x01, 0x02, 0x04];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> RorZerData = new()
    {
        { [(byte)OpCodeZeroPage.ROR, 0], 5, 0, 0x01, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.ROR, 1], 7, 1, 0x81, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeZeroPage.ROR, 2], 5, 2, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.ROR, 3], 7, 3, 0x80, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.ROR, 4], 7, 4, 0x81, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeZeroPage.ROR, 5], 5, 5, 0x02, InitialStatus }
    };

    private static readonly byte[] StyZerTestCode = [(byte)OpCodeNumber.LDY, 0xA5, (byte)OpCodeZeroPage.STY, 0];
    private const int StyZerTestCycles = 5;

    private static readonly byte[] StaZerTestCode = [(byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeZeroPage.STA, 0];
    private const int StaZerTestCycles = 5;

    private static readonly byte[] StxZerTestCode = [(byte)OpCodeNumber.LDX, 0xA5, (byte)OpCodeZeroPage.STX, 0];
    private const int StxZerTestCycles = 5;

    private static readonly byte[] LdZerTestRam = [0xA5, 0, 0x3A];

    public static readonly TheoryData<byte[], int, byte, byte> LdyZerData = new()
    {
        { [(byte)OpCodeZeroPage.LDY, 0], 3, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeZeroPage.LDY, 1], 3, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeZeroPage.LDY, 2], 3, 0x3A, InitialStatus }
    };

    public static readonly TheoryData<byte[], int, byte, byte> LdaZerData = new()
    {
        { [(byte)OpCodeZeroPage.LDA, 0], 3, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeZeroPage.LDA, 1], 3, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeZeroPage.LDA, 2], 3, 0x3A, InitialStatus }
    };

    public static readonly TheoryData<byte[], int, byte, byte> LdxZerData = new()
    {
        { [(byte)OpCodeZeroPage.LDX, 0], 3, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeZeroPage.LDX, 1], 3, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeZeroPage.LDX, 2], 3, 0x3A, InitialStatus }
    };

    private static readonly byte[] CpyZerRam = [0x12, 0x02, 0x02];

    public static readonly TheoryData<byte[], int, byte, byte> CpyZerData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0x12, (byte)OpCodeZeroPage.CPY, 0], 5, 0x12, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x12, (byte)OpCodeZeroPage.CPY, 1], 5, 0x12, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x01, (byte)OpCodeZeroPage.CPY, 2], 5, 0x01, InitialStatus | (byte)StatusFlag.Negative }
    };

    private static readonly byte[] CmpZerRam = [0x12, 0x02, 0x02, 0x12, 0x02, 0x02];

    public static readonly TheoryData<byte[], int, byte, byte> CmpZerData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeZeroPage.CMP, 0], 5, 0x12, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeZeroPage.CMP, 1], 5, 0x12, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeZeroPage.CMP, 2], 5, 0x01, InitialStatus | (byte)StatusFlag.Negative },

        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeZeroPage.CMP, 3], 7, 0x12, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeZeroPage.CMP, 4], 7, 0x12, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeZeroPage.CMP, 5], 7, 0x01, InitialStatusWithDecimal | (byte)StatusFlag.Negative }
    };

    public static readonly byte[] DecZerRam = [1, 0];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> DecZerData = new()
    {
        { [(byte)OpCodeZeroPage.DEC, 0], 5, 0, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeZeroPage.DEC, 1], 5, 1, 255, InitialStatus | (byte)StatusFlag.Negative },
    };

    private static readonly byte[] CpxZerRam = [0x12, 0x02, 0x02];

    public static readonly TheoryData<byte[], int, byte, byte> CpxZerData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x12, (byte)OpCodeZeroPage.CPX, 0], 5, 0x12, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x12, (byte)OpCodeZeroPage.CPX, 1], 5, 0x12, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x01, (byte)OpCodeZeroPage.CPX, 2], 5, 0x01, InitialStatus | (byte)StatusFlag.Negative }
    };

    private static readonly byte[] SbcZerRam = [0, 0x1F, 0x90, 0x8F, 0x3F, 0x12, 0x12, 0x12, 0xFF, 0xFF, 0, 0x19, 0x90, 0x29, 0x39, 0x12, 0x12, 0x02, 0x21];

    public static readonly TheoryData<byte[], int, byte, byte> SbcZerData = new()
    {
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.SBC, 0], 5, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeZeroPage.SBC, 1], 5, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeZeroPage.SBC, 2], 5, 0x8F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.SBC, 3], 7, 0x61, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeZeroPage.SBC, 4], 5, 0x50, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.SBC, 5], 7, 0xFF, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPage.SBC, 6], 5, 0xFE, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDA, 0x46, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.SBC, 7], 7, 0x34, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.SBC, 8], 5, 0x01, InitialStatus },
        { [(byte)OpCodeZeroPage.SBC, 9], 3, 0, InitialStatus | (byte)StatusFlag.Zero },

        { [(byte)OpCodeImplied.SED, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.SBC, 0x0A], 7, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeZeroPage.SBC, 0x0B], 7, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeZeroPage.SBC, 0x0C], 7, 0x29, InitialStatusWithDecimal },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.SBC, 0x0D], 9, 0x61, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeZeroPage.SBC, 0x0E], 7, 0x50, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.SBC, 0x0F], 9, 0x99, InitialStatusWithDecimal | (byte)StatusFlag.Negative },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPage.SBC, 0x10], 7, 0x98, InitialStatusWithDecimal | (byte)StatusFlag.Negative },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x32, (byte)OpCodeZeroPage.SBC, 0x11], 7, 0x29, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPage.SBC, 0x12], 9, 0x91, InitialStatusWithDecimal | (byte)StatusFlag.Negative }
    };

    private static readonly byte[] IncZerRam = [0xFF, 0x7F];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> IncZerData = new()
    {
        { [(byte)OpCodeZeroPage.INC, 0], 5, 0, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeZeroPage.INC, 1], 5, 1, 0x80, InitialStatus | (byte)StatusFlag.Negative },
    };

    #endregion

    #region Test Code Relative

    public static readonly TheoryData<byte[], int, ushort> BplRelData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeRelative.BPL, 0x20], 4, ResetAddress + 4 },
        { [(byte)OpCodeRelative.BPL, 0x20], 3, ResetAddress + 34 },
        { [(byte)OpCodeRelative.BPL, 0xE0], 4, ResetAddress - 30 }
    };

    public static readonly TheoryData<byte[], int, ushort> BmiRelData = new()
    {
        { [(byte)OpCodeRelative.BMI, 0x20], 2, ResetAddress + 2 },
        { [(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeRelative.BMI, 0x20], 5, ResetAddress + 36 },
        { [(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeRelative.BMI, 0xE0], 6, ResetAddress - 28 }
    };

    public static readonly TheoryData<byte[], int, ushort> BvcRelData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0x7F, (byte)OpCodeNumber.ADC, 0x7F, (byte)OpCodeRelative.BVC, 0x20], 6, ResetAddress + 6 },
        { [(byte)OpCodeRelative.BVC, 0x20], 3, ResetAddress + 34 },
        { [(byte)OpCodeRelative.BVC, 0xE0], 4, ResetAddress - 30 }
    };

    public static readonly TheoryData<byte[], int, ushort> BvsRelData = new()
    {
        { [(byte)OpCodeRelative.BVS, 0x20], 2, ResetAddress + 2 },
        { [(byte)OpCodeNumber.LDA, 0x7F, (byte)OpCodeNumber.ADC, 0x7F, (byte)OpCodeRelative.BVS, 0x20], 7, ResetAddress + 38 },
        { [(byte)OpCodeNumber.LDA, 0x7F, (byte)OpCodeNumber.ADC, 0x7F, (byte)OpCodeRelative.BVS, 0xE0], 8, ResetAddress - 26 }
    };

    public static readonly TheoryData<byte[], int, ushort> BccRelData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeAccumulator.ASL, (byte)OpCodeRelative.BCC, 0x20], 6, ResetAddress + 5 },
        { [(byte)OpCodeRelative.BCC, 0x20], 3, ResetAddress + 34 },
        { [(byte)OpCodeRelative.BCC, 0xE0], 4, ResetAddress - 30 }
    };

    public static readonly TheoryData<byte[], int, ushort> BcsRelData = new()
    {
        { [(byte)OpCodeRelative.BCS, 0x20], 2, ResetAddress + 2 },
        { [(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeAccumulator.ASL, (byte)OpCodeRelative.BCS, 0x20], 7, ResetAddress + 37 },
        { [(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeAccumulator.ASL, (byte)OpCodeRelative.BCS, 0xE0], 8, ResetAddress - 27 }
    };

    public static readonly TheoryData<byte[], int, ushort> BneRelData = new()
    {
        { [(byte)OpCodeRelative.BNE, 0x20], 2, ResetAddress + 2 },
        { [(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeRelative.BNE, 0x20], 5, ResetAddress + 36 },
        { [(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeRelative.BNE, 0xE0], 6, ResetAddress - 28 }
    };

    public static readonly TheoryData<byte[], int, ushort> BeqRelData = new()
    {
        { [(byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeRelative.BEQ, 0x20], 4, ResetAddress + 4 },
        { [(byte)OpCodeNumber.LDA, 0, (byte)OpCodeRelative.BEQ, 0x20], 5, ResetAddress + 36 },
        { [(byte)OpCodeNumber.LDA, 0, (byte)OpCodeRelative.BEQ, 0xE0], 6, ResetAddress - 28 }
    };

    #endregion

    #region Test Code Absolute Indirect

    private static readonly byte[] JmpAbiRam = [ 0x80, 0xF0, .. Enumerable.Range(0, 253).Select(i => (byte)0), 0x40 ];

    public static readonly TheoryData<byte[], int, ushort> JmpAbiData = new()
    {
        { [(byte)OpCodeAbsoluteIndirect.JMP, 0, 2], 5, 0xF080 },
        { [(byte)OpCodeAbsoluteIndirect.JMP, 0xFF, 2], 5, 0x8040 }
    };

    #endregion

    #region Test Code Absolute Indexed X

    private static readonly byte[] OraAbxRam = [0, 0, 0, 1, 0x81, 0x22, .. Enumerable.Range(0, 250).Select(i => (byte)0), 0x0F];

    public static readonly TheoryData<byte[], int, byte, byte> OraAbxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0, (byte)OpCodeNumber.LDY, 1, (byte)OpCodeAbsoluteIndexedX.ORA, 0, 2], 10, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x84, (byte)OpCodeNumber.LDY, 0, (byte)OpCodeAbsoluteIndexedX.ORA, 1, 2], 10, 0x85, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x24, (byte)OpCodeAbsoluteIndexedX.ORA, 2, 2], 8, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeAbsoluteIndexedX.ORA, 3, 2], 8, 0x33, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeAbsoluteIndexedX.ORA, 0x80, 2], 9, 0xFF, InitialStatus | (byte)StatusFlag.Negative }
    };

    private static readonly byte[] AslAbxRam = [0, 0, 0xC0, 0x80, 0x40, 0x20];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> AslAbxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.ASL, 0, 2], 9, 0x202, 0x80, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.ASL, 1, 2], 9, 0x203, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.ASL, 2, 2], 11, 0x204, 0x80, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.ASL, 3, 2], 9, 0x205, 0x40, InitialStatus }
    };

    private static readonly byte[] AndAbxRam = [0, 0, 0x5A, 0, 0xF4, 0x21, .. Enumerable.Range(0, 250).Select(i => (byte)0), 0x0F];

    public static readonly TheoryData<byte[], int, byte, byte> AndAbxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeAbsoluteIndexedX.AND, 0, 2], 8, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeAbsoluteIndexedX.AND, 1, 2], 8, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x85, (byte)OpCodeNumber.LDY, 0, (byte)OpCodeAbsoluteIndexedX.AND, 2, 2], 10, 0x84, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x33, (byte)OpCodeAbsoluteIndexedX.AND, 3, 2], 8, 0x21, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeAbsoluteIndexedX.AND, 0x80, 2], 9, 0x0F, InitialStatus }
    };

    private static readonly byte[] RolAbxRam = [0, 0, 0xC0, 0xC0, 0x80, 0x80, 0x40, 0x20];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> RolAbxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.ROL, 0, 2], 9, 0x202, 0x80, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.ROL, 1, 2], 11, 0x203, 0x81, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.ROL, 2, 2], 9, 0x204, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.ROL, 3, 2], 11, 0x205, 1, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.ROL, 4, 2], 11, 0x206, 0x81, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.ROL, 5, 2], 9, 0x207, 0x40, InitialStatus }
    };

    private static readonly byte[] EorAbxRam = [0, 0, 0xA5, 0x04, 0x85, 0x22, .. Enumerable.Range(0, 250).Select(i => (byte)0), 0x0F];

    public static readonly TheoryData<byte[], int, byte, byte> EorAbxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeAbsoluteIndexedX.EOR, 0, 2], 8, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x84, (byte)OpCodeNumber.LDY, 0, (byte)OpCodeAbsoluteIndexedX.EOR, 1, 2], 10, 0x80, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x24, (byte)OpCodeAbsoluteIndexedX.EOR, 2, 2], 8, 0xA1, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x33, (byte)OpCodeAbsoluteIndexedX.EOR, 3, 2], 8, 0x11, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeNumber.LDA, 0x08, (byte)OpCodeAbsoluteIndexedX.EOR, 0x80, 2], 9, 0x07, InitialStatus }
    };

    private static readonly byte[] LsrAbxRam = [0, 0, 0x03, 0x01, 0x02, 0x04];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> LsrAbxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.LSR, 0, 2], 9, 0x202, 0x01, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.LSR, 1, 2], 9, 0x203, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.LSR, 2, 2], 11, 0x204, 0x01, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.LSR, 3, 2], 9, 0x205, 0x02, InitialStatus }
    };

    private static readonly byte[] AdcAbxRam = [0, 0, 0, 0x20, 0x20, 0x8F, 0x1F, 0x22, 0x22, 0x46, 0, 0x20, 0x22, 0x89, 0x19, 0x22, 0x22, 0x46, 0x92, .. Enumerable.Range(0, 237).Select(i => (byte)0), 0x0F];

    public static readonly TheoryData<byte[], int, byte, byte> AdcAbxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.ADC, 0, 2], 6, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xE0, (byte)OpCodeAbsoluteIndexedX.ADC, 1, 2], 8, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x70, (byte)OpCodeAbsoluteIndexedX.ADC, 2, 2], 8, 0x90, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeAbsoluteIndexedX.ADC, 3, 2], 8, 0x7F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeAbsoluteIndexedX.ADC, 4, 2], 8, 0x0F, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.ADC, 5, 2], 10, 0x34, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeAbsoluteIndexedX.ADC, 6, 2], 8, 0x33, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x58, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.ADC, 7, 2], 10, 0x9F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeAbsoluteIndexedX.ADC, 0x80, 2], 9, 0x1E, InitialStatus },

        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeAbsoluteIndexedX.ADC, 8, 2], 8, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x80, (byte)OpCodeAbsoluteIndexedX.ADC, 9, 2], 10, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x71, (byte)OpCodeAbsoluteIndexedX.ADC, 0x0A, 2], 10, 0x93, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeAbsoluteIndexedX.ADC, 0x0B, 2], 10, 0x79, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeAbsoluteIndexedX.ADC, 0x0C, 2], 10, 0x09, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.ADC, 0x0D, 2], 12, 0x34, InitialStatusWithDecimal },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeAbsoluteIndexedX.ADC, 0x0E, 2], 10, 0x33, InitialStatusWithDecimal },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x58, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.ADC, 0x0F, 2], 12, 0x05, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x81, (byte)OpCodeAbsoluteIndexedX.ADC, 0x10, 2], 10, 0x73, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry }
    };

    private static readonly byte[] RorAbxRam = [0, 0, 0x03, 0x03, 0x01, 0x01, 0x02, 0x04];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> RorAbxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.ROR, 0, 2], 9, 0x202, 0x01, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.ROR, 1, 2], 11, 0x203, 0x81, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.ROR, 2, 2], 9, 0x204, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.ROR, 3, 2], 11, 0x205, 0x80, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.ROR, 4, 2], 11, 0x206, 0x81, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.ROR, 5, 2], 9, 0x207, 0x02, InitialStatus }
    };

    private static readonly byte[] StaAbxTestCode = [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeAbsoluteIndexedX.STA, 0, 2];
    private const int StaAbxTestCycles = 9;

    private static readonly byte[] LdAbxTestRam = [0, 0, 0xA5, 0, 0x3A, .. Enumerable.Range(0, 251).Select(i => (byte)0), 0x0F];

    public static readonly TheoryData<byte[], int, byte, byte> LdyAbxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.LDY, 0, 2], 6, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.LDY, 1, 2], 6, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.LDY, 2, 2], 6, 0x3A, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeAbsoluteIndexedX.LDY, 0x80, 2], 7, 0x0F, InitialStatus }
    };

    public static readonly TheoryData<byte[], int, byte, byte> LdaAbxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.LDA, 0, 2], 6, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.LDA, 1, 2], 6, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.LDA, 2, 2], 6, 0x3A, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeAbsoluteIndexedX.LDA, 0x80, 2], 7, 0x0F, InitialStatus }
    };

    private static readonly byte[] CmpAbxRam = [0, 0, 0x12, 0x02, 0x02, 0x12, 0x02, 0x02, .. Enumerable.Range(0, 248).Select(i => (byte)0), 0x0F];

    public static readonly TheoryData<byte[], int, byte, byte> CmpAbxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeAbsoluteIndexedX.CMP, 0, 2], 8, 0x12, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeAbsoluteIndexedX.CMP, 1, 2], 8, 0x12, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeAbsoluteIndexedX.CMP, 2, 2], 8, 0x01, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeAbsoluteIndexedX.CMP, 0x80, 2], 9, 0x0F, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },

        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeAbsoluteIndexedX.CMP, 3, 2], 10, 0x12, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeAbsoluteIndexedX.CMP, 4, 2], 10, 0x12, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeAbsoluteIndexedX.CMP, 5, 2], 10, 0x01, InitialStatusWithDecimal | (byte)StatusFlag.Negative }
    };

    public static readonly byte[] DecAbxRam = [0, 0, 1, 0];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> DecAbxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.DEC, 0, 2], 9, 0x202, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.DEC, 1, 2], 9, 0x203, 255, InitialStatus | (byte)StatusFlag.Negative },
    };

    private static readonly byte[] SbcAbxRam = [0, 0, 0, 0x1F, 0x90, 0x8F, 0x3F, 0x12, 0x12, 0x12, 0xFF, 0xFF, 0, 0x19, 0x90, 0x29, 0x39, 0x12, 0x12, 0x02, 0x21, .. Enumerable.Range(0, 235).Select(i => (byte)0), 0x0F];

    public static readonly TheoryData<byte[], int, byte, byte> SbcAbxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.SBC, 0, 2], 8, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeAbsoluteIndexedX.SBC, 1, 2], 8, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeAbsoluteIndexedX.SBC, 2, 2], 8, 0x8F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.SBC, 3, 2], 10, 0x61, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeAbsoluteIndexedX.SBC, 4, 2], 8, 0x50, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.SBC, 5, 2], 10, 0xFF, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeAbsoluteIndexedX.SBC, 6, 2], 8, 0xFE, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x46, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.SBC, 7, 2], 10, 0x34, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.SBC, 8, 2], 8, 0x01, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.SBC, 9, 2], 6, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeNumber.LDA, 0x10, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.SBC, 0x80, 2], 11, 1, InitialStatus | (byte)StatusFlag.Carry },

        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.SBC, 0x0A, 2], 10, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeAbsoluteIndexedX.SBC, 0x0B, 2], 10, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeAbsoluteIndexedX.SBC, 0x0C, 2], 10, 0x29, InitialStatusWithDecimal },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.SBC, 0x0D, 2], 12, 0x61, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeAbsoluteIndexedX.SBC, 0x0E, 2], 10, 0x50, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.SBC, 0x0F, 2], 12, 0x99, InitialStatusWithDecimal | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeAbsoluteIndexedX.SBC, 0x10, 2], 10, 0x98, InitialStatusWithDecimal | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x32, (byte)OpCodeAbsoluteIndexedX.SBC, 0x11, 2], 10, 0x29, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedX.SBC, 0x12, 2], 12, 0x91, InitialStatusWithDecimal | (byte)StatusFlag.Negative }
    };

    private static readonly byte[] IncAbxRam = [0, 0, 0xFF, 0x7F];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> IncAbxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.INC, 0, 2], 9, 0x202, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeAbsoluteIndexedX.INC, 1, 2], 9, 0x203, 0x80, InitialStatus | (byte)StatusFlag.Negative },
    };

    #endregion

    #region Test Code Absolute Indexed Y

    private static readonly byte[] OraAbyRam = [0, 0, 0, 1, 0x81, 0x22, .. Enumerable.Range(0, 250).Select(i => (byte)0), 0x0F];

    public static readonly TheoryData<byte[], int, byte, byte> OraAbyData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0, (byte)OpCodeNumber.LDX, 1, (byte)OpCodeAbsoluteIndexedY.ORA, 0, 2], 10, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x84, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeAbsoluteIndexedY.ORA, 1, 2], 10, 0x85, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x24, (byte)OpCodeAbsoluteIndexedY.ORA, 2, 2], 8, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeAbsoluteIndexedY.ORA, 3, 2], 8, 0x33, InitialStatus },
        { [(byte)OpCodeNumber.LDY, 0x80, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeAbsoluteIndexedY.ORA, 0x80, 2], 9, 0xFF, InitialStatus | (byte)StatusFlag.Negative }
    };

    private static readonly byte[] AndAbyRam = [0, 0, 0x5A, 0, 0xF4, 0x21, .. Enumerable.Range(0, 250).Select(i => (byte)0), 0x0F];

    public static readonly TheoryData<byte[], int, byte, byte> AndAbyData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeAbsoluteIndexedY.AND, 0, 2], 8, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeAbsoluteIndexedY.AND, 1, 2], 8, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x85, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeAbsoluteIndexedY.AND, 2, 2], 10, 0x84, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x33, (byte)OpCodeAbsoluteIndexedY.AND, 3, 2], 8, 0x21, InitialStatus },
        { [(byte)OpCodeNumber.LDY, 0x80, (byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeAbsoluteIndexedY.AND, 0x80, 2], 9, 0x0F, InitialStatus }
    };

    private static readonly byte[] EorAbyRam = [0, 0, 0xA5, 0x04, 0x85, 0x22, .. Enumerable.Range(0, 250).Select(i => (byte)0), 0x0F];

    public static readonly TheoryData<byte[], int, byte, byte> EorAbyData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeAbsoluteIndexedY.EOR, 0, 2], 8, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x84, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeAbsoluteIndexedY.EOR, 1, 2], 10, 0x80, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x24, (byte)OpCodeAbsoluteIndexedY.EOR, 2, 2], 8, 0xA1, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x33, (byte)OpCodeAbsoluteIndexedY.EOR, 3, 2], 8, 0x11, InitialStatus },
        { [(byte)OpCodeNumber.LDY, 0x80, (byte)OpCodeNumber.LDA, 0x08, (byte)OpCodeAbsoluteIndexedY.EOR, 0x80, 2], 9, 0x07, InitialStatus }
    };

    private static readonly byte[] AdcAbyRam = [0, 0, 0, 0x20, 0x20, 0x8F, 0x1F, 0x22, 0x22, 0x46, 0, 0x20, 0x22, 0x89, 0x19, 0x22, 0x22, 0x46, 0x92, .. Enumerable.Range(0, 237).Select(i => (byte)0), 0x0F];

    public static readonly TheoryData<byte[], int, byte, byte> AdcAbyData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeAbsoluteIndexedY.ADC, 0, 2], 6, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0xE0, (byte)OpCodeAbsoluteIndexedY.ADC, 1, 2], 8, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x70, (byte)OpCodeAbsoluteIndexedY.ADC, 2, 2], 8, 0x90, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeAbsoluteIndexedY.ADC, 3, 2], 8, 0x7F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeAbsoluteIndexedY.ADC, 4, 2], 8, 0x0F, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedY.ADC, 5, 2], 10, 0x34, InitialStatus },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeAbsoluteIndexedY.ADC, 6, 2], 8, 0x33, InitialStatus },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x58, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedY.ADC, 7, 2], 10, 0x9F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x80, (byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeAbsoluteIndexedY.ADC, 0x80, 2], 9, 0x1E, InitialStatus },

        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeAbsoluteIndexedY.ADC, 8, 2], 8, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x80, (byte)OpCodeAbsoluteIndexedY.ADC, 9, 2], 10, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x71, (byte)OpCodeAbsoluteIndexedY.ADC, 0x0A, 2], 10, 0x93, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeAbsoluteIndexedY.ADC, 0x0B, 2], 10, 0x79, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeAbsoluteIndexedY.ADC, 0x0C, 2], 10, 0x09, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedY.ADC, 0x0D, 2], 12, 0x34, InitialStatusWithDecimal },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeAbsoluteIndexedY.ADC, 0x0E, 2], 10, 0x33, InitialStatusWithDecimal },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x58, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedY.ADC, 0x0F, 2], 12, 0x05, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x81, (byte)OpCodeAbsoluteIndexedY.ADC, 0x10, 2], 10, 0x73, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry }
    };

    private static readonly byte[] StaAbyTestCode = [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeAbsoluteIndexedY.STA, 0, 2];
    private const int StaAbyTestCycles = 9;

    public static readonly TheoryData<byte[], int, byte, byte> LdaAbyData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeAbsoluteIndexedY.LDA, 0, 2], 6, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeAbsoluteIndexedY.LDA, 1, 2], 6, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeAbsoluteIndexedY.LDA, 2, 2], 6, 0x3A, InitialStatus },
        { [(byte)OpCodeNumber.LDY, 0x80, (byte)OpCodeAbsoluteIndexedY.LDA, 0x80, 2], 7, 0x0F, InitialStatus }
    };

    private static readonly byte[] LdAbyTestRam = [0, 0, 0xA5, 0, 0x3A, .. Enumerable.Range(0, 251).Select(i => (byte)0), 0x0F];

    public static readonly TheoryData<byte[], int, byte, byte> LdxAbyData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeAbsoluteIndexedY.LDX, 0, 2], 6, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeAbsoluteIndexedY.LDX, 1, 2], 6, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeAbsoluteIndexedY.LDX, 2, 2], 6, 0x3A, InitialStatus },
        { [(byte)OpCodeNumber.LDY, 0x80, (byte)OpCodeAbsoluteIndexedY.LDX, 0x80, 2], 7, 0x0F, InitialStatus }
    };

    private static readonly byte[] CmpAbyRam = [0, 0, 0x12, 0x02, 0x02, 0x12, 0x02, 0x02, .. Enumerable.Range(0, 248).Select(i => (byte)0), 0x0F];

    public static readonly TheoryData<byte[], int, byte, byte> CmpAbyData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeAbsoluteIndexedY.CMP, 0, 2], 8, 0x12, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeAbsoluteIndexedY.CMP, 1, 2], 8, 0x12, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeAbsoluteIndexedY.CMP, 2, 2], 8, 0x01, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x80, (byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeAbsoluteIndexedY.CMP, 0x80, 2], 9, 0x0F, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },

        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeAbsoluteIndexedY.CMP, 3, 2], 10, 0x12, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeAbsoluteIndexedY.CMP, 4, 2], 10, 0x12, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeAbsoluteIndexedY.CMP, 5, 2], 10, 0x01, InitialStatusWithDecimal | (byte)StatusFlag.Negative }
    };

    private static readonly byte[] SbcAbyRam = [0, 0, 0, 0x1F, 0x90, 0x8F, 0x3F, 0x12, 0x12, 0x12, 0xFF, 0xFF, 0, 0x19, 0x90, 0x29, 0x39, 0x12, 0x12, 0x02, 0x21, .. Enumerable.Range(0, 235).Select(i => (byte)0), 0x0F];

    public static readonly TheoryData<byte[], int, byte, byte> SbcAbyData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedY.SBC, 0, 2], 8, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeAbsoluteIndexedY.SBC, 1, 2], 8, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeAbsoluteIndexedY.SBC, 2, 2], 8, 0x8F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedY.SBC, 3, 2], 10, 0x61, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeAbsoluteIndexedY.SBC, 4, 2], 8, 0x50, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedY.SBC, 5, 2], 10, 0xFF, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeAbsoluteIndexedY.SBC, 6, 2], 8, 0xFE, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x46, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedY.SBC, 7, 2], 10, 0x34, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedY.SBC, 8, 2], 8, 0x01, InitialStatus },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeAbsoluteIndexedY.SBC, 9, 2], 6, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x80, (byte)OpCodeNumber.LDA, 0x10, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedY.SBC, 0x80, 2], 11, 1, InitialStatus | (byte)StatusFlag.Carry },

        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedY.SBC, 0x0A, 2], 10, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeAbsoluteIndexedY.SBC, 0x0B, 2], 10, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeAbsoluteIndexedY.SBC, 0x0C, 2], 10, 0x29, InitialStatusWithDecimal },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedY.SBC, 0x0D, 2], 12, 0x61, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeAbsoluteIndexedY.SBC, 0x0E, 2], 10, 0x50, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedY.SBC, 0x0F, 2], 12, 0x99, InitialStatusWithDecimal | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeAbsoluteIndexedY.SBC, 0x10, 2], 10, 0x98, InitialStatusWithDecimal | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x32, (byte)OpCodeAbsoluteIndexedY.SBC, 0x11, 2], 10, 0x29, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeImplied.SEC, (byte)OpCodeAbsoluteIndexedY.SBC, 0x12, 2], 12, 0x91, InitialStatusWithDecimal | (byte)StatusFlag.Negative }
    };

    #endregion

    #region Test Code Zero Page Indexed X

    private static readonly byte[] OraZpxRam = [0x0F, 0, 0, 1, 0x81, 0x22];

    public static readonly TheoryData<byte[], int, byte, byte> OraZpxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0, (byte)OpCodeNumber.LDY, 1, (byte)OpCodeZeroPageIndexedX.ORA, 0], 10, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x84, (byte)OpCodeNumber.LDY, 0, (byte)OpCodeZeroPageIndexedX.ORA, 1], 10, 0x85, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x24, (byte)OpCodeZeroPageIndexedX.ORA, 2], 8, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPageIndexedX.ORA, 3], 8, 0x33, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeZeroPageIndexedX.ORA, 0x80], 8, 0xFF, InitialStatus | (byte)StatusFlag.Negative }
    };

    private static readonly byte[] AslZpxRam = [0x0F, 0, 0xC0, 0x80, 0x40, 0x20];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> AslZpxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.ASL, 0], 8, 2, 0x80, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.ASL, 1], 8, 3, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.ASL, 2], 10, 4, 0x80, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.ASL, 3], 8, 5, 0x40, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeZeroPageIndexedX.ASL, 0x80], 8, 0, 0x1E, InitialStatus }
    };

    private static readonly byte[] AndZpxRam = [0x0F, 0, 0x5A, 0, 0xF4, 0x21];

    public static readonly TheoryData<byte[], int, byte, byte> AndZpxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeZeroPageIndexedX.AND, 0], 8, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeZeroPageIndexedX.AND, 1], 8, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x85, (byte)OpCodeNumber.LDY, 0, (byte)OpCodeZeroPageIndexedX.AND, 2], 10, 0x84, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x33, (byte)OpCodeZeroPageIndexedX.AND, 3], 8, 0x21, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeZeroPageIndexedX.AND, 0x80], 8, 0x0F, InitialStatus }
    };

    private static readonly byte[] RolZpxRam = [0x0F, 0, 0xC0, 0xC0, 0x80, 0x80, 0x40, 0x20];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> RolZpxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.ROL, 0], 8, 2, 0x80, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.ROL, 1], 10, 3, 0x81, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.ROL, 2], 8, 4, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.ROL, 3], 10, 5, 1, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.ROL, 4], 10, 6, 0x81, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.ROL, 5], 8, 7, 0x40, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeZeroPageIndexedX.ROL, 0x80], 8, 0, 0x1E, InitialStatus }
    };

    private static readonly byte[] EorZpxRam = [0x0F, 0, 0xA5, 0x04, 0x85, 0x22];

    public static readonly TheoryData<byte[], int, byte, byte> EorZpxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeZeroPageIndexedX.EOR, 0], 8, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x84, (byte)OpCodeNumber.LDY, 0, (byte)OpCodeZeroPageIndexedX.EOR, 1], 10, 0x80, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x24, (byte)OpCodeZeroPageIndexedX.EOR, 2], 8, 0xA1, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x33, (byte)OpCodeZeroPageIndexedX.EOR, 3], 8, 0x11, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeNumber.LDA, 0x08, (byte)OpCodeZeroPageIndexedX.EOR, 0x80], 8, 0x07, InitialStatus }
    };

    private static readonly byte[] LsrZpxRam = [0x1E, 0, 0x03, 0x01, 0x02, 0x04];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> LsrZpxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.LSR, 0], 8, 2, 0x01, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.LSR, 1], 8, 3, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.LSR, 2], 10, 4, 0x01, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.LSR, 3], 8, 5, 0x02, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeZeroPageIndexedX.LSR, 0x80], 8, 0, 0x0F, InitialStatus }
    };

    private static readonly byte[] AdcZpxRam = [0x0F, 0, 0, 0x20, 0x20, 0x8F, 0x1F, 0x22, 0x22, 0x46, 0, 0x20, 0x22, 0x89, 0x19, 0x22, 0x22, 0x46, 0x92];

    public static readonly TheoryData<byte[], int, byte, byte> AdcZpxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.ADC, 0], 6, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xE0, (byte)OpCodeZeroPageIndexedX.ADC, 1], 8, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x70, (byte)OpCodeZeroPageIndexedX.ADC, 2], 8, 0x90, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeZeroPageIndexedX.ADC, 3], 8, 0x7F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeZeroPageIndexedX.ADC, 4], 8, 0x0F, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.ADC, 5], 10, 0x34, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPageIndexedX.ADC, 6], 8, 0x33, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x58, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.ADC, 7], 10, 0x9F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeZeroPageIndexedX.ADC, 0x80], 8, 0x1E, InitialStatus },

        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeZeroPageIndexedX.ADC, 8], 8, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x80, (byte)OpCodeZeroPageIndexedX.ADC, 9], 10, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x71, (byte)OpCodeZeroPageIndexedX.ADC, 0x0A], 10, 0x93, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeZeroPageIndexedX.ADC, 0x0B], 10, 0x79, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeZeroPageIndexedX.ADC, 0x0C], 10, 0x09, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.ADC, 0x0D], 12, 0x34, InitialStatusWithDecimal },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPageIndexedX.ADC, 0x0E], 10, 0x33, InitialStatusWithDecimal },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x58, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.ADC, 0x0F], 12, 0x05, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x81, (byte)OpCodeZeroPageIndexedX.ADC, 0x10], 10, 0x73, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry }
    };

    private static readonly byte[] RorZpxRam = [0x1E, 0, 0x03, 0x03, 0x01, 0x01, 0x02, 0x04];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> RorZpxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.ROR, 0], 8, 2, 0x01, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.ROR, 1], 10, 3, 0x81, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.ROR, 2], 8, 4, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.ROR, 3], 10, 5, 0x80, InitialStatus | (byte)StatusFlag.Negative | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.ROR, 4], 10, 6, 0x81, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.ROR, 5], 8, 7, 0x02, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeZeroPageIndexedX.ROR, 0x80], 8, 0, 0x0F, InitialStatus }
    };

    private static readonly byte[] StyZpxTestCode = [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDY, 0xA5, (byte)OpCodeZeroPageIndexedX.STY, 0];
    private const int StyZpxTestCycles = 8;

    private static readonly byte[] StaZpxTestCode = [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeZeroPageIndexedX.STA, 0];
    private const int StaZpxTestCycles = 8;

    private static readonly byte[] LdZpxTestRam = [0x0F, 0, 0xA5, 0, 0x3A];

    public static readonly TheoryData<byte[], int, byte, byte> LdyZpxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.LDY, 0], 6, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.LDY, 1], 6, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.LDY, 2], 6, 0x3A, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeZeroPageIndexedX.LDY, 0x80], 6, 0x0F, InitialStatus }
    };

    public static readonly TheoryData<byte[], int, byte, byte> LdaZpxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.LDA, 0], 6, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.LDA, 1], 6, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.LDA, 2], 6, 0x3A, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeZeroPageIndexedX.LDA, 0x80], 6, 0x0F, InitialStatus }
    };

    private static readonly byte[] CmpZpxRam = [0x0F, 0, 0x12, 0x02, 0x02, 0x12, 0x02, 0x02];

    public static readonly TheoryData<byte[], int, byte, byte> CmpZpxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeZeroPageIndexedX.CMP, 0], 8, 0x12, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeZeroPageIndexedX.CMP, 1], 8, 0x12, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeZeroPageIndexedX.CMP, 2], 8, 0x01, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeZeroPageIndexedX.CMP, 0x80], 8, 0x0F, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },

        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeZeroPageIndexedX.CMP, 3], 10, 0x12, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeZeroPageIndexedX.CMP, 4], 10, 0x12, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeZeroPageIndexedX.CMP, 5], 10, 0x01, InitialStatusWithDecimal | (byte)StatusFlag.Negative }
    };

    public static readonly byte[] DecZpxRam = [2, 0, 1, 0];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> DecZpxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.DEC, 0], 8, 2, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.DEC, 1], 8, 3, 255, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeZeroPageIndexedX.DEC, 0x80], 8, 0, 1, InitialStatus }
    };

    private static readonly byte[] SbcZpxRam = [0x0F, 0, 0, 0x1F, 0x90, 0x8F, 0x3F, 0x12, 0x12, 0x12, 0xFF, 0xFF, 0, 0x19, 0x90, 0x29, 0x39, 0x12, 0x12, 0x02, 0x21];

    public static readonly TheoryData<byte[], int, byte, byte> SbcZpxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.SBC, 0], 8, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeZeroPageIndexedX.SBC, 1], 8, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeZeroPageIndexedX.SBC, 2], 8, 0x8F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.SBC, 3], 10, 0x61, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeZeroPageIndexedX.SBC, 4], 8, 0x50, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.SBC, 5], 10, 0xFF, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPageIndexedX.SBC, 6], 8, 0xFE, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x46, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.SBC, 7], 10, 0x34, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.SBC, 8], 8, 0x01, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.SBC, 9], 6, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeNumber.LDA, 0x10, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.SBC, 0x80], 10, 1, InitialStatus | (byte)StatusFlag.Carry },

        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.SBC, 0x0A], 10, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeZeroPageIndexedX.SBC, 0x0B], 10, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeZeroPageIndexedX.SBC, 0x0C], 10, 0x29, InitialStatusWithDecimal },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.SBC, 0x0D], 12, 0x61, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeZeroPageIndexedX.SBC, 0x0E], 10, 0x50, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.SBC, 0x0F], 12, 0x99, InitialStatusWithDecimal | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPageIndexedX.SBC, 0x10], 10, 0x98, InitialStatusWithDecimal | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x32, (byte)OpCodeZeroPageIndexedX.SBC, 0x11], 10, 0x29, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedX.SBC, 0x12], 12, 0x91, InitialStatusWithDecimal | (byte)StatusFlag.Negative }
    };

    private static readonly byte[] IncZpxRam = [1, 0, 0xFF, 0x7F];

    public static readonly TheoryData<byte[], int, ushort, byte, byte> IncZpxData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.INC, 0], 8, 2, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedX.INC, 1], 8, 3, 0x80, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeZeroPageIndexedX.INC, 0x80], 8, 0, 2, InitialStatus }
    };

    #endregion

    #region Test Code Zero Page Indexed Y

    private static readonly byte[] StxZpyTestCode = [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDX, 0xA5, (byte)OpCodeZeroPageIndexedY.STX, 0];
    private const int StxZpyTestCycles = 8;

    private static readonly byte[] LdZpyTestRam = [0x0F, 0, 0xA5, 0, 0x3A];

    public static readonly TheoryData<byte[], int, byte, byte> LdxZpyData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeZeroPageIndexedY.LDX, 0], 6, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeZeroPageIndexedY.LDX, 1], 6, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeZeroPageIndexedY.LDX, 2], 6, 0x3A, InitialStatus },
        { [(byte)OpCodeNumber.LDY, 0x80, (byte)OpCodeZeroPageIndexedY.LDX, 0x80], 6, 0x0F, InitialStatus }
    };

    #endregion

    #region Test Code Zero Page Indexed X Indirect

    private static readonly byte[] OraZxiRam = [0, 0x81, 0x81, 0x22, 0x0F];
    private static readonly byte[] OraZxiZeroPage = [4, 2, 0, 2, 1, 2, 2, 2, 3, 2];

    public static readonly TheoryData<byte[], int, byte, byte> OraZxiData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0, (byte)OpCodeNumber.LDY, 1, (byte)OpCodeZeroPageIndexedXIndirect.ORA, 0], 12, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x84, (byte)OpCodeNumber.LDY, 0, (byte)OpCodeZeroPageIndexedXIndirect.ORA, 2], 12, 0x85, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x24, (byte)OpCodeZeroPageIndexedXIndirect.ORA, 4], 10, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPageIndexedXIndirect.ORA, 6], 10, 0x33, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeZeroPageIndexedXIndirect.ORA, 0x80], 10, 0xFF, InitialStatus | (byte)StatusFlag.Negative }
    };

    private static readonly byte[] AndZxiRam = [0x5A, 0, 0xF4, 0x21, 0x0F];
    private static readonly byte[] AndZxiZeroPage = [4, 2, 0, 2, 1, 2, 2, 2, 3, 2];

    public static readonly TheoryData<byte[], int, byte, byte> AndZxiData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeZeroPageIndexedXIndirect.AND, 0], 10, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeZeroPageIndexedXIndirect.AND, 2], 10, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x85, (byte)OpCodeNumber.LDY, 0, (byte)OpCodeZeroPageIndexedXIndirect.AND, 4], 12, 0x84, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x33, (byte)OpCodeZeroPageIndexedXIndirect.AND, 6], 10, 0x21, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeZeroPageIndexedXIndirect.AND, 0x80], 10, 0x0F, InitialStatus }
    };

    private static readonly byte[] EorZxiRam = [0xA5, 0x04, 0x85, 0x22, 0x0F];
    private static readonly byte[] EorZxiZeroPage = [4, 2, 0, 2, 1, 2, 2, 2, 3, 2];

    public static readonly TheoryData<byte[], int, byte, byte> EorZxiData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeZeroPageIndexedXIndirect.EOR, 0], 10, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x84, (byte)OpCodeNumber.LDY, 0, (byte)OpCodeZeroPageIndexedXIndirect.EOR, 2], 12, 0x80, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x24, (byte)OpCodeZeroPageIndexedXIndirect.EOR, 4], 10, 0xA1, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x33, (byte)OpCodeZeroPageIndexedXIndirect.EOR, 6], 10, 0x11, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeNumber.LDA, 0x08, (byte)OpCodeZeroPageIndexedXIndirect.EOR, 0x80], 10, 0x07, InitialStatus }
    };

    private static readonly byte[] AdcZxiRam = [0, 0x20, 0x20, 0x8F, 0x1F, 0x22, 0x22, 0x46, 0, 0x20, 0x22, 0x89, 0x19, 0x22, 0x22, 0x46, 0x92, 0x0F];
    private static readonly byte[] AdcZxiZeroPage = [17, 2, 0, 2, 1, 2, 2, 2, 3, 2, 4, 2, 5, 2, 6, 2, 7, 2, 8, 2, 9, 2, 10, 2, 11, 2, 12, 2, 13, 2, 14, 2, 15, 2, 16, 2];

    public static readonly TheoryData<byte[], int, byte, byte> AdcZxiData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedXIndirect.ADC, 0], 8, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xE0, (byte)OpCodeZeroPageIndexedXIndirect.ADC, 2], 10, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x70, (byte)OpCodeZeroPageIndexedXIndirect.ADC, 4], 10, 0x90, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeZeroPageIndexedXIndirect.ADC, 6], 10, 0x7F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeZeroPageIndexedXIndirect.ADC, 8], 10, 0x0F, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedXIndirect.ADC, 10], 12, 0x34, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPageIndexedXIndirect.ADC, 12], 10, 0x33, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x58, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedXIndirect.ADC, 14], 12, 0x9F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeZeroPageIndexedXIndirect.ADC, 0x80], 10, 0x1E, InitialStatus },

        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeZeroPageIndexedXIndirect.ADC, 16], 10, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x80, (byte)OpCodeZeroPageIndexedXIndirect.ADC, 18], 12, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x71, (byte)OpCodeZeroPageIndexedXIndirect.ADC, 20], 12, 0x93, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeZeroPageIndexedXIndirect.ADC, 22], 12, 0x79, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeZeroPageIndexedXIndirect.ADC, 24], 12, 0x09, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedXIndirect.ADC, 26], 14, 0x34, InitialStatusWithDecimal },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPageIndexedXIndirect.ADC, 28], 12, 0x33, InitialStatusWithDecimal },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x58, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedXIndirect.ADC, 30], 14, 0x05, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x81, (byte)OpCodeZeroPageIndexedXIndirect.ADC, 32], 12, 0x73, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry }
    };

    private static readonly byte[] StaZxiZeroPage = [0, 0, 0, 2];
    private static readonly byte[] StaZxiTestCode = [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeZeroPageIndexedXIndirect.STA, 0];
    private const int StaZxiTestCycles = 10;

    private static readonly byte[] LdZxiTestRam = [0xA5, 0, 0x3A, 0x0F];
    private static readonly byte[] LdZxiZeroPage = [3, 2, 0, 2, 1, 2, 2, 2];

    public static readonly TheoryData<byte[], int, byte, byte> LdaZxiData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedXIndirect.LDA, 0], 8, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedXIndirect.LDA, 2], 8, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedXIndirect.LDA, 4], 8, 0x3A, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeZeroPageIndexedXIndirect.LDA, 0x80], 8, 0x0F, InitialStatus }
    };

    private static readonly byte[] CmpZxiRam = [0x12, 0x02, 0x02, 0x12, 0x02, 0x02, 0x0F];
    private static readonly byte[] CmpZxiZeroPage = [6, 2, 0, 2, 1, 2, 2, 2, 3, 2, 4, 2, 5, 2];

    public static readonly TheoryData<byte[], int, byte, byte> CmpZxiData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeZeroPageIndexedXIndirect.CMP, 0], 10, 0x12, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeZeroPageIndexedXIndirect.CMP, 2], 10, 0x12, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeZeroPageIndexedXIndirect.CMP, 4], 10, 0x01, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeZeroPageIndexedXIndirect.CMP, 0x80], 10, 0x0F, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },

        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeZeroPageIndexedXIndirect.CMP, 6], 12, 0x12, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeZeroPageIndexedXIndirect.CMP, 8], 12, 0x12, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeZeroPageIndexedXIndirect.CMP, 10], 12, 0x01, InitialStatusWithDecimal | (byte)StatusFlag.Negative }
    };

    private static readonly byte[] SbcZxiRam = [0, 0x1F, 0x90, 0x8F, 0x3F, 0x12, 0x12, 0x12, 0xFF, 0xFF, 0, 0x19, 0x90, 0x29, 0x39, 0x12, 0x12, 0x02, 0x21, 0x0F];
    private static readonly byte[] SbcZxiZeroPage = [19, 2, 0, 2, 1, 2, 2, 2, 3, 2, 4, 2, 5, 2, 6, 2, 7, 2, 8, 2, 9, 2, 10, 2, 11, 2, 12, 2, 13, 2, 14, 2, 15, 2, 16, 2, 17, 2, 18, 2];

    public static readonly TheoryData<byte[], int, byte, byte> SbcZxiData = new()
    {
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 0], 10, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 2], 10, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 4], 10, 0x8F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 6], 12, 0x61, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 8], 10, 0x50, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 10], 12, 0xFF, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 12], 10, 0xFE, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeNumber.LDA, 0x46, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 14], 12, 0x34, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 16], 10, 0x01, InitialStatus },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 18], 8, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDX, 0x80, (byte)OpCodeNumber.LDA, 0x10, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 0x80], 12, 1, InitialStatus | (byte)StatusFlag.Carry },

        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 20], 12, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 22], 12, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 24], 12, 0x29, InitialStatusWithDecimal },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 26], 14, 0x61, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 28], 12, 0x50, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 30], 14, 0x99, InitialStatusWithDecimal | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 32], 12, 0x98, InitialStatusWithDecimal | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x32, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 34], 12, 0x29, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDX, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndexedXIndirect.SBC, 36], 14, 0x91, InitialStatusWithDecimal | (byte)StatusFlag.Negative }
    };

    #endregion

    #region Test Code Zero Page Indirect Indexed Y

    private static readonly byte[] OraZiyRam = [0, 0, 0, 0x81, 0x81, 0x22, .. Enumerable.Range(0, 250).Select(I => (byte)0), 0x0F];
    private static readonly byte[] OraZiyZeroPage = [0, 2, 1, 2, 2, 2, 3, 2, 128, 2];

    public static readonly TheoryData<byte[], int, byte, byte> OraZiyData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0, (byte)OpCodeNumber.LDX, 1, (byte)OpCodeZeroPageIndirectIndexedY.ORA, 0], 11, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x84, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeZeroPageIndirectIndexedY.ORA, 2], 11, 0x85, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x24, (byte)OpCodeZeroPageIndirectIndexedY.ORA, 4], 9, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPageIndirectIndexedY.ORA, 6], 9, 0x33, InitialStatus },
        { [(byte)OpCodeNumber.LDY, 0x80, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeZeroPageIndirectIndexedY.ORA, 8], 10, 0xFF, InitialStatus | (byte)StatusFlag.Negative }
    };

    private static readonly byte[] AndZiyRam = [0, 0, 0x5A, 0, 0xF4, 0x21, .. Enumerable.Range(0, 250).Select(I => (byte)0), 0x0F];
    private static readonly byte[] AndZiyZeroPage = [0, 2, 1, 2, 2, 2, 3, 2, 128, 2];

    public static readonly TheoryData<byte[], int, byte, byte> AndZiyData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeZeroPageIndirectIndexedY.AND, 0], 9, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0xFF, (byte)OpCodeZeroPageIndirectIndexedY.AND, 2], 9, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x85, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeZeroPageIndirectIndexedY.AND, 4], 11, 0x84, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x33, (byte)OpCodeZeroPageIndirectIndexedY.AND, 6], 9, 0x21, InitialStatus },
        { [(byte)OpCodeNumber.LDY, 0x80, (byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeZeroPageIndirectIndexedY.AND, 8], 10, 0x0F, InitialStatus }
    };

    private static readonly byte[] EorZiyRam = [0, 0, 0xA5, 0x04, 0x85, 0x22, .. Enumerable.Range(0, 250).Select(I => (byte)0), 0x0F];
    private static readonly byte[] EorZiyZeroPage = [0, 2, 1, 2, 2, 2, 3, 2, 128, 2];

    public static readonly TheoryData<byte[], int, byte, byte> EorZiyData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeZeroPageIndirectIndexedY.EOR, 0], 9, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x84, (byte)OpCodeNumber.LDX, 0, (byte)OpCodeZeroPageIndirectIndexedY.EOR, 2], 11, 0x80, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x24, (byte)OpCodeZeroPageIndirectIndexedY.EOR, 4], 9, 0xA1, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x33, (byte)OpCodeZeroPageIndirectIndexedY.EOR, 6], 9, 0x11, InitialStatus },
        { [(byte)OpCodeNumber.LDY, 0x80, (byte)OpCodeNumber.LDA, 0x08, (byte)OpCodeZeroPageIndirectIndexedY.EOR, 8], 10, 0x07, InitialStatus }
    };

    private static readonly byte[] AdcZiyRam = [0, 0, 0, 0x20, 0x20, 0x8F, 0x1F, 0x22, 0x22, 0x46, 0, 0x20, 0x22, 0x89, 0x19, 0x22, 0x22, 0x46, 0x92, .. Enumerable.Range(0, 237).Select(I => (byte)0), 0x0F];
    private static readonly byte[] AdcZiyZeroPage = [0, 2, 1, 2, 2, 2, 3, 2, 4, 2, 5, 2, 6, 2, 7, 2, 8, 2, 9, 2, 10, 2, 11, 2, 12, 2, 13, 2, 14, 2, 15, 2, 16, 2, 128, 2];

    public static readonly TheoryData<byte[], int, byte, byte> AdcZiyData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeZeroPageIndirectIndexedY.ADC, 0], 7, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0xE0, (byte)OpCodeZeroPageIndirectIndexedY.ADC, 2], 9, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x70, (byte)OpCodeZeroPageIndirectIndexedY.ADC, 4], 9, 0x90, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeZeroPageIndirectIndexedY.ADC, 6], 9, 0x7F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeZeroPageIndirectIndexedY.ADC, 8], 9, 0x0F, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndirectIndexedY.ADC, 10], 11, 0x34, InitialStatus },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPageIndirectIndexedY.ADC, 12], 9, 0x33, InitialStatus },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x58, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndirectIndexedY.ADC, 14], 11, 0x9F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x80, (byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeZeroPageIndirectIndexedY.ADC, 34], 10, 0x1E, InitialStatus },

        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeZeroPageIndirectIndexedY.ADC, 16], 9, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x80, (byte)OpCodeZeroPageIndirectIndexedY.ADC, 18], 11, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x71, (byte)OpCodeZeroPageIndirectIndexedY.ADC, 20], 11, 0x93, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeZeroPageIndirectIndexedY.ADC, 22], 11, 0x79, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeZeroPageIndirectIndexedY.ADC, 24], 11, 0x09, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndirectIndexedY.ADC, 26], 13, 0x34, InitialStatusWithDecimal },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPageIndirectIndexedY.ADC, 28], 11, 0x33, InitialStatusWithDecimal },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x58, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndirectIndexedY.ADC, 30], 13, 0x05, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x81, (byte)OpCodeZeroPageIndirectIndexedY.ADC, 32], 11, 0x73, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry }
    };

    private static readonly byte[] StaZiyZeroPage = [0, 2];
    private static readonly byte[] StaZiyTestCode = [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeZeroPageIndirectIndexedY.STA, 0];
    private const int StaZiyTestCycles = 10;

    private static readonly byte[] LdZiyTestRam = [0, 0, 0xA5, 0, 0x3A, .. Enumerable.Range(0, 251).Select(I => (byte)0), 0x0F];
    private static readonly byte[] LdZiyZeroPage = [0, 2, 1, 2, 2, 2, 128, 2];

    public static readonly TheoryData<byte[], int, byte, byte> LdaZiyData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeZeroPageIndirectIndexedY.LDA, 0], 7, 0xA5, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeZeroPageIndirectIndexedY.LDA, 2], 7, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeZeroPageIndirectIndexedY.LDA, 4], 7, 0x3A, InitialStatus },
        { [(byte)OpCodeNumber.LDY, 0x80, (byte)OpCodeZeroPageIndirectIndexedY.LDA, 6], 8, 0x0F, InitialStatus }
    };

    private static readonly byte[] CmpZiyRam = [0, 0, 0x12, 0x02, 0x02, 0x12, 0x02, 0x02, .. Enumerable.Range(0, 248).Select(I => (byte)0), 0x0F];
    private static readonly byte[] CmpZiyZeroPage = [0, 2, 1, 2, 2, 2, 3, 2, 4, 2, 5, 2, 128, 2];

    public static readonly TheoryData<byte[], int, byte, byte> CmpZiyData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeZeroPageIndirectIndexedY.CMP, 0], 9, 0x12, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeZeroPageIndirectIndexedY.CMP, 2], 9, 0x12, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeZeroPageIndirectIndexedY.CMP, 4], 9, 0x01, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x80, (byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeZeroPageIndirectIndexedY.CMP, 12], 10, 0x0F, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },

        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeZeroPageIndirectIndexedY.CMP, 6], 11, 0x12, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeZeroPageIndirectIndexedY.CMP, 8], 11, 0x12, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x01, (byte)OpCodeZeroPageIndirectIndexedY.CMP, 10], 11, 0x01, InitialStatusWithDecimal | (byte)StatusFlag.Negative }
    };

    private static readonly byte[] SbcZiyRam = [0, 0, 0, 0x1F, 0x90, 0x8F, 0x3F, 0x12, 0x12, 0x12, 0xFF, 0xFF, 0, 0x19, 0x90, 0x29, 0x39, 0x12, 0x12, 0x02, 0x21, .. Enumerable.Range(0, 235).Select(I => (byte)0), 0x0F];
    private static readonly byte[] SbcZiyZeroPage = [0, 2, 1, 2, 2, 2, 3, 2, 4, 2, 5, 2, 6, 2, 7, 2, 8, 2, 9, 2, 10, 2, 11, 2, 12, 2, 13, 2, 14, 2, 15, 2, 16, 2, 17, 2, 18, 2, 128, 2];

    public static readonly TheoryData<byte[], int, byte, byte> SbcZiyData = new()
    {
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 0], 9, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 2], 9, 0, InitialStatus | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 4], 9, 0x8F, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0xF0, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 6], 11, 0x61, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 8], 9, 0x50, InitialStatus | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 10], 11, 0xFF, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 12], 9, 0xFE, InitialStatus | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeNumber.LDA, 0x46, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 14], 11, 0x34, InitialStatus | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 16], 9, 0x01, InitialStatus },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 18], 7, 0, InitialStatus | (byte)StatusFlag.Zero },
        { [(byte)OpCodeNumber.LDY, 0x80, (byte)OpCodeNumber.LDA, 0x10, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 38], 12, 1, InitialStatus | (byte)StatusFlag.Carry },

        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 20], 11, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 22], 11, 0, InitialStatusWithDecimal | (byte)StatusFlag.Zero | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x20, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 24], 11, 0x29, InitialStatusWithDecimal },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 26], 13, 0x61, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x90, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 28], 11, 0x50, InitialStatusWithDecimal | (byte)StatusFlag.Overflow | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 30], 13, 0x99, InitialStatusWithDecimal | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x11, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 32], 11, 0x98, InitialStatusWithDecimal | (byte)StatusFlag.Negative },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x32, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 34], 11, 0x29, InitialStatusWithDecimal | (byte)StatusFlag.Carry },
        { [(byte)OpCodeNumber.LDY, 0x02, (byte)OpCodeImplied.SED, (byte)OpCodeNumber.LDA, 0x12, (byte)OpCodeImplied.SEC, (byte)OpCodeZeroPageIndirectIndexedY.SBC, 36], 13, 0x91, InitialStatusWithDecimal | (byte)StatusFlag.Negative }
    };

    #endregion

    #region Test Data Control Signals

    public static readonly TheoryData<byte[], int, int, ushort?, byte?, byte?, byte?, byte?> ReadyData = new()
    {
        { [(byte)OpCodeImplied.NOP, (byte)OpCodeImplied.NOP], 1, 3, ResetAddress + 1, null, null, null, null },
        { [(byte)OpCodeNumber.LDA, 0xA5, (byte)OpCodeImplied.PHA, (byte)OpCodeNumber.LDA, 0, (byte)OpCodeImplied.PLA], 7, 3, null, InitialStackPointer - 1, null, null, null },
        { [(byte)OpCodeAbsolute.JSR, 0x14, 0xF0, (byte)OpCodeImplied.PHA, (byte)OpCodeImplied.RTS], 7, 8, null, InitialStackPointer, null, null, null },
        { [(byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeImplied.PHA, (byte)OpCodeImplied.RTI], 6, 5, null, InitialStackPointer, InitialStatus, null, null },
        { [(byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeAbsolute.AND, 0, 2], 3, 3, null, null, null, 0x0F, null },
        { [(byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeAbsoluteIndexedX.AND, 0, 2], 3, 4, null, null, null, 0x0F, null },
        { [(byte)OpCodeAbsoluteIndexedX.INC, 0, 2], 1, 6, null, null, null, null, 0 },
        { [(byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeAbsoluteIndexedY.AND, 0, 2], 3, 4, null, null, null, 0x0F, null },
        { [(byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeNumber.LDY, 0x80, (byte)OpCodeAbsoluteIndexedY.AND, 0x80, 2, (byte)OpCodeAbsolute.STA, 0, 2], 6, 7, null, null, null, 0x0F, null },
        { [(byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeZeroPage.AND, 0], 3, 2, null, null, null, 0x0F, null },
        { [(byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeZeroPageIndirectIndexedY.AND, 0], 3, 5, null, null, null, 0x0F, null },
        { [(byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeZeroPageIndexedX.AND, 0], 3, 3, null, null, null, 0x0F, null },
        { [(byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeZeroPageIndexedXIndirect.AND, 0], 4, 4, null, null, null, 0x0F, null },
        { [(byte)OpCodeNumber.LDX, 0x0F, (byte)OpCodeImplied.TXA, (byte)OpCodeZeroPageIndexedY.LDX, 0, (byte)OpCodeImplied.TAX], 5, 5, null, null, null, 0x0F, null },
        { [(byte)OpCodeNumber.LDA, 0x0F, (byte)OpCodeZeroPageIndexedXIndirect.AND, 0], 5, 3, null, null, null, 0x0F, null },
        { [(byte)OpCodeAbsoluteIndirect.JMP, 0, 2], 1, 4, ResetAddress + 3, null, null, null, null }
    };

    #endregion
}
