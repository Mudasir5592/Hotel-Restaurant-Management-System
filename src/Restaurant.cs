namespace HotelRestaurant;

public class Restaurant
{
    private readonly List<MenuItem> menu = new List<MenuItem>();

    public int RestaurantId { get; }
    public Hotel Hotel { get; }
    public string RestaurantName { get; }
    public IReadOnlyList<MenuItem> Menu => menu.AsReadOnly();

    internal Restaurant(int id, Hotel hotel, string name)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (name.Trim().Length > 100)
            throw new ArgumentException("Use at most 100 characters for the restaurant name.");
        RestaurantId = id;
        Hotel = hotel;
        RestaurantName = name.Trim();
    }

    public MenuItem AddMenuItem(int id, string name, decimal price)
    {
        if (menu.Exists(item => item.ItemId == id))
            throw new InvalidOperationException("This menu ID is already in use.");
        MenuItem item = new MenuItem(id, this, name, price);
        menu.Add(item);
        return item;
    }
}
