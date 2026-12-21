# Wyrm.6502
A software NMOS 6502 emulator.

## Getting started
Instantiate the Bus class passing in an emulator instance and device instances.

Note: The 6502 requires a ROM device at the top most page (0xFF00 - 0xFFFF) to read Reset/NMI/IRQ vectors from and should contain valid opcodes/operands to be run.
It also needs a RAM device in at least the first two pages (0x0000 - 0x01FF) for the Zero Page and Stack.

Periodically call the PerformCpuCycle method on the emulator instance.
