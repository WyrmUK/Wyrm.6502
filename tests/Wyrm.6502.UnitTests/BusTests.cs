using Moq;
using Shouldly;
using Wyrm._6502.Events;

namespace Wyrm._6502.UnitTests;

public class BusTests
{
    [Fact]
    public void PerformCpuCycle_Should_Call_Emulator_And_Triggers()
    {
        Bus.PerformCpuCycle();

        _emulator.CpuCycles.ShouldBe(1);
        _trigger1.ShouldBeTrue();
        _trigger2.ShouldBeTrue();
        _synchronise.ShouldBeTrue();
    }

    [Fact]
    public void Read_Should_Read_From_Device()
    {
        const ushort address = 0xF000;
        const byte value = 0x12;
        SetupMocks(address, value, 0x0F, 0xF0);

        _emulator.ReadData(address).ShouldBe(value);
    }

    [Fact]
    public void Read_Should_Read_From_Multiple_Devices()
    {
        const ushort address = 0x8000;
        const byte value1 = 0x02;
        const byte value2 = 0x10;
        SetupMocks(address, 0xFF, value1, value2);

        _emulator.ReadData(address).ShouldBe((byte)(value1 | value2));
    }

    [Fact]
    public void Read_Should_Read_From_Single_Device()
    {
        const ushort address = 0x8001;
        const byte value1 = 0x02;
        const byte value2 = 0x10;
        SetupMocks(address, 0xFF, value1, value2);

        _emulator.ReadData(address).ShouldBe(value2);
    }

    [Theory]
    [InlineData((ushort)0)]
    [InlineData((ushort)0x1000)]
    public void Read_Should_Return_Zero_If_No_Device(ushort address)
    {
        SetupMocks(address, 0x80, 0x70, 0x0F);

        _emulator.ReadData(address).ShouldBe((byte)0);
    }

    [Fact]
    public void Read_Should_Write_To_Device()
    {
        const ushort address = 0xF000;
        const byte value = 0x12;

        _emulator.WriteData(address, value);

        _moqDevice1
            .Verify(x => x.Write(address, value), Times.Once);
        _moqDevice2
            .Verify(x => x.Write(It.IsAny<ushort>(), It.IsAny<byte>()), Times.Never);
        _moqDevice3
            .Verify(x => x.Write(It.IsAny<ushort>(), It.IsAny<byte>()), Times.Never);
    }

    [Fact]
    public void Write_Should_Write_To_Multiple_Devices()
    {
        const ushort address = 0x8000;
        const byte value = 0x12;

        _emulator.WriteData(address, value);

        _moqDevice1
            .Verify(x => x.Write(It.IsAny<ushort>(), It.IsAny<byte>()), Times.Never);
        _moqDevice2
            .Verify(x => x.Write(address, value), Times.Once);
        _moqDevice3
            .Verify(x => x.Write(address, value), Times.Once);
    }

    [Fact]
    public void Write_Should_Write_To_Single_Device()
    {
        const ushort address = 0x8001;
        const byte value = 0x12;

        _emulator.WriteData(address, value);

        _moqDevice1
            .Verify(x => x.Write(It.IsAny<ushort>(), It.IsAny<byte>()), Times.Never);
        _moqDevice2
            .Verify(x => x.Write(It.IsAny<ushort>(), It.IsAny<byte>()), Times.Never);
        _moqDevice3
            .Verify(x => x.Write(address, value), Times.Once);
    }

    [Theory]
    [InlineData((ushort)0)]
    [InlineData((ushort)0x1000)]
    public void Read_Should_Not_Write_No_Device(ushort address)
    {
        _emulator.WriteData(address, 0);

        _moqDevice1
            .Verify(x => x.Write(It.IsAny<ushort>(), It.IsAny<byte>()), Times.Never);
        _moqDevice2
            .Verify(x => x.Write(It.IsAny<ushort>(), It.IsAny<byte>()), Times.Never);
        _moqDevice3
            .Verify(x => x.Write(It.IsAny<ushort>(), It.IsAny<byte>()), Times.Never);
    }

    [Fact]
    public void Dispose_Should_Unbind_Events()
    {
        Bus.Dispose();
        Bus.PerformCpuCycle();
        _controlDevice1.ToggleReset();
        _controlDevice1.ToggleNonMaskableInterrupt();
        _controlDevice1.ToggleInterrupt();
        _controlDevice1.ToggleReady();

        _trigger1.ShouldBeFalse();
        _trigger2.ShouldBeFalse();
        _synchronise.ShouldBeFalse();
        _emulator.Reset.ShouldBeTrue();
        _emulator.NonMaskableInterrupt.ShouldBeTrue();
        _emulator.Interrupt.ShouldBeTrue();
        _emulator.Ready.ShouldBeTrue();
    }

    [Theory]
    [MemberData(nameof(ToggleData))]
    public void ResetEvent_Should_Set_Reset(bool toggle1, bool? toggle2, bool expected)
    {
        ControlTest(toggle1, toggle2, c => c.ToggleReset());

        _emulator.Reset.ShouldBe(expected);
    }

    [Theory]
    [MemberData(nameof(ToggleData))]
    public void NonMaskableInterruptEvent_Should_Set_NonMaskableInterrupt(bool toggle1, bool? toggle2, bool expected)
    {
        ControlTest(toggle1, toggle2, c => c.ToggleNonMaskableInterrupt());

        _emulator.NonMaskableInterrupt.ShouldBe(expected);
    }

    [Theory]
    [MemberData(nameof(ToggleData))]
    public void InterruptEvent_Should_Set_Interrupt(bool toggle1, bool? toggle2, bool expected)
    {
        ControlTest(toggle1, toggle2, c => c.ToggleInterrupt());

        _emulator.Interrupt.ShouldBe(expected);
    }

    [Theory]
    [MemberData(nameof(ToggleData))]
    public void ReadyEvent_Should_Set_Ready(bool toggle1, bool? toggle2, bool expected)
    {
        ControlTest(toggle1, toggle2, c => c.ToggleReady());

        _emulator.Ready.ShouldBe(expected);
    }

    #region Test Data

    private readonly FakeEmulator _emulator = new();
    private readonly Mock<IDevice> _moqDevice1 = new();
    private readonly Mock<IDevice> _moqDevice2 = new();
    private readonly Mock<IDevice> _moqDevice3 = new();
    private readonly FakeController _controlDevice1 = new();
    private readonly FakeController _controlDevice2 = new();

    private bool _trigger1;
    private bool _trigger2;
    private bool _synchronise;

    private readonly Bus Bus;

    public BusTests()
    {
        InitialiseMocks();
        Bus = new(_emulator, [_moqDevice1.Object, _moqDevice2.Object, _moqDevice3.Object, _controlDevice1, _controlDevice2]);
    }

    private void InitialiseMocks()
    {
        _moqDevice1
            .Setup(x => x.AddressStart)
            .Returns(0xF000);
        _moqDevice1
            .Setup(x => x.Size)
            .Returns(0x1000);
        _moqDevice1.As<ISynchronise>()
            .Setup(x => x.Synchronise())
            .Callback(() => _synchronise = true);

        _moqDevice2
            .Setup(x => x.AddressStart)
            .Returns(0x8000);
        _moqDevice2
            .Setup(x => x.Size)
            .Returns(1);
        _moqDevice2.As<ITrigger1>()
            .Setup(x => x.Trigger1())
            .Callback(() => _trigger1 = true);

        _moqDevice3
            .Setup(x => x.AddressStart)
            .Returns(0x8000);
        _moqDevice3
            .Setup(x => x.Size)
            .Returns(10);
        _moqDevice3.As<ITrigger2>()
            .Setup(x => x.Trigger2())
            .Callback(() => _trigger2 = true);
    }

    private void SetupMocks(ushort address, byte value1, byte value2, byte value3)
    {
        _moqDevice1
            .Setup(x => x.Read(address))
            .Returns(value1);
        _moqDevice2
            .Setup(x => x.Read(address))
            .Returns(value2);
        _moqDevice3
            .Setup(x => x.Read(address))
            .Returns(value3);
    }

    public static readonly TheoryData<bool, bool?, bool> ToggleData = new()
    {
        { false, null, false },
        { true, null, true },
        { false, false, false },
        { true, false, false },
        { false, true, false },
        { true, true, true }
    };

    private void ControlTest(bool toggle1, bool? toggle2, Action<FakeController> toggle)
    {
        toggle(_controlDevice1);
        if (toggle2.HasValue)
        {
            toggle(_controlDevice2);
            if (toggle2.Value)
            {
                toggle(_controlDevice2);
            }
        }
        if (toggle1)
        {
            toggle(_controlDevice1);
        }
    }

    #endregion

    #region Test Class

    private class FakeEmulator : IEmulator6502
    {
        public int CpuCycles { get; private set; }

        public void PerformCpuCycle()
        {
            Trigger1?.Invoke();
            Synchronise?.Invoke();
            ++CpuCycles;
            Trigger2?.Invoke();
        }

        public byte ReadData(ushort address) => Read.Invoke(address);
        public void WriteData(ushort address, byte value) => Write.Invoke(address, value);

        public event ReadCallback Read = null!;
        public event WriteCallback Write = null!;

        public bool Reset { get; set; } = true;
        public bool NonMaskableInterrupt { get; set; } = true;
        public bool Interrupt { get; set; } = true;
        public bool Ready { get; set; } = true;

        #region Unused

        public IRegisters Registers => throw new NotImplementedException();

#pragma warning disable CS0067
        public event Callback? Trigger1;
        public event Callback? Trigger2;
        public event Callback? Synchronise;
#pragma warning restore CS0067

        public void SetOverflow()
        {
            throw new NotImplementedException();
        }

        #endregion
    }

    private class FakeController : ControlDevice
    {
        public override ushort AddressStart => 0;

        public override ushort Size => 0;

        public override byte Read(ushort address) => 0;

        public override void Write(ushort address, byte value)
        {
        }

        public void ToggleReset() => Reset = !Reset;

        public void ToggleNonMaskableInterrupt() => NonMaskableInterrupt = !NonMaskableInterrupt;

        public void ToggleInterrupt() => Interrupt = !Interrupt;

        public void ToggleReady() => Ready = !Ready;
    }

    #endregion
}
