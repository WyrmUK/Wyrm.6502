namespace Wyrm._6502.Models;

internal class Latch
{
    public bool Triggered { get; set; }
    public bool Actioned { get; set; }
    public bool IsTriggered => Triggered && !Actioned;
    public void Clear()
    {
        Triggered = false;
        Actioned = false;
    }
}
