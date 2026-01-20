using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Mvc.Booker.Models;

public class Reservation
{
    public int Id { get; set; }

    [Required]
    public int ServiceId { get; set; }

    public Service? Service { get; set; }

    [Required]
    public int TimeSlotId { get; set; }

    public TimeSlot? TimeSlot { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public IdentityUser? User { get; set; }

    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
