namespace HotelRestaurant;

public class Invoice
{
    public int InvoiceId { get; }
    public Booking Booking { get; }
    public decimal Total { get; }
    public string PaymentStatus { get; private set; } = "Unpaid";

    internal Invoice(int id, Booking booking)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        InvoiceId = id;
        Booking = booking;

        // One room charge for the stay and one food charge per order.
        List<Charge> charges = new List<Charge>();
        charges.Add(new RoomCharge(booking));
        foreach (FoodOrder order in booking.Orders)
            charges.Add(new FoodCharge(order));

        // C# selects the matching override for each object.
        decimal amount = 0;
        foreach (Charge charge in charges)
            amount += charge.CalculateAmount();
        if (amount > 99999999.99m)
            throw new InvalidOperationException("The bill exceeds the database amount limit.");
        Total = amount;
    }

    public void MarkPaid()
    {
        PaymentStatus = "Paid";
    }
}
