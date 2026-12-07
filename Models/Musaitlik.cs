namespace VetKlinik.Models;

// Hekimin haftalık çalışma aralığı. Örnek: Pazartesi 09:00 - 17:00.
// Randevu ancak bu aralıklardan birinin içine düşerse alınabilir.
public class Musaitlik
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public DayOfWeek Gun { get; set; }
    public TimeOnly BaslangicSaati { get; set; }
    public TimeOnly BitisSaati { get; set; }
}
