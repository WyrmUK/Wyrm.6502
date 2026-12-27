using System.Reflection;
using Wyrm._6502.Constants;

namespace Wyrm._6502.UnitTests;

public class Emulator6502Tests
{
    [Fact]
    public void FunctionalTest_Should_Complete()
    {
        _memory = ReadResource("6502_functional_test.bin");
        InitialiseProgramCounter();
        var totalCycles = 0L;

        while (totalCycles < MaxCycles)
        {
            var pc = _emulator.ProgramCounter;
            totalCycles += ExecuteInstruction();
            if (pc == _emulator.ProgramCounter)
            {
                if (_emulator.ProgramCounter == SuccessAddress) return;

                var start = Math.Max(pc - 12, 0);
                var memory = Enumerable.Range(start, Math.Min((int)pc, 65534) - start + 2).Select(i => $"0x{_memory[i]:X2}");
                var memoryText = string.Join(" ", memory);
                throw new InvalidOperationException($"Failed during test {_memory[0x200]} at trap 0x{pc:X4}: {memoryText}");
            }
        }
        if (totalCycles >= MaxCycles)
        {
            throw new TimeoutException("Timed out.");
        }
    }

    #region Test Data

    private const long MaxCycles = 100_000_000_000;
    private const ushort SuccessAddress = 0x3469;

    private byte[] _memory = [];

    private readonly Emulator6502 _emulator;

    private static byte[] ReadResource(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream($"Wyrm._6502.UnitTests.Src.{name}");
        var buffer = new byte[stream!.Length];
        stream.ReadExactly(buffer);
        return buffer;
    }

    public Emulator6502Tests()
    {
        _emulator = new Emulator6502();
        _emulator.Read += Emulator_Read;
        _emulator.Write += Emulator_Write;
    }
    private byte Emulator_Read(ushort address) =>
        _memory[address];

    private void Emulator_Write(ushort address, byte value) =>
        _memory[address] = value;

    private void InitialiseProgramCounter()
    {
        byte[] result = [_memory[0xFFFC], _memory[0xFFFD]];
        _memory[0xFFFC] = 0;
        _memory[0xFFFD] = 4;
        _emulator.PerformCpuCycle();
        _memory[0xFFFC] = result[0];
        _memory[0xFFFD] = result[1];
    }

    private int ExecuteInstruction()
    {
        var opCode = _memory[_emulator.ProgramCounter];
        var opCodeDetails = OpCodeLookup.OpCodeLookupTable[opCode];
        var instructionCycles = opCodeDetails.Cycles.Length;
        var cycles = instructionCycles;
        while (cycles != 0)
        {
            _emulator.PerformCpuCycle();
            cycles = (byte)_emulator.GetType().GetField("_cycle", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(_emulator)!;
        }
        return instructionCycles;
    }

    #endregion
}
