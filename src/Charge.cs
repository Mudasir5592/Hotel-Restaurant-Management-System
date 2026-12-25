namespace HotelRestaurant;

// Every type of charge must supply its own calculation.
public abstract class Charge
{
    public abstract decimal CalculateAmount();
}
