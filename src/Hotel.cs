namespace HotelRestaurant;

public class Hotel
{
    private readonly List<Room> rooms = new List<Room>();

    public int HotelId { get; }
    public string HotelName { get; }
    public string Location { get; }
    public Restaurant Restaurant { get; }
    public IReadOnlyList<Room> Rooms => rooms.AsReadOnly();

    public Hotel(int id, string name, string location, int restaurantId, string restaurantName)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(location);
        if (name.Trim().Length > 100 || location.Trim().Length > 150)
            throw new ArgumentException("The hotel name or location is too long.");
        HotelId = id;
        HotelName = name.Trim();
        Location = location.Trim();
        Restaurant = new Restaurant(restaurantId, this, restaurantName);
    }

    public Room AddRoom(int id, string number, decimal rate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(number);
        foreach (Room room in rooms)
        {
            if (room.RoomId == id || room.RoomNumber.Equals(number.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("This room ID or number already exists.");
        }
        Room newRoom = new Room(id, this, number, rate);
        rooms.Add(newRoom);
        return newRoom;
    }
}
