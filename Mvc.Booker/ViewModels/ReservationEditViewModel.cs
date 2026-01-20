using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Mvc.Booker.ViewModels;

public class ReservationEditViewModel
{
    public int Id { get; set; }

    [Required]
    public int ServiceId { get; set; }

    [Required]
    public int TimeSlotId { get; set; }

    public IEnumerable<SelectListItem> Services { get; set; } = Enumerable.Empty<SelectListItem>();
    public IEnumerable<SelectListItem> TimeSlots { get; set; } = Enumerable.Empty<SelectListItem>();
}
