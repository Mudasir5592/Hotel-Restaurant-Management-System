namespace HotelRestaurant;

public class MenuItem
{
    public int ItemId { get; }
    public Restaurant Restaurant { get; }
    public string ItemName { get; private set; } = "";
    public decimal Price { get; private set; }

    internal MenuItem(int id, Restaurant restaurant, string name, decimal price)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        ItemId = id;
        Restaurant = restaurant;
        UpdateItem(name, price);
    }

    public void UpdateItem(string name, decimal price)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (name.Trim().Length > 100)
            throw new ArgumentException("Use at most 100 characters for the item name.");
        if (price < 0 || price > 99999999.99m || decimal.Round(price, 2) != price)
            throw new ArgumentException("Use a non-negative price with up to two decimal places.");
        ItemName = name.Trim();
        Price = price;
    }
}
