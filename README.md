# Wyrm.6502
A software NMOS 6502 emulator.

## Getting started
Instantiate the Bus class passing in an emulator instance and device instances.

Note: The 6502 requires a ROM device at the top most page (0xFF00 - 0xFFFF) to read NMI/Reset/IRQ vectors from and should contain valid opcodes/operands to be run.

It also needs a RAM device in at least the first two pages (0x0000 - 0x00FF for the Zero Page and 0x0100 - 0x01FF for the Stack).

Periodically call the PerformCpuCycle method on the bus instance - typically by a 1MHz timer.

## Dependency Injection
The IBus, IEmulator6502, and IDevice instances should all be the same lifespan.

Consideration should be taken for the implementation. For single-user applications, singleton instances will suffice. For Blazor Server based applications you would want scoped instances. For a web-site you would ideally need to cache the instances per user so factories would be needed.

```csharp
...
byte[] romCode1 = ...
byte[] romCode2 = ...
...
Services.AddSingleton<IDevice>(_ => new Rom(0xF000, romCode1);
Services.AddSingleton<IDevice>(_ => new Rom(0xE000, romCode2);
Services.AddSingleton<IDevice>(_ => new Ram(0x0000, 0x0200);
...
Services.AddSingleton<IEmulator6502, Emulator6502>();
Services.AddSingleton<IBus, Bus>();
...
var bus = Provider.GetRequiredService<IBus>();
...
```

## Interface Details
### IBus
This is the main interface for the emulator system. This is implemented by the Bus class. The concrete emulator and devices are injected into it.

Devices should inherit from IDevice or ControlDevice, and optionally ITrigger1, ITrigger2, or ISynchronise.

You will typically call the PerformCpuCycle method on the bus via a timer that executes every 1 microsecond (1MHz).

| Method/Property | Description |
|:----------------|:------------|
| PerformCpuCycle() | Calls the equivalent method on the emulator. |

### IDevice
This is the basic interface for a device (e.g. Ram or Rom). This is implemented by the Ram and Rom classes.

Typically this is used to set the address/size of the device on the bus and perform reads and writes.

| Method/Property | Description |
|:----------------|:------------|
| AddressStart    | The lowest address that the device interacts with. |
| Size            | The size of the address space the device interacts with (0 for no interaction). |
| Read(ushort address) | Called to read the value of a byte at a specific address from the device. |
| Write(ushort address, byte value) | Called to write a byte to a specific address on the device. |

#### ControlDevice
This is an abstract base class for devices that need to use interrupts (including Reset and Ready). It derives from IDevice.

If your device needs to generate an interrupt or non-maskable interrupt then you should use this as a base class. The following properties are available to your device.

| Method/Property | Description |
|:----------------|:------------|
| Reset           | If set to false when the next opcode is fetched, then this will trigger a CPU reset. The reset sequence repeats while this is false.
| NonMaskableInterrupt | If set to false then a non-maskable interrupt will be triggered. If kept false then no more NMIs will be generated. |
| Interrupt       | If set to false for a CPU cycle then an interrupt will be triggered (if not disabled). Keep false to trigger another interrupt immediately. |
| Ready           | If set to false then the next read will be continually performed until set to true again. |

#### ITrigger1
This interface should be inherited and implemented by your device if you need a Trigger1 callback. This can be used to count cycles.

| Method/Property | Description |
|:----------------|:------------|
| Trigger1()      | Triggered when the CPU begins a cycle (before Fetch/Decode). |

#### ITrigger2
This interface should be inherited and implemented by your device if you need a Trigger2 callback. This can be used to count cycles.

| Method/Property | Description |
|:----------------|:------------|
| Trigger2()      | Triggered when the CPU is half-way through a cycle (before execute). |

#### ISynchronise
This interface should be inherited and implemented by your device if you need a Synchronise callback. This can be used to count opcode fetches.

| Method/Property | Description |
|:----------------|:------------|
| Synchronise()   | Triggered when the CPU is about to fetch a new opcode. |

### IEmulator6502
This is the main interface for the 6502 emulator. Typically you don't access this directly.

This is implemented by the Emulator6502 class.

| Method/Property | Description |
|:----------------|:------------|
| PerformCpuCycle() | When called the CPU performs a Fetch/Decode/Execute cycle. Different opcode take different numbers of cycles to complete. |
| Trigger1        | Triggered when the CPU begins a cycle (before Fetch/Decode). |
| Trigger2        | Triggered when the CPU is half-way through a cycle (before execute). |
| Reset           | If this is false when the next opcode is fetched, then a reset sequence is triggered. If kept false then the reset will continue to trigger. Set true to continue operation after the reset. |
| NonMaskableInterrupt | If this is set from true to false then a non-maskable interrupt is triggered. Another NMI won't be triggered until this is set true and set false again (edge-triggered). |
| Interrupt       | If this is set false for a CPU cycle then an interrupt will be triggered at the next opcode fetch. If kept false then another IRQ will occur after the current IRQ completes. This can be disabled by setting the DisableInterrupt flag of the Status Register using an SEI opcode. |
| Ready           | If this is set false then the CPU will continually perform the next Read until it is set true again. Used for debugging (or slow memory). |
| Synchronise     | Triggered before an opcode fetch. |
| Read            | Triggered to read a byte from a device at a specific address. If more than one device responds then the result is ORed. |
| Write           | Triggered to write a byte to a device at a specific address. Can write to multiple devices at the same address. |
| SetOverflow()   | Immediately sets the Overflow flag of the Status Register. |
| Registers       | Provides access to the 6502 registers for debugging purposes. |
