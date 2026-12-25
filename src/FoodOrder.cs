namespace HotelRestaurant;

public class FoodOrder
{
    private readonly List<OrderItem> items = new List<OrderItem>();

    public int OrderId { get; }
    public Booking Booking { get; }
    public Restaurant Restaurant { get; }
    public DateTime OrderDate { get; }
    public IReadOnlyList<OrderItem> Items => items.AsReadOnly();

    internal FoodOrder(int id, Booking booking, DateTime time)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        OrderId = id;
        Booking = booking;
        Restaurant = booking.Room.Hotel.Restaurant;
        OrderDate = time;
    }

    public void AddItem(MenuItem item, int quantity)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        if (Booking.Invoice != null)
            throw new InvalidOperationException("This stay has been billed.");
        if (item.Restaurant != Restaurant)
            throw new InvalidOperationException("This item belongs to another restaurant.");

        // The database has one line per (Order_ID, Item_ID).
        foreach (OrderItem line in items)
        {
            if (line.Item.ItemId == item.ItemId)
            {
                if (line.UnitPrice != item.Price)
                    throw new InvalidOperationException("The price changed. Start a new order.");
                line.IncreaseQuantity(quantity);
                return;
            }
        }
        items.Add(new OrderItem(this, item, quantity));
    }
}
