using Wyrm._6502.Constants;

namespace Wyrm._6502;

public partial class Emulator6502
{
    private const byte InitialStatus = (byte)StatusFlag.Unused | (byte)StatusFlag.InterruptDisable;
    private const byte BreakFlag = (byte)StatusFlag.Unused | (byte)StatusFlag.Break;
    private const byte BreakMask = unchecked((byte)~BreakFlag);
    private const byte NoBreakMask = (byte)~StatusFlag.Break;
    private const byte CarryMask = (byte)~StatusFlag.Carry;
    private const byte NegativeMask = (byte)~StatusFlag.Negative;
    private const byte ZeroMask = (byte)~StatusFlag.Zero;
    private const byte InterruptDisableMask = (byte)~StatusFlag.InterruptDisable;
    private const byte OverflowMask = (byte)~StatusFlag.Overflow;
    private const byte DecimalModeMask = (byte)~StatusFlag.DecimalMode;
    private const ushort StackOffset = 0x100;

    private byte _transfer;
    private byte _transferHi;
    private ushort _address;

    private void ExecuteCycle(Cycle cycle)
    {
        switch (cycle)
        {
            case Cycle.LoadResetVector:
                _transfer = Read.Invoke(0xFFFC);
                _transferHi = Read.Invoke(0xFFFD);
                ProgramCounter = (ushort)((_transferHi << 8) + _transfer);
                if (!Ready) return;
                break;
            case Cycle.LoadNMIVector:
                _transfer = Read.Invoke(0xFFFA);
                _transferHi = Read.Invoke(0xFFFB);
                ProgramCounter = (ushort)((_transferHi << 8) + _transfer);
                if (!Ready) return;
                break;
            case Cycle.LoadIRQVector:
                _transfer = Read.Invoke(0xFFFE);
                _transferHi = Read.Invoke(0xFFFF);
                ProgramCounter = (ushort)((_transferHi << 8) + _transfer);
                if (!Ready) return;
                break;
            case Cycle.Nop:
                break;
            case Cycle.Load0:
                _transfer = 0;
                break;
            case Cycle.LoadFD:
                _transfer = 0xFD;
                break;
            case Cycle.Fetch:
                _transfer = _operand[0];
                break;
            case Cycle.Fetch2:
                _transfer = _operand[0];
                _transferHi = _operand[1];
                break;
            case Cycle.Increment:
                _transfer = SetNZFlags((byte)(_transfer + 1));
                break;
            case Cycle.Decrement:
                _transfer = SetNZFlags((byte)(_transfer - 1));
                break;
            case Cycle.GetAccumulator:
                _transfer = Accumulator;
                break;
            case Cycle.SetAccumulator:
                Accumulator = _transfer;
                break;
            case Cycle.SetAccumulatorWithFlags:
                Accumulator = SetNZFlags(_transfer);
                break;
            case Cycle.AddAccumulatorWithCarry:
                {
                    int add;
                    if ((StatusRegister & (byte)StatusFlag.DecimalMode) == 0)
                    {
                        add = SetCFlag(Accumulator + _transfer + (StatusRegister & (byte)StatusFlag.Carry), 0xFF);
                    }
                    else
                    {
                        add = (Accumulator & 0x0F) + (_transfer & 0x0F) + (StatusRegister & (byte)StatusFlag.Carry);
                        if (add > 9)
                        {
                            add += 0x06;
                        }
                        add = SetCFlag((Accumulator & 0xF0) + (_transfer & 0xF0) + add, 0x99);
                        if (add > 0x99)
                        {
                            add += 0x60;
                        }
                    }
                    Accumulator = SetNZFlags(SetVFlag(Accumulator, _transfer, (byte)add));
                }
                break;
            case Cycle.SubAccumulatorWithBorrow:
                {
                    int sub;
                    if ((StatusRegister & (byte)StatusFlag.DecimalMode) == 0)
                    {
                        sub = SetCFlag(Accumulator - _transfer - (1 - (StatusRegister & (byte)StatusFlag.Carry)), -1);
                    }
                    else
                    {
                        sub = (Accumulator & 0x0F) - (_transfer & 0x0F) - (1 - (StatusRegister & (byte)StatusFlag.Carry));
                        if (sub < 0)
                        {
                            sub -= 6;
                        }
                        sub = SetCFlag((Accumulator & 0xF0) - (_transfer & 0xF0) + sub, -1);
                        if (sub < 0)
                        {
                            sub -= 0x60;
                        }
                    }
                    Accumulator = SetNZFlags(SetVFlag(Accumulator, (byte)(_transfer ^ 0xFF), (byte)sub));
                }
                break;
            case Cycle.AndAccumulator:
                Accumulator = SetNZFlags((byte)(Accumulator & _transfer));
                break;
            case Cycle.OrAccumulator:
                Accumulator = SetNZFlags((byte)(Accumulator | _transfer));
                break;
            case Cycle.ExorAccumulator:
                Accumulator = SetNZFlags((byte)(Accumulator ^ _transfer));
                break;
            case Cycle.BitTestWithFlags:
                SetBitFlags(_transfer);
                break;
            case Cycle.CmpAccumulator:
                _transfer = SetNZFlags((byte)SetCFlag(Accumulator - _transfer, -1));
                break;
            case Cycle.AslAccumulator:
                SetCFlag(Accumulator, (byte)0x80);
                Accumulator <<= 1;
                _transfer = Accumulator;
                break;
            case Cycle.Asl:
                SetCFlag(_transfer, (byte)0x80);
                _transfer <<= 1;
                break;
            case Cycle.LsrAccumulator:
                SetCFlag(Accumulator, (byte)0x01);
                Accumulator >>= 1;
                _transfer = Accumulator;
                break;
            case Cycle.Lsr:
                SetCFlag(_transfer, (byte)0x01);
                _transfer >>= 1;
                break;
            case Cycle.RolAccumulator:
                Accumulator = RolCFlag(Accumulator, (byte)(StatusRegister & (byte)StatusFlag.Carry));
                _transfer = Accumulator;
                break;
            case Cycle.Rol:
                _transfer = RolCFlag(_transfer, (byte)(StatusRegister & (byte)StatusFlag.Carry));
                break;
            case Cycle.RorAccumulator:
                Accumulator = RorCFlag(Accumulator, (byte)(StatusRegister & (byte)StatusFlag.Carry));
                _transfer = Accumulator;
                break;
            case Cycle.Ror:
                _transfer = RorCFlag(_transfer, (byte)(StatusRegister & (byte)StatusFlag.Carry));
                break;
            case Cycle.GetXRegister:
                _transfer = XRegister;
                break;
            case Cycle.SetXRegister:
                XRegister = _transfer;
                break;
            case Cycle.SetXRegisterWithFlags:
                XRegister = SetNZFlags(_transfer);
                break;
            case Cycle.IncXRegister:
                _transfer = (byte)(XRegister + 1);
                XRegister = _transfer;
                break;
            case Cycle.DecXRegister:
                _transfer = (byte)(XRegister - 1);
                XRegister = _transfer;
                break;
            case Cycle.CmpXRegister:
                _transfer = SetNZFlags((byte)SetCFlag(XRegister - _transfer, -1));
                break;
            case Cycle.GetYRegister:
                _transfer = YRegister;
                break;
            case Cycle.SetYRegister:
                YRegister = _transfer;
                break;
            case Cycle.SetYRegisterWithFlags:
                YRegister = SetNZFlags(_transfer);
                break;
            case Cycle.IncYRegister:
                _transfer = (byte)(YRegister + 1);
                YRegister = _transfer;
                break;
            case Cycle.DecYRegister:
                _transfer = (byte)(YRegister - 1);
                YRegister = _transfer;
                break;
            case Cycle.CmpYRegister:
                _transfer = SetNZFlags((byte)SetCFlag(YRegister - _transfer, -1));
                break;
            case Cycle.SetStatusRegister:
                StatusRegister = _transfer;
                break;
            case Cycle.SetStatusRegisterInitial:
                StatusRegister = InitialStatus;
                break;
            case Cycle.SetNZFlags:
                SetNZFlags(_transfer);
                break;
            case Cycle.MaskWithStatusRegister:
                _transfer = (byte)((_transfer & BreakMask) | (StatusRegister & BreakFlag));
                break;
            case Cycle.GetStatusRegisterForPush:
                _transfer = (byte)(StatusRegister | BreakFlag);
                break;
            case Cycle.GetStatusRegisterWithNoCarry:
                _transfer = (byte)(StatusRegister & CarryMask);
                break;
            case Cycle.GetStatusRegisterWithCarry:
                _transfer = (byte)(StatusRegister | (byte)StatusFlag.Carry);
                break;
            case Cycle.GetStatusRegisterWithNoInterruptDisable:
                _transfer = (byte)(StatusRegister & InterruptDisableMask);
                break;
            case Cycle.GetStatusRegisterWithInterruptDisable:
                _transfer = (byte)(StatusRegister | (byte)StatusFlag.InterruptDisable);
                break;
            case Cycle.GetStatusRegisterWithNoOverflow:
                _transfer = (byte)(StatusRegister & OverflowMask);
                break;
            case Cycle.GetStatusRegisterWithNoDecimalMode:
                _transfer = (byte)(StatusRegister & DecimalModeMask);
                break;
            case Cycle.GetStatusRegisterWithDecimalMode:
                _transfer = (byte)(StatusRegister | (byte)StatusFlag.DecimalMode);
                break;
            case Cycle.SetStatusRegisterWithInterruptDisable:
                StatusRegister |= (byte)StatusFlag.InterruptDisable;
                break;
            case Cycle.TestCarryClear:
                if ((StatusRegister & (byte)StatusFlag.Carry) != 0)
                {
                    _cycle = (byte)(_opCode.Cycles.Length - 1);
                }
                break;
            case Cycle.TestCarrySet:
                if ((StatusRegister & (byte)StatusFlag.Carry) == 0)
                {
                    _cycle = (byte)(_opCode.Cycles.Length - 1);
                }
                break;
            case Cycle.TestZeroClear:
                if ((StatusRegister & (byte)StatusFlag.Zero) != 0)
                {
                    _cycle = (byte)(_opCode.Cycles.Length - 1);
                }
                break;
            case Cycle.TestZeroSet:
                if ((StatusRegister & (byte)StatusFlag.Zero) == 0)
                {
                    _cycle = (byte)(_opCode.Cycles.Length - 1);
                }
                break;
            case Cycle.TestNegativeClear:
                if ((StatusRegister & (byte)StatusFlag.Negative) != 0)
                {
                    _cycle = (byte)(_opCode.Cycles.Length - 1);
                }
                break;
            case Cycle.TestNegativeSet:
                if ((StatusRegister & (byte)StatusFlag.Negative) == 0)
                {
                    _cycle = (byte)(_opCode.Cycles.Length - 1);
                }
                break;
            case Cycle.TestOverflowClear:
                if ((StatusRegister & (byte)StatusFlag.Overflow) != 0)
                {
                    _cycle = (byte)(_opCode.Cycles.Length - 1);
                }
                break;
            case Cycle.TestOverflowSet:
                if ((StatusRegister & (byte)StatusFlag.Overflow) == 0)
                {
                    _cycle = (byte)(_opCode.Cycles.Length - 1);
                }
                break;
            case Cycle.Push:
                Write.Invoke((ushort)(StackOffset + StackPointer), _transfer);
                break;
            case Cycle.PushProgramCounter:
                Write.Invoke((ushort)(StackOffset + StackPointer), (byte)(ProgramCounter >> 8));
                Write.Invoke((ushort)(StackOffset + StackPointer - 1), (byte)(ProgramCounter & 0xFF));
                break;
            case Cycle.PushStatusRegisterForBreak:
                Write.Invoke((ushort)(StackOffset + StackPointer), (byte)(StatusRegister | BreakFlag));
                break;
            case Cycle.PushStatusRegisterForInterrupt:
                Write.Invoke((ushort)(StackOffset + StackPointer), (byte)(StatusRegister & NoBreakMask | (byte)StatusFlag.Unused));
                break;
            case Cycle.Pull:
                _transfer = Read.Invoke((ushort)(StackOffset + StackPointer));
                if (!Ready) return;
                break;
            case Cycle.Pull2:
                _transfer = Read.Invoke((ushort)(StackOffset + StackPointer - 1));
                _transferHi = Read.Invoke((ushort)(StackOffset + StackPointer));
                if (!Ready) return;
                break;
            case Cycle.PullStatusRegisterForReturn:
                _transfer = (byte)((Read.Invoke((ushort)(StackOffset + StackPointer)) & BreakMask) | (StatusRegister & BreakFlag));
                if (!Ready) return;
                if (_nmiLatch.Actioned)
                {
                    _nmiLatch.Clear();
                }
                StatusRegister = _transfer;
                break;
            case Cycle.GetStackPointer:
                _transfer = StackPointer;
                break;
            case Cycle.SetStackPointer:
                StackPointer = _transfer;
                break;
            case Cycle.DecStackPointer:
                --StackPointer;
                break;
            case Cycle.Dec2StackPointer:
                StackPointer -= 2;
                break;
            case Cycle.IncStackPointer:
                ++StackPointer;
                break;
            case Cycle.Inc2StackPointer:
                StackPointer += 2;
                break;
            case Cycle.Branch:
                var branchTo = (ushort)(ProgramCounter + unchecked((sbyte)_operand[0]));
                if ((branchTo & 0xFF00) == (ProgramCounter & 0xFF00))
                {
                    ProgramCounter = branchTo;
                    ++_cycle;
                }
                break;
            case Cycle.BranchPage:
                ProgramCounter = (ushort)(ProgramCounter + unchecked((sbyte)_operand[0]));
                break;
            case Cycle.SetProgramCounterLo:
                ProgramCounter = (ushort)((ProgramCounter & 0xFF00) + _transfer);
                break;
            case Cycle.SetProgramCounterHi:
                ProgramCounter = (ushort)((ProgramCounter & 0x00FF) + (_transferHi << 8));
                break;
            case Cycle.DecProgramCounter:
                --ProgramCounter;
                break;
            case Cycle.IncProgramCounter:
                ++ProgramCounter;
                break;
            case Cycle.ReadAbs:
                _transfer = Read.Invoke((ushort)((_operand[1] << 8) + _operand[0]));
                if (!Ready) return;
                break;
            case Cycle.ReadAbsX:
                if ((_operand[0] + XRegister) < 0x100)
                {
                    _transfer = Read.Invoke((ushort)((_operand[1] << 8) + _operand[0] + XRegister));
                    if (!Ready) return;
                    ++_cycle;
                }
                break;
            case Cycle.ReadAbsXPage:
                _transfer = Read.Invoke((ushort)((_operand[1] << 8) + _operand[0] + XRegister));
                if (!Ready) return;
                break;
            case Cycle.ReadAbsY:
                if ((_operand[0] + YRegister) < 0x100)
                {
                    _transfer = Read.Invoke((ushort)((_operand[1] << 8) + _operand[0] + YRegister));
                    if (!Ready) return;
                    ++_cycle;
                }
                break;
            case Cycle.ReadAbsYPage:
                _transfer = Read.Invoke((ushort)((_operand[1] << 8) + _operand[0] + YRegister));
                if (!Ready) return;
                break;
            case Cycle.ReadZeroPage:
                _transfer = Read.Invoke(_operand[0]);
                if (!Ready) return;
                break;
            case Cycle.Read2ZeroPage:
                _transfer = Read.Invoke(_operand[0]);
                _transferHi = Read.Invoke((ushort)((_operand[0] + 1) % 256));
                if (!Ready) return;
                break;
            case Cycle.ReadZeroPageX:
                _transfer = Read.Invoke((ushort)((_operand[0] + XRegister) % 256));
                if (!Ready) return;
                break;
            case Cycle.ReadZeroPageXHi:
                _transferHi = Read.Invoke((ushort)((_operand[0] + XRegister + 1) % 256));
                if (!Ready) return;
                break;
            case Cycle.ReadZeroPageY:
                _transfer = Read.Invoke((ushort)((_operand[0] + YRegister) % 256));
                if (!Ready) return;
                break;
            case Cycle.SelectAddress:
                _address = (ushort)((_transferHi << 8) + _transfer);
                break;
            case Cycle.SelectAddressY:
                if ((_transfer + YRegister) < 0x100)
                {
                    _address = (ushort)((_transferHi << 8) + _transfer + YRegister);
                    ++_cycle;
                }
                break;
            case Cycle.SelectAddressYPage:
                _address = (ushort)((_transferHi << 8) + _transfer + YRegister);
                break;
            case Cycle.ReadAddress:
                _transfer = Read.Invoke(_address);
                if (!Ready) return;
                break;
            case Cycle.Read2WithBug:
                _transfer = Read.Invoke((ushort)((_operand[1] << 8) + _operand[0]));
                _transferHi = Read.Invoke((ushort)((_operand[1] << 8) + ((_operand[0] + 1) & 0xFF)));
                if (!Ready) return;
                break;
            case Cycle.WriteAbs:
                Write.Invoke((ushort)((_operand[1] << 8) + _operand[0]), _transfer);
                break;
            case Cycle.WriteAbsX:
                Write.Invoke((ushort)((_operand[1] << 8) + _operand[0] + XRegister), _transfer);
                break;
            case Cycle.WriteAbsY:
                Write.Invoke((ushort)((_operand[1] << 8) + _operand[0] + YRegister), _transfer);
                break;
            case Cycle.WriteZeroPage:
                Write.Invoke(_operand[0], _transfer);
                break;
            case Cycle.WriteZeroPageX:
                Write.Invoke((ushort)((_operand[0] + XRegister) % 256), _transfer);
                break;
            case Cycle.WriteZeroPageY:
                Write.Invoke((ushort)((_operand[0] + YRegister) % 256), _transfer);
                break;
            case Cycle.WriteAddress:
                Write.Invoke(_address, _transfer);
                break;
        }
        ++_cycle;
    }

    private byte SetNZFlags(byte value)
    {
        if (value == 0)
        {
            StatusRegister |= (byte)StatusFlag.Zero;
            StatusRegister &= NegativeMask;
        }
        else
        {
            StatusRegister &= ZeroMask;
            if ((value & 0x80) != 0)
            {
                StatusRegister |= (byte)StatusFlag.Negative;
            }
            else
            {
                StatusRegister &= NegativeMask;
            }
        }
        return value;
    }

    private int SetCFlag(int value, int cmp)
    {
        if (value > cmp)
        {
            StatusRegister |= (byte)StatusFlag.Carry;
        }
        else
        {
            StatusRegister &= CarryMask;
        }
        return value;
    }

    private void SetCFlag(byte value, byte mask)
    {
        if ((value & mask) == 0)
        {
            StatusRegister = (byte)(StatusRegister & CarryMask);
        }
        else
        {
            StatusRegister = (byte)(StatusRegister | (byte)StatusFlag.Carry);
        }
    }

    private byte RolCFlag(byte value, byte carry)
    {
        SetCFlag(value, (byte)0x80);
        value <<= 1;
        value += carry;
        return value;
    }

    private byte RorCFlag(byte value, byte carry)
    {
        SetCFlag(value, (byte)0x01);
        value >>= 1;
        value += (byte)(carry << 7);
        return value;
    }

    private byte SetVFlag(byte v1, byte v2, byte value)
    {
        if ((~(v1 ^ v2) & (v1 ^ value) & 0x80) == 0x80)
        {
            StatusRegister |= (byte)StatusFlag.Overflow;
        }
        else
        {
            StatusRegister &= OverflowMask;
        }
        return value;
    }

    private byte SetBitFlags(byte value)
    {
        if ((value & (byte)StatusFlag.Overflow) != 0)
        {
            StatusRegister |= (byte)StatusFlag.Overflow;
        }
        else
        {
            StatusRegister &= OverflowMask;
        }
        if ((value & (byte)StatusFlag.Negative) != 0)
        {
            StatusRegister |= (byte)StatusFlag.Negative;
        }
        else
        {
            StatusRegister &= NegativeMask;
        }
        if ((value & Accumulator) == 0)
        {
            StatusRegister |= (byte)StatusFlag.Zero;
        }
        else
        {
            StatusRegister &= ZeroMask;
        }
        return value;
    }
}
