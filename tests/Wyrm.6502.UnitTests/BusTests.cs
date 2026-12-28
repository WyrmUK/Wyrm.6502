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

    #region Test Data

    private readonly Emulator _emulator = new();
    private readonly Mock<IDevice> _moqDevice1 = new();
    private readonly Mock<IDevice> _moqDevice2 = new();
    private readonly Mock<IDevice> _moqDevice3 = new();

    private bool _trigger1;
    private bool _trigger2;
    private bool _synchronise;

    private readonly Bus Bus;

    public BusTests()
    {
        InitialiseMocks();
        Bus = new(_emulator, [_moqDevice1.Object, _moqDevice2.Object, _moqDevice3.Object]);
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

    #endregion

    #region Test Class

    private class Emulator : IEmulator6502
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

        #region Unused

        public bool Reset { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
        public bool NonMaskableInterrupt { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
        public bool Interrupt { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }
        public bool Ready { get => throw new NotImplementedException(); set => throw new NotImplementedException(); }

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

    #endregion
}
