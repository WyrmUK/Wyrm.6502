using Shouldly;

namespace Wyrm._6502.UnitTests;

public class RomTests
{
    [Fact]
    public void Constructor_Should_Set_Relevant_Properties()
    {
        Rom.AddressStart.ShouldBe(AddressStart);
        Rom.Size.ShouldBe((ushort)RomContents.Length);
    }

    [Fact]
    public void Read_Should_Read_Data()
    {
        const ushort offset = 4;
        Rom.Read((ushort)(AddressStart + offset))
            .ShouldBe(RomContents[offset]);
    }

    [Fact]
    public void Write_Should_Not_Write()
    {
        Rom.Write((ushort)(AddressStart + 3), 0);
        RomContents.ShouldBeEquivalentTo(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 });
    }

    #region Test Data

    private static readonly ushort AddressStart = 0xF000;
    private static readonly byte[] RomContents = [1, 2, 3, 4, 5, 6, 7, 8];

    private readonly Rom Rom = new(AddressStart, RomContents);

    #endregion
}
