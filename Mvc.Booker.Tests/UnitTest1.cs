using System.ComponentModel.DataAnnotations;
using Mvc.Booker.Models;

namespace Mvc.Booker.Tests;

public class ModelTests
{
    [Fact]
    public void Service_requires_name_and_description()
    {
        var service = new Service { Name = "", Description = "", Price = 20 };

        var results = Validate(service);

        Assert.Contains(results, r => r.MemberNames.Contains(nameof(Service.Name)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(Service.Description)));
    }

    [Fact]
    public void Reservation_defaults_to_pending()
    {
        var reservation = new Reservation { ServiceId = 1, TimeSlotId = 1, UserId = "user-1" };

        Assert.Equal(ReservationStatus.Pending, reservation.Status);
    }

    [Fact]
    public void TimeSlot_is_active_by_default()
    {
        var slot = new TimeSlot();

        Assert.True(slot.IsActive);
    }

    private static List<ValidationResult> Validate(object instance)
    {
        var context = new ValidationContext(instance);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, context, results, true);
        return results;
    }
}
