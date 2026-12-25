namespace HotelRestaurant;

public class FoodCharge : Charge
{
    private readonly FoodOrder order;

    public FoodCharge(FoodOrder order)
    {
        this.order = order;
    }

    public override decimal CalculateAmount()
    {
        decimal amount = 0;
        foreach (OrderItem line in order.Items)
            amount += line.LineTotal();
        return amount;
    }
}
