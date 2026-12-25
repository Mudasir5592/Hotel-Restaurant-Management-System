namespace HotelRestaurant;

public class Booking
{
    private readonly List<FoodOrder> orders = new List<FoodOrder>();

    public int BookingId { get; }
    public Guest Guest { get; }
    public Room Room { get; }
    public DateOnly CheckIn { get; }
    public DateOnly CheckOut { get; }
    public decimal BookedRate { get; }
    public IReadOnlyList<FoodOrder> Orders => orders.AsReadOnly();
    public Invoice? Invoice { get; private set; }

    internal Booking(int id, Guest guest, Room room, DateOnly arrival, DateOnly departure)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        ArgumentNullException.ThrowIfNull(guest);
        BookingId = id;
        Guest = guest;
        Room = room;
        CheckIn = arrival;
        CheckOut = departure;
        BookedRate = room.PricePerNight;
    }

    public int Nights()
    {
        return CheckOut.DayNumber - CheckIn.DayNumber;
    }

    public bool IsActive(DateOnly day)
    {
        return CheckIn <= day && day < CheckOut && Invoice == null;
    }

    public FoodOrder StartOrder(int id, DateTime time, MenuItem firstItem, int quantity)
    {
        if (!IsActive(DateOnly.FromDateTime(time)))
            throw new InvalidOperationException("Food orders need an active stay.");
        if (orders.Exists(order => order.OrderId == id))
            throw new InvalidOperationException("That order ID already exists for this stay.");

        FoodOrder order = new FoodOrder(id, this, time);
        order.AddItem(firstItem, quantity); // Only store orders with a valid first line.
        orders.Add(order);
        return order;
    }

    public Invoice CreateInvoice(int id, DateOnly day)
    {
        if (Invoice != null)
            throw new InvalidOperationException("An invoice already exists for this stay.");
        if (day < CheckOut)
            throw new InvalidOperationException("Wait until the scheduled checkout date.");

        Invoice = new Invoice(id, this);
        return Invoice;
    }
}
