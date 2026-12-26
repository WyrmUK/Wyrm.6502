namespace Wyrm._6502.Constants;

internal enum OpCodeImplied : byte
{
    BRK = 0,
    PHP = 8,
    CLC = 24,
    PLP = 40,
    SEC = 56,
    RTI = 64,
    PHA = 72,
    CLI = 88,
    RTS = 96,
    PLA = 104,
    SEI = 120,
    DEY = 136,
    TXA = 138,
    TYA = 152,
    TXS = 154,
    TAY = 168,
    TAX = 170,
    CLV = 184,
    TSX = 186,
    INY = 200,
    DEX = 202,
    CLD = 216,
    INX = 232,
    NOP = 234,
    SED = 248
}

internal enum OpCodeAccumulator : byte
{
    ASL = 10,
    ROL = 42,
    LSR = 74,
    ROR = 106
}

internal enum OpCodeNumber : byte
{
    ORA = 9,
    AND = 41,
    EOR = 73,
    ADC = 105,
    BIT = 137,
    LDY = 160,
    LDX = 162,
    LDA = 169,
    CPY = 192,
    CMP = 201,
    CPX = 224,
    SBC = 233
}

internal enum OpCodeAbsolute : byte
{
    ORA = 13,
    ASL = 14,
    JSR = 32,
    BIT = 44,
    AND = 45,
    ROL = 46,
    JMP = 76,
    EOR = 77,
    LSR = 78,
    ADC = 109,
    ROR = 110,
    STY = 140,
    STA = 141,
    STX = 142,
    LDY = 172,
    LDA = 173,
    LDX = 174,
    CPY = 204,
    CMP = 205,
    DEC = 206,
    CPX = 236,
    SBC = 237,
    INC = 238
}

internal enum OpCodeZeroPage : byte
{
    ORA = 5,
    ASL = 6,
    BIT = 36,
    AND = 37,
    ROL = 38,
    EOR = 69,
    LSR = 70,
    ADC = 101,
    ROR = 102,
    STY = 132,
    STA = 133,
    STX = 134,
    LDY = 164,
    LDA = 165,
    LDX = 166,
    CPY = 196,
    CMP = 197,
    DEC = 198,
    CPX = 228,
    SBC = 229,
    INC = 230
}

internal enum OpCodeRelative : byte
{
    BPL = 16,
    BMI = 48,
    BVC = 80,
    BVS = 112,
    BCC = 144,
    BCS = 176,
    BNE = 208,
    BEQ = 240
}

internal enum OpCodeAbsoluteIndirect : byte
{
    JMP = 108
}

internal enum OpCodeAbsoluteIndexedX : byte
{
    ORA = 29,
    ASL = 30,
    AND = 61,
    ROL = 62,
    EOR = 93,
    LSR = 94,
    ADC = 125,
    ROR = 126,
    STA = 157,
    LDY = 188,
    LDA = 189,
    CMP = 221,
    DEC = 222,
    SBC = 253,
    INC = 254
}

internal enum OpCodeAbsoluteIndexedY : byte
{
    ORA = 25,
    AND = 57,
    EOR = 89,
    ADC = 121,
    STA = 153,
    LDA = 185,
    LDX = 190,
    CMP = 217,
    SBC = 249
}

internal enum OpCodeZeroPageIndexedX : byte
{
    ORA = 21,
    ASL = 22,
    AND = 53,
    ROL = 54,
    EOR = 85,
    LSR = 86,
    ADC = 117,
    ROR = 118,
    STY = 148,
    STA = 149,
    LDY = 180,
    LDA = 181,
    CMP = 213,
    DEC = 214,
    SBC = 245,
    INC = 246
}

internal enum OpCodeZeroPageIndexedY : byte
{
    STX = 150,
    LDX = 182
}

internal enum OpCodeZeroPageIndexedXIndirect : byte
{
    ORA = 1,
    AND = 33,
    EOR = 65,
    ADC = 97,
    STA = 129,
    LDA = 161,
    CMP = 193,
    SBC = 225
}

internal enum OpCodeZeroPageIndirectIndexedY : byte
{
    ORA = 17,
    AND = 49,
    EOR = 81,
    ADC = 113,
    STA = 145,
    LDA = 177,
    CMP = 209,
    SBC = 241
}
