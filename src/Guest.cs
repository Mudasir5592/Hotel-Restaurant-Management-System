namespace HotelRestaurant;

public class Guest
{
    public int GuestId { get; }
    public string GuestName { get; private set; } = "";
    public string Phone { get; private set; } = "";

    public Guest(int id, string name, string phone)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(id);
        GuestId = id;
        UpdateDetails(name, phone);
    }

    public void UpdateDetails(string name, string phone)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(phone);
        if (name.Trim().Length > 100 || phone.Trim().Length > 20)
            throw new ArgumentException("Use at most 100 characters for the name and 20 for the phone.");
        GuestName = name.Trim();
        Phone = phone.Trim(); // Text preserves a leading zero.
    }
}
