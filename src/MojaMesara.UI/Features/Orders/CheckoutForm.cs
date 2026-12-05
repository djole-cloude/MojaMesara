using System.ComponentModel.DataAnnotations;

namespace MojaMesara.UI.Features.Orders;

/// <summary>
/// The checkout form's own fields. The pickup day and time are chosen from <see cref="PickupPlanner"/>'s
/// options and bound explicitly (see the time-input gotcha); the server checks every rule again.
/// </summary>
internal sealed class CheckoutForm
{
    [MaxLength(500, ErrorMessage = "Napomena može imati najviše 500 znakova.")]
    public string? Note { get; set; }
}
