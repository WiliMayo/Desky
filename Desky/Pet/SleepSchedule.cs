namespace Desky.Pet;

/// <summary>Horario en el que la mascota se va a dormir a una esquina.</summary>
public sealed class SleepSchedule
{
    public bool Enabled { get; set; }
    public TimeOnly Start { get; set; } = new(23, 0);
    public TimeOnly End { get; set; } = new(7, 0);
    public Corner Corner { get; set; } = Corner.BottomRight;

    /// <summary>¿Toca dormir a esta hora? Admite horarios que cruzan la medianoche (23:00–07:00).</summary>
    public bool IsBedtime(TimeOnly now)
    {
        if (!Enabled || Start == End) return false;
        return Start < End
            ? now >= Start && now < End
            : now >= Start || now < End;
    }
}
