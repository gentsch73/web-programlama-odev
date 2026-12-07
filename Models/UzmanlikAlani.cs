namespace VetKlinik.Models;

// Küçük hayvan, egzotik hayvan, cerrahi, dermatoloji...
public class UzmanlikAlani
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";

    // Çoka-çok: bir alanda birden çok hekim olabilir.
    public List<Veteriner> Veterinerler { get; set; } = [];
}
