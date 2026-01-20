using Mvc.Booker.Models;

namespace Mvc.Booker.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalReservations { get; set; }
    public int PendingReservations { get; set; }
    public int ApprovedReservations { get; set; }
    public int UpcomingSlots { get; set; }

    public List<Reservation> PendingList { get; set; } = new();
}
