using Shouldly;

namespace Wyrm._6502.UnitTests;

public class RamTests
{
    [Fact]
    public void Constructor_Should_Set_Relevant_Properties()
    {
        Ram.AddressStart.ShouldBe(AddressStart);
        Ram.Size.ShouldBe(Size);
    }

    [Fact]
    public void Memory_Should_Be_Zero_Initially()
    {
        for (var offset = 0; offset < Size; ++offset)
        {
            Ram.Read((ushort)(AddressStart + offset))
                .ShouldBe((byte)0);
        }
    }

    [Fact]
    public void Read_Should_Read_What_Was_Written()
    {
        var address = (ushort)(AddressStart + 4);
        var value = (byte)123;
        Ram.Write(address, value);
        Ram.Read(address)
            .ShouldBe(value);
    }

    #region Test Data

    private static readonly ushort AddressStart = 0xF000;
    private static readonly ushort Size = 0x1000;

    private readonly Ram Ram = new(AddressStart, Size);

    #endregion
}
