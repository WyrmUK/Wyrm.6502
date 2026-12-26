using Wyrm._6502.Constants;

namespace Wyrm._6502.Models;

internal record OpCodeDetails(OpCode OpCode, AddressingMode AddressingMode, Cycle[] Cycles);
