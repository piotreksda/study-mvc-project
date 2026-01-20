using Mvc.Booker.Models;

namespace Mvc.Booker.ViewModels;

public class AdminCalendarViewModel
{
    public List<AdminCalendarDay> Days { get; set; } = new();
}

public class AdminCalendarDay
{
    public DateTime Date { get; set; }
    public List<AdminCalendarEntry> Entries { get; set; } = new();
}

public class AdminCalendarEntry
{
    public string ServiceName { get; set; } = string.Empty;
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public string StatusLabel { get; set; } = string.Empty;
    public string StatusClass { get; set; } = string.Empty;
    public string UserDisplay { get; set; } = string.Empty;
}
