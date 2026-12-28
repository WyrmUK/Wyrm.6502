# Wyrm.6502
A software NMOS 6502 emulator.

## Getting started
Instantiate the Bus class passing in an emulator instance and device instances.

Note: The 6502 requires a ROM device at the top most page (0xFF00 - 0xFFFF) to read Reset/NMI/IRQ vectors from and should contain valid opcodes/operands to be run.

It also needs a RAM device in at least the first two pages (0x0000 - 0x01FF) for the Zero Page and Stack.

Periodically call the PerformCpuCycle method on the bus instance.

## Dependency Injection
The IBus, IEmulator6502, and IDevice instances should all be the same lifespan.

Considerating should be taken for the audience. For single-user applications, singleton instances will suffice. For Blazor Server based applications you would want scoped instances. For a web-site you would ideally need to cache the instances per user.

```csharp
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

### IDevice

#### ITrigger1

#### ITrigger2

#### ISynchronise

### IEmulator6502
