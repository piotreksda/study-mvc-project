using System.ComponentModel.DataAnnotations;

namespace Mvc.Booker.Models;

public class Service
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Range(0, 10000)]
    public decimal Price { get; set; }

    public List<TimeSlot> TimeSlots { get; set; } = new();
    public List<Reservation> Reservations { get; set; } = new();
}
