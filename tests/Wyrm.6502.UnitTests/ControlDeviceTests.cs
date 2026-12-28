using Shouldly;

namespace Wyrm._6502.UnitTests;

public class ControlDeviceTests
{
    [Fact]
    public void Reset_Should_Callback()
    {
        var called = false;
        _controlDevice.ResetEvent += ResetEvent;
        _controlDevice.ToggleReset();

        _controlDevice.Reset.ShouldBeFalse();
        called.ShouldBeTrue();
        return;

        void ResetEvent()
        {
            called = true;
        }
    }

    [Fact]
    public void NonMaskableInterrupt_Should_Callback()
    {
        var called = false;
        _controlDevice.NonMaskableInterruptEvent += NonMaskableInterruptEvent;
        _controlDevice.ToggleNonMaskableInterrupt();

        _controlDevice.NonMaskableInterrupt.ShouldBeFalse();
        called.ShouldBeTrue();
        return;

        void NonMaskableInterruptEvent()
        {
            called = true;
        }
    }

    [Fact]
    public void Interrupt_Should_Callback()
    {
        var called = false;
        _controlDevice.InterruptEvent += InterruptEvent;
        _controlDevice.ToggleInterrupt();

        _controlDevice.Interrupt.ShouldBeFalse();
        called.ShouldBeTrue();
        return;

        void InterruptEvent()
        {
            called = true;
        }
    }

    [Fact]
    public void Ready_Should_Callback()
    {
        var called = false;
        _controlDevice.ReadyEvent += ReadyEvent;
        _controlDevice.ToggleReady();

        _controlDevice.Ready.ShouldBeFalse();
        called.ShouldBeTrue();
        return;

        void ReadyEvent()
        {
            called = true;
        }
    }

    #region Test Data

    private readonly FakeController _controlDevice = new();

    #endregion

    #region Test Class

    private class FakeController : ControlDevice
    {
        public override ushort AddressStart => 0x9000;

        public override ushort Size => 1;

        public override byte Read(ushort address)
        {
            throw new ArgumentException("Bad address.");
        }

        public override void Write(ushort address, byte value)
        {
            throw new ArgumentException("Bad address.");
        }

        public void ToggleReset() => Reset = !Reset;
        public void ToggleNonMaskableInterrupt() => NonMaskableInterrupt = !NonMaskableInterrupt;
        public void ToggleInterrupt() => Interrupt = !Interrupt;
        public void ToggleReady() => Ready = !Ready;
    }

    #endregion
}
