namespace HotelRestaurant;

public class OrderItem
{
    public FoodOrder Order { get; }
    public MenuItem Item { get; }
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; }

    internal OrderItem(FoodOrder order, MenuItem item, int quantity)
    {
        Order = order;
        Item = item;
        UnitPrice = item.Price; // Keep the price charged on this line.
        IncreaseQuantity(quantity);
    }

    internal void IncreaseQuantity(int amount)
    {
        if (Order.Booking.Invoice != null)
            throw new InvalidOperationException("A billed line cannot change.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);
        if (amount > int.MaxValue - Quantity)
            throw new ArgumentException("Quantity is too large.");
        Quantity += amount;
    }

    public decimal LineTotal()
    {
        return UnitPrice * Quantity;
    }
}
