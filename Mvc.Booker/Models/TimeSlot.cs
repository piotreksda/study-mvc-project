using System.ComponentModel.DataAnnotations;

namespace Mvc.Booker.Models;

public class TimeSlot
{
    public int Id { get; set; }

    [Required]
    public int ServiceId { get; set; }

    public Service? Service { get; set; }

    [Required]
    public DateTime Start { get; set; }

    [Required]
    public DateTime End { get; set; }

    public bool IsActive { get; set; } = true;

    public List<Reservation> Reservations { get; set; } = new();
}
