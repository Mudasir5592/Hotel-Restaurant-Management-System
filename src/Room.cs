namespace HotelRestaurant;

public class Room
{
    private readonly List<Booking> bookings = new List<Booking>();

    public int RoomId { get; }
    public Hotel Hotel { get; }
    public string RoomNumber { get; }
    public decimal PricePerNight { get; private set; }
    public IReadOnlyList<Booking> Bookings => bookings.AsReadOnly();

    internal Room(int id, Hotel hotel, string number, decimal rate)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        if (number.Trim().Length > 10)
            throw new ArgumentException("Room numbers can have at most 10 characters.");
        RoomId = id;
        Hotel = hotel;
        RoomNumber = number.Trim();
        ChangeRate(rate);
    }

    public void ChangeRate(decimal rate)
    {
        if (rate <= 0 || rate > 99999999.99m || decimal.Round(rate, 2) != rate)
            throw new ArgumentException("Use a positive nightly rate with up to two decimal places.");
        PricePerNight = rate;
    }

    public bool IsAvailable(DateOnly arrival, DateOnly departure)
    {
        if (departure <= arrival)
            throw new ArgumentException("Check-out must be after check-in.");

        foreach (Booking stay in bookings)
        {
            // When one stay ends on the next arrival day, the dates do not overlap.
            if (arrival < stay.CheckOut && departure > stay.CheckIn)
                return false;
        }
        return true;
    }

    public Booking Reserve(int id, Guest guest, DateOnly arrival, DateOnly departure)
    {
        if (!IsAvailable(arrival, departure))
            throw new InvalidOperationException("This room is already booked for those dates.");
        if (bookings.Exists(stay => stay.BookingId == id))
            throw new InvalidOperationException("This booking ID already exists for this room.");

        Booking booking = new Booking(id, guest, this, arrival, departure);
        bookings.Add(booking);
        return booking;
    }
}
