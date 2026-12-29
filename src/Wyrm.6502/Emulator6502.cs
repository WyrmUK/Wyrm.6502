using Wyrm._6502.Constants;
using Wyrm._6502.Events;
using Wyrm._6502.Models;

namespace Wyrm._6502;

/// <summary>
/// The 6502 emulator class.
/// Implements the IEmulator6502 and IRegisters interfaces.
/// The Read and Write events must be consumed.
/// </summary>
public sealed partial class Emulator6502 : IEmulator6502, IRegisters
{
    private static readonly OpCodeDetails ResetOpCodeDetails = new(OpCode.RES, AddressingMode.Implied, [Cycle.Load0, Cycle.SetAccumulator, Cycle.SetXRegister, Cycle.SetYRegister, Cycle.LoadFD, Cycle.SetStackPointer, Cycle.SetStatusRegisterInitial, Cycle.LoadResetVector]);
    private static readonly OpCodeDetails NmiOpCodeDetails = new(OpCode.NMI, AddressingMode.Implied, [Cycle.PushProgramCounter, Cycle.Dec2StackPointer, Cycle.PushStatusRegisterForInterrupt, Cycle.DecStackPointer, Cycle.SetStatusRegisterWithInterruptDisable, Cycle.Nop, Cycle.Nop, Cycle.LoadNMIVector]);
    private static readonly OpCodeDetails IrqOpCodeDetails = new(OpCode.IRQ, AddressingMode.Implied, [Cycle.PushProgramCounter, Cycle.Dec2StackPointer, Cycle.PushStatusRegisterForInterrupt, Cycle.DecStackPointer, Cycle.SetStatusRegisterWithInterruptDisable, Cycle.Nop, Cycle.LoadIRQVector]);

    private byte _cycle = (byte)(ResetOpCodeDetails.Cycles.Length - 1);
    private OpCodeDetails _opCode = ResetOpCodeDetails;
    private readonly byte[] _operand = new byte[2];
    private readonly Latch _nmiLatch = new();
    private readonly Latch _irqLatch = new();

    /// <inheritdoc/>
    public byte Accumulator { get; private set; }

    /// <inheritdoc/>
    public byte XRegister { get; private set; }

    /// <inheritdoc/>
    public byte YRegister { get; private set; }

    /// <inheritdoc/>
    public byte StackPointer { get; private set; } = 0xFD;

    /// <inheritdoc/>
    public ushort ProgramCounter { get; private set; }

    /// <inheritdoc/>
    public byte StatusRegister { get; private set; } = InitialStatus;

    /// <inheritdoc/>
    public void PerformCpuCycle()
    {
        Trigger1?.Invoke();

        var canExecute = FetchDecode();

        Trigger2?.Invoke();

        if (!canExecute) return;

        Execute();
    }

    private bool FetchDecode()
    {
        ushort incProgramCounter = 0;

        if (_cycle == 0)
        {
            Synchronise?.Invoke();

            if (!Reset)
            {
                _opCode = ResetOpCodeDetails;
                return true;
            }

            if (_nmiLatch.IsTriggered)
            {
                _opCode = NmiOpCodeDetails;
                _nmiLatch.Actioned = true;
                return true;
            }

            if (_irqLatch.IsTriggered)
            {
                _opCode = IrqOpCodeDetails;
                _irqLatch.Actioned = true;
                return true;
            }

            _opCode = OpCodeLookup.OpCodeLookupTable[Read.Invoke(ProgramCounter)];
            if (_irqLatch.Actioned)
            {
                _irqLatch.Clear();
            }
            ++incProgramCounter;
        }

        if (_opCode.Cycles[_cycle] == Cycle.Fetch || _opCode.Cycles[_cycle] == Cycle.Fetch2)
        {
            _operand[0] = Read.Invoke((ushort)(ProgramCounter + 1));
            ++incProgramCounter;
        }

        if (_opCode.Cycles[_cycle] == Cycle.Fetch2)
        {
            _operand[1] = Read.Invoke((ushort)(ProgramCounter + 2));
            ++incProgramCounter;
        }

        if (!Ready && incProgramCounter > 0) return false;

        ProgramCounter += incProgramCounter;

        return true;
    }

    private void Execute()
    {
        ExecuteCycle(_opCode.Cycles[_cycle]);

        if (!Interrupt &&
            (StatusRegister & (byte)StatusFlag.InterruptDisable) == 0 &&
            _cycle == _opCode.Cycles.Length &&
            !_nmiLatch.Triggered)
        {
            _irqLatch.Triggered = true;
        }

        if (_opCode.Cycles.Length <= _cycle)
        {
            _cycle = 0;
        }
    }

    /// <inheritdoc/>
    public event Callback? Trigger1;

    /// <inheritdoc/>
    public event Callback? Trigger2;

    /// <inheritdoc/>
    public bool Reset { get; set; } = true;

    /// <inheritdoc/>
    public bool NonMaskableInterrupt
    {
        get;
        set
        {
            if (field == true && value == false)
            {
                _nmiLatch.Triggered = true;
            }
            field = value;
        }
    } = true;

    /// <inheritdoc/>
    public bool Interrupt { get; set; } = true;

    /// <inheritdoc/>
    public bool Ready { get; set; } = true;

    /// <inheritdoc/>
    public event Callback? Synchronise;

    /// <inheritdoc/>
    public event ReadCallback Read = null!;

    /// <inheritdoc/>
    public event WriteCallback Write = null!;

    /// <inheritdoc/>
    public void SetOverflow()
    {
        StatusRegister |= (byte)StatusFlag.Overflow;
    }

    /// <inheritdoc/>
    public IRegisters Registers => this;
}
