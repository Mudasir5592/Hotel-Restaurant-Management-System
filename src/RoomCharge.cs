namespace HotelRestaurant;

public class RoomCharge : Charge
{
    private readonly Booking booking;

    public RoomCharge(Booking booking)
    {
        this.booking = booking;
    }

    public override decimal CalculateAmount()
    {
        return booking.Nights() * booking.BookedRate;
    }
}
