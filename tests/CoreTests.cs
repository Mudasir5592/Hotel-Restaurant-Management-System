namespace HotelRestaurant;

// Run with --test. These checks use only in-memory objects.
internal static class CoreTests
{
    private static int passed;
    private static int failed;

    private static void Check(string name, bool result)
    {
        if (result) passed++;
        else failed++;
        Console.WriteLine((result ? "PASS  " : "FAIL  ") + name);
    }

    private static void Reject<T>(string name, Action action) where T : Exception
    {
        try
        {
            action();
            Check(name, false);
        }
        catch (T)
        {
            Check(name, true);
        }
    }

    public static int Run()
    {
        passed = 0;
        failed = 0;
        Hotel hotel = new Hotel(1, "Example Hotel", "Lahore", 2, "Example Dining");
        Restaurant restaurant = hotel.Restaurant;
        Guest guest = new Guest(5, "Demo Guest", "00000000000");
        Room a = hotel.AddRoom(7, "104", 3000m);
        Room b = hotel.AddRoom(8, "105", 3500m);
        MenuItem meal = restaurant.AddMenuItem(11, "Meal", 450m);
        MenuItem drink = restaurant.AddMenuItem(12, "Drink", 100m);
        DateOnly start = new DateOnly(2026, 11, 20);
        DateOnly end = start.AddDays(2);
        DateTime lunch = new DateTime(2026, 11, 21, 13, 0, 0);

        Check("Hotel and restaurant refer to each other", restaurant.Hotel == hotel);
        Check("Leading phone zeros preserved", guest.Phone == "00000000000");
        guest.UpdateDetails("Sample Guest", "01234");
        Check("Guest updated", guest.GuestName == "Sample Guest" && guest.Phone == "01234");
        Reject<ArgumentException>("Blank phone", () => guest.UpdateDetails("Wrong", " "));
        Check("Invalid edit leaves guest unchanged", guest.GuestName == "Sample Guest");
        Reject<InvalidOperationException>("Duplicate room label", () => hotel.AddRoom(9, " 104 ", 100m));
        Reject<InvalidOperationException>("Duplicate room ID", () => hotel.AddRoom(7, "106", 100m));
        Reject<ArgumentException>("Zero room rate", () => a.ChangeRate(0));
        Reject<ArgumentException>("Fraction smaller than one paisa", () => a.ChangeRate(1.001m));
        Reject<ArgumentException>("Same day checkout", () => a.Reserve(1, guest, start, start));
        Reject<ArgumentException>("Reversed dates", () => a.Reserve(1, guest, end, start));

        Booking stay = a.Reserve(31, guest, start, end);
        Check("Two nights", stay.Nights() == 2);
        Check("Room ID and door number differ", stay.Room.RoomId == 7 && a.RoomNumber == "104");
        Reject<InvalidOperationException>("Partial overlap", () => a.Reserve(32, guest, start.AddDays(1), end.AddDays(1)));
        Check("Containing dates overlap", !a.IsAvailable(start.AddDays(-1), end.AddDays(1)));
        Check("Same dates overlap", !a.IsAvailable(start, end));
        Check("Earlier adjacent stay allowed", a.IsAvailable(start.AddDays(-1), start));
        Check("Next guest may arrive on checkout", a.IsAvailable(end, end.AddDays(1)));
        Check("Different room is free", b.IsAvailable(start, end));
        Check("Failed reservations add no rows", a.Bookings.Count == 1);
        Check("Active on arrival only until departure", stay.IsActive(start) && !stay.IsActive(end));
        Reject<InvalidOperationException>("Before arrival", () => stay.StartOrder(61, lunch.AddDays(-2), meal, 1));
        Reject<InvalidOperationException>("On checkout day", () => stay.StartOrder(61, lunch.AddDays(1), meal, 1));
        Reject<ArgumentException>("Zero first quantity", () => stay.StartOrder(61, lunch, meal, 0));
        Check("No empty food order saved", stay.Orders.Count == 0);
        Reject<ArgumentException>("Negative menu price", () => drink.UpdateItem("Drink", -1));
        Reject<InvalidOperationException>("Duplicate menu ID", () => restaurant.AddMenuItem(11, "Other", 1));

        FoodOrder first = stay.StartOrder(60, lunch, meal, 1);
        first.AddItem(meal, 1);
        first.AddItem(drink, 1);
        Check("Repeated item merged", first.Items.Count == 2 && first.Items[0].Quantity == 2);
        Check("Correct line amount", first.Items[0].LineTotal() == 900m);
        Reject<ArgumentException>("Negative extra quantity", () => first.AddItem(drink, -1));
        Reject<InvalidOperationException>("Duplicate order ID", () => stay.StartOrder(60, lunch, meal, 1));
        Hotel elsewhere = new Hotel(3, "Other", "Lahore", 4, "Other dining");
        MenuItem foreign = elsewhere.Restaurant.AddMenuItem(90, "Soup", 20m);
        Reject<InvalidOperationException>("Wrong restaurant", () => first.AddItem(foreign, 1));
        a.ChangeRate(5200m);
        meal.UpdateItem("Meal", 500m);
        Check("Booking keeps nightly price", stay.BookedRate == 3000m);
        Check("Line keeps sale price", first.Items[0].UnitPrice == 450m);
        Reject<InvalidOperationException>("Changed price requires new order", () => first.AddItem(meal, 1));

        Charge charge = new RoomCharge(stay);
        Check("Room override", charge.CalculateAmount() == 6000m);
        charge = new FoodCharge(first);
        Check("Food override", charge.CalculateAmount() == 1000m);
        Reject<InvalidOperationException>("Early invoice", () => stay.CreateInvoice(70, start));
        Invoice invoice = stay.CreateInvoice(70, end);
        Check("Room 104 total", invoice.Total == 7000m);
        Check("Unpaid by default", invoice.PaymentStatus == "Unpaid");
        invoice.MarkPaid();
        Check("Payment recorded", invoice.PaymentStatus == "Paid" && invoice.Total == 7000m);
        Reject<InvalidOperationException>("Duplicate invoice", () => stay.CreateInvoice(71, end));
        Reject<InvalidOperationException>("No orders after invoice", () => stay.StartOrder(62, lunch, meal, 1));
        Reject<InvalidOperationException>("No changes to billed order", () => first.AddItem(drink, 1));

        Booking next = a.Reserve(32, guest, end, end.AddDays(1));
        Check("New rate, room only", next.CreateInvoice(71, end.AddDays(1)).Total == 5200m);
        Booking extra = b.Reserve(33, guest, start, end);
        extra.StartOrder(62, lunch, meal, 1);
        extra.StartOrder(63, lunch.AddHours(4), drink, 2);
        Check("Two orders plus one room charge", extra.CreateInvoice(72, end).Total == 7700m);
        Check("Previous invoice unchanged", invoice.Total == 7000m);
        Check("Order line belongs to the right order", first.Items[0].Order == first);
        Reject<InvalidOperationException>("Billed line cannot change internally", () => first.Items[0].IncreaseQuantity(1));
        Reject<ArgumentException>("Hotel name too long", () => new Hotel(4, new string('X', 101), "Lahore", 7, "Dining"));
        Reject<ArgumentException>("Location too long", () => new Hotel(4, "Hotel", new string('X', 151), 7, "Dining"));
        Reject<ArgumentException>("Restaurant name too long", () => new Hotel(4, "Hotel", "Lahore", 7, new string('X', 101)));
        Reject<ArgumentException>("Long room number", () => hotel.AddRoom(10, "12345678901", 120m));
        Reject<ArgumentException>("Long phone", () => guest.UpdateDetails("Demo", new string('1', 21)));
        Reject<ArgumentException>("Menu label too long", () => drink.UpdateItem(new string('X', 101), 5m));
        Reject<ArgumentException>("Excess menu precision", () => drink.UpdateItem("Drink", 10.005m));
        Check("Rejected menu edits preserve price", drink.Price == 100m);
        Room highRate = hotel.AddRoom(9, "106", 99999999.99m);
        Booking largeBill = highRate.Reserve(34, guest, start, end);
        Reject<InvalidOperationException>("Total outside DECIMAL range", () => largeBill.CreateInvoice(73, end));
        Check("Failed checkout leaves no invoice", largeBill.Invoice == null);
        DateOnly leapDay = new DateOnly(2028, 2, 29);
        Booking leapStay = b.Reserve(35, guest, leapDay, leapDay.AddDays(1));
        MenuItem tea = restaurant.AddMenuItem(13, "Tea", 100.25m);
        leapStay.StartOrder(64, leapDay.ToDateTime(new TimeOnly(12, 0)), tea, 3);
        Check("Leap day and exact decimal bill", leapStay.CreateInvoice(74, leapDay.AddDays(1)).Total == 3800.75m);
        Console.WriteLine($"\n{passed} passed, {failed} failed");
        return failed == 0 ? 0 : 1;
    }
}
