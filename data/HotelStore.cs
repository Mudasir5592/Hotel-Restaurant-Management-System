using System.Data;
using MySqlConnector;

namespace HotelRestaurant;

// Boundaries between the forms and the nine MySQL tables.
internal class HotelStore
{
    private readonly string connection;
    public Hotel Hotel { get; }
    public string Database => new MySqlConnectionStringBuilder(connection).Database;

    public HotelStore(string connectionString)
    {
        connection = connectionString;
        using var db = new SqlSession(connection);
        DataRow row = db.One(@"SELECT h.Hotel_ID,h.Hotel_Name,h.Location,r.Restaurant_ID,r.Restaurant_Name
            FROM Hotel h JOIN Restaurant r ON h.Hotel_ID=r.Hotel_ID");
        Hotel = new Hotel((int)row[0], (string)row[1], (string)row[2], (int)row[3], (string)row[4]);
    }

    public DataTable Guests()
    {
        using var db = new SqlSession(connection);
        return db.Read("SELECT Guest_ID AS ID, Guest_Name AS Guest, Phone FROM Guest ORDER BY Guest_ID DESC");
    }

    public DataTable Rooms()
    {
        using var db = new SqlSession(connection);
        return db.Read("SELECT Room_ID AS ID, Room_Number AS Room, Price_Per_Night AS Rate FROM Room WHERE Hotel_ID=@p0 ORDER BY Room_Number", Hotel.HotelId);
    }

    public DataTable Menu()
    {
        using var db = new SqlSession(connection);
        return db.Read("SELECT Item_ID AS ID, Item_Name AS Item, Price FROM Menu_Item WHERE Restaurant_ID=@p0 ORDER BY Item_Name", Hotel.Restaurant.RestaurantId);
    }

    public int SaveGuest(int id, string name, string phone)
    {
        var guest = new Guest(id == 0 ? 1 : id, name, phone);
        if (!guest.Phone.Any(char.IsDigit) || guest.Phone.Any(c => !char.IsDigit(c) && !"+ -()".Contains(c)))
            throw new ArgumentException("Enter a phone number using digits, spaces, +, - or parentheses.");
        using var db = new SqlSession(connection, id != 0);
        if (id == 0)
            return db.Insert("INSERT INTO Guest(Guest_Name,Phone) VALUES(@p0,@p1)", guest.GuestName, guest.Phone);
        var saved = db.One("SELECT Guest_Name FROM Guest WHERE Guest_ID=@p0 FOR UPDATE", id);
        if ((string)saved[0] != guest.GuestName &&
            db.Read("SELECT 1 FROM Booking b JOIN Invoice i ON i.Booking_ID=b.Booking_ID WHERE b.Guest_ID=@p0 LIMIT 1", id).Rows.Count > 0)
            throw new InvalidOperationException("This name is on an invoice. Edit the phone number or add a new guest.");
        db.Update("UPDATE Guest SET Guest_Name=@p0, Phone=@p1 WHERE Guest_ID=@p2", guest.GuestName, guest.Phone, id);
        db.Commit();
        return id;
    }

    public int SaveRoom(int id, string number, decimal rate)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(number);
        var room = new Room(id == 0 ? 1 : id, Hotel, number, rate);
        using var db = new SqlSession(connection, id != 0);
        if (id == 0)
            return db.Insert("INSERT INTO Room(Hotel_ID,Room_Number,Price_Per_Night) VALUES(@p0,@p1,@p2)", Hotel.HotelId, room.RoomNumber, rate);
        var saved = db.One("SELECT Room_Number FROM Room WHERE Room_ID=@p0 FOR UPDATE", id);
        if ((string)saved[0] != room.RoomNumber &&
            db.Read("SELECT 1 FROM Booking b JOIN Invoice i ON i.Booking_ID=b.Booking_ID WHERE b.Room_ID=@p0 LIMIT 1", id).Rows.Count > 0)
            throw new InvalidOperationException("This room number is on an invoice. Edit the rate or add a new room.");
        db.Update("UPDATE Room SET Room_Number=@p0,Price_Per_Night=@p1 WHERE Room_ID=@p2 AND Hotel_ID=@p3", room.RoomNumber, rate, id, Hotel.HotelId);
        db.Commit();
        return id;
    }

    public int SaveItem(int id, string name, decimal price)
    {
        var item = new MenuItem(id == 0 ? 1 : id, Hotel.Restaurant, name, price);
        using var db = new SqlSession(connection, id != 0);
        int restaurant = Hotel.Restaurant.RestaurantId;
        if (id == 0)
            return db.Insert("INSERT INTO Menu_Item(Restaurant_ID,Item_Name,Price) VALUES(@p0,@p1,@p2)", restaurant, item.ItemName, price);
        var saved = db.One("SELECT Item_Name FROM Menu_Item WHERE Item_ID=@p0 FOR UPDATE", id);
        if ((string)saved[0] != item.ItemName &&
            db.Read("SELECT 1 FROM Order_Item WHERE Item_ID=@p0 LIMIT 1", id).Rows.Count > 0)
            throw new InvalidOperationException("This item is on an order. Edit the price or add a new item.");
        db.Update("UPDATE Menu_Item SET Item_Name=@p0,Price=@p1 WHERE Item_ID=@p2 AND Restaurant_ID=@p3", item.ItemName, price, id, restaurant);
        db.Commit();
        return id;
    }

    public DataTable Bookings(DateTime day)
    {
        using var db = new SqlSession(connection);
        return db.Read(@"SELECT b.Booking_ID AS ID,g.Guest_Name AS Guest,r.Room_Number AS Room,
            b.Check_In AS Arrival,b.Check_Out AS Departure,b.Booked_Rate AS Rate,
            CASE WHEN i.Invoice_ID IS NOT NULL THEN 'Billed' WHEN @p0 < b.Check_In THEN 'Upcoming'
            WHEN @p0 >= b.Check_Out THEN 'Due out' ELSE 'Active' END AS State
            FROM Booking b JOIN Guest g ON b.Guest_ID=g.Guest_ID JOIN Room r ON b.Room_ID=r.Room_ID
            LEFT JOIN Invoice i ON i.Booking_ID=b.Booking_ID ORDER BY b.Booking_ID DESC", day.Date);
    }

    public DataTable Available(DateTime arrival, DateTime departure)
    {
        if (arrival.Date >= departure.Date) throw new ArgumentException("Choose a departure after arrival.");
        using var db = new SqlSession(connection);
        return db.Read(@"SELECT r.Room_ID AS ID,r.Room_Number AS Room,r.Price_Per_Night AS Rate FROM Room r
            WHERE r.Hotel_ID=@p0 AND NOT EXISTS (SELECT 1 FROM Booking b WHERE b.Room_ID=r.Room_ID
            AND b.Check_In < @p2 AND b.Check_Out > @p1) ORDER BY r.Room_Number", Hotel.HotelId, arrival.Date, departure.Date);
    }

    public int Reserve(int guestId, int roomId, DateTime arrival, DateTime departure, decimal expectedRate)
    {
        using var db = new SqlSession(connection, true);
        // Serialize bookings for the same room, then check dates again while holding the lock.
        var row = db.One("SELECT Room_Number, Price_Per_Night FROM Room WHERE Room_ID=@p0 AND Hotel_ID=@p1 FOR UPDATE", roomId, Hotel.HotelId);
        var room = new Room(roomId, Hotel, (string)row[0], (decimal)row[1]);
        if (expectedRate != room.PricePerNight) throw new InvalidOperationException("The room rate changed. Check availability again.");
        var g = db.One("SELECT Guest_Name,Phone FROM Guest WHERE Guest_ID=@p0", guestId);
        var guest = new Guest(guestId, (string)g[0], (string)g[1]);
        if (db.Read("SELECT Booking_ID FROM Booking WHERE Room_ID=@p0 AND Check_In < @p2 AND Check_Out > @p1 LIMIT 1",
                    roomId, arrival.Date, departure.Date).Rows.Count > 0)
            throw new InvalidOperationException("That room is booked for these dates.");
        var stay = room.Reserve(1, guest, DateOnly.FromDateTime(arrival), DateOnly.FromDateTime(departure));
        if (new RoomCharge(stay).CalculateAmount()>99999999.99m)
            throw new InvalidOperationException("Room charges exceed the maximum invoice amount.");
        int id = db.Insert(@"INSERT INTO Booking(Guest_ID,Room_ID,Check_In,Check_Out,Booked_Rate)
            VALUES(@p0,@p1,@p2,@p3,@p4)", guestId,roomId,arrival.Date,departure.Date,stay.BookedRate);
        db.Commit();
        return id;
    }

    public DataTable Orders()
    {
        using var db = new SqlSession(connection);
        return db.Read(@"SELECT o.Order_ID AS ID,o.Booking_ID AS Stay,g.Guest_Name AS Guest,
            r.Room_Number AS Room,o.Order_Date AS Ordered,m.Item_Name AS Item,
            l.Quantity AS Qty,l.Unit_Price AS Price,l.Quantity*l.Unit_Price AS Amount
            FROM Food_Order o JOIN Order_Item l ON l.Order_ID=o.Order_ID
            JOIN Menu_Item m ON m.Item_ID=l.Item_ID JOIN Booking b ON b.Booking_ID=o.Booking_ID
            JOIN Room r ON b.Room_ID=r.Room_ID JOIN Guest g ON g.Guest_ID=b.Guest_ID
            ORDER BY o.Order_ID DESC,l.Item_ID");
    }

    // Orders and checkout lock the same booking. A concurrent checkout cannot miss a committed order.
    private Booking LoadStay(SqlSession db, int id)
    {
        var b = db.One(@"SELECT b.Guest_ID,g.Guest_Name,g.Phone,b.Room_ID,r.Room_Number,
            b.Booked_Rate,b.Check_In,b.Check_Out FROM Booking b JOIN Guest g ON g.Guest_ID=b.Guest_ID
            JOIN Room r ON r.Room_ID=b.Room_ID WHERE b.Booking_ID=@p0 AND r.Hotel_ID=@p1 FOR UPDATE",id,Hotel.HotelId);
        if (db.Read("SELECT Invoice_ID FROM Invoice WHERE Booking_ID=@p0",id).Rows.Count != 0)
            throw new InvalidOperationException("An invoice already exists for this booking.");
        var guest = new Guest((int)b[0],(string)b[1],(string)b[2]);
        // Rebuild the stay using its saved rate, even if today's rate is different.
        var room = new Room((int)b[3], Hotel, (string)b[4], (decimal)b[5]);
        return room.Reserve(id, guest, DateOnly.FromDateTime((DateTime)b[6]), DateOnly.FromDateTime((DateTime)b[7]));
    }

    public int PlaceOrder(int bookingId, DateTime time, Dictionary<int,(int Qty, decimal Price)> basket)
    {
        if (basket.Count == 0) throw new ArgumentException("Add a menu item first.");
        using var db = new SqlSession(connection, true);
        Booking stay = LoadStay(db,bookingId);
        if (!stay.IsActive(DateOnly.FromDateTime(time))) throw new InvalidOperationException("Choose an active booking.");
        int restaurantId = Hotel.Restaurant.RestaurantId;
        int id = db.Insert("INSERT INTO Food_Order(Booking_ID,Restaurant_ID,Order_Date) VALUES(@p0,@p1,@p2)",bookingId,restaurantId,time);
        FoodOrder? order = null;
        foreach (var line in basket.OrderBy(pair => pair.Key))
        {
            var m = db.One("SELECT Item_Name,Price FROM Menu_Item WHERE Restaurant_ID=@p0 AND Item_ID=@p1 FOR UPDATE",restaurantId,line.Key);
            var item = new MenuItem(line.Key, Hotel.Restaurant, (string)m[0], (decimal)m[1]);
            if (item.Price != line.Value.Price) throw new InvalidOperationException("Menu price changed. Refresh and rebuild this order.");
            if (order == null) order = stay.StartOrder(id,time,item,line.Value.Qty);
            else order.AddItem(item,line.Value.Qty);
        }
        decimal currentFood = Convert.ToDecimal(db.One(@"SELECT COALESCE(SUM(l.Unit_Price*l.Quantity),0)
            FROM Food_Order o JOIN Order_Item l ON l.Order_ID=o.Order_ID WHERE o.Booking_ID=@p0",bookingId)[0]);
        if (new RoomCharge(stay).CalculateAmount()+currentFood+new FoodCharge(order!).CalculateAmount()>99999999.99m)
            throw new InvalidOperationException("This order would exceed the maximum invoice amount.");
        foreach (OrderItem line in order!.Items)
            db.Insert("INSERT INTO Order_Item(Order_ID,Item_ID,Quantity,Unit_Price) VALUES(@p0,@p1,@p2,@p3)",
                id,line.Item.ItemId,line.Quantity,line.UnitPrice);
        db.Commit();
        return id;
    }

    public DataTable Invoices()
    {
        using var db = new SqlSession(connection);
        return db.Read(@"SELECT i.Invoice_ID AS ID,b.Booking_ID AS Stay,g.Guest_Name AS Guest,
            r.Room_Number AS Room,b.Check_Out AS Departure,i.Total,i.Payment_Status AS Payment
            FROM Invoice i JOIN Booking b ON b.Booking_ID=i.Booking_ID
            JOIN Guest g ON g.Guest_ID=b.Guest_ID JOIN Room r ON r.Room_ID=b.Room_ID
            ORDER BY i.Invoice_ID DESC");
    }

    public (decimal Room, decimal Food, decimal Total) Summary(int bookingId)
    {
        using var db = new SqlSession(connection);
        var r = db.One(@"SELECT DATEDIFF(Check_Out, Check_In)*Booked_Rate,
            (SELECT COALESCE(SUM(l.Unit_Price*l.Quantity),0) FROM Food_Order o
            JOIN Order_Item l ON l.Order_ID=o.Order_ID WHERE o.Booking_ID=b.Booking_ID)
            FROM Booking b WHERE b.Booking_ID=@p0",bookingId);
        decimal room = Convert.ToDecimal(r[0]);
        decimal food = Convert.ToDecimal(r[1]);
        return (room, food, room + food);
    }

    public int Checkout(int bookingId, DateTime day, decimal expectedTotal)
    {
        using var db = new SqlSession(connection, true);
        Booking stay = LoadStay(db,bookingId);
        var lines = db.Read(@"SELECT f.Order_ID, f.Order_Date, m.Item_ID, m.Item_Name, l.Unit_Price, l.Quantity,
            f.Restaurant_ID,m.Restaurant_ID AS MenuRestaurant
            FROM Food_Order f JOIN Order_Item l ON f.Order_ID=l.Order_ID
            JOIN Menu_Item m ON m.Item_ID=l.Item_ID WHERE f.Booking_ID=@p0 ORDER BY f.Order_ID,l.Item_ID",bookingId);
        FoodOrder? order = null;
        foreach (DataRow line in lines.Rows)
        {
            if ((int)line[6] != Hotel.Restaurant.RestaurantId || (int)line[7] != (int)line[6])
                throw new InvalidOperationException("Check the restaurant for this order.");
            var item = new MenuItem((int)line[2],Hotel.Restaurant,(string)line[3],(decimal)line[4]);
            int orderId = (int)line[0];
            if (order == null || order.OrderId != orderId)
                order = stay.StartOrder(orderId,(DateTime)line[1],item,(int)line[5]);
            else order.AddItem(item,(int)line[5]);
        }
        Invoice bill = stay.CreateInvoice(1, DateOnly.FromDateTime(day));
        if (bill.Total != expectedTotal) throw new InvalidOperationException("Charges changed. Refresh the bill before checkout.");
        int id = db.Insert("INSERT INTO Invoice(Booking_ID,Total,Payment_Status) VALUES(@p0,@p1,@p2)", bookingId,bill.Total,bill.PaymentStatus);
        db.Commit();
        return id;
    }

    public string BillDetails(int invoiceId)
    {
        using var db = new SqlSession(connection);
        var bill=db.One(@"SELECT i.Booking_ID, g.Guest_Name, r.Room_Number, b.Check_In, b.Check_Out,
            b.Booked_Rate, i.Total, i.Payment_Status FROM Invoice i
            JOIN Booking b ON i.Booking_ID=b.Booking_ID JOIN Guest g ON b.Guest_ID=g.Guest_ID
            JOIN Room r ON b.Room_ID=r.Room_ID WHERE i.Invoice_ID=@p0",invoiceId);
        int nights=((DateTime)bill[4]-(DateTime)bill[3]).Days;
        decimal roomTotal=nights*(decimal)bill[5];
        var lines=db.Read(@"SELECT m.Item_Name,l.Quantity,l.Unit_Price,o.Order_ID FROM Food_Order o
            JOIN Order_Item l ON o.Order_ID=l.Order_ID JOIN Menu_Item m ON m.Item_ID=l.Item_ID
            WHERE o.Booking_ID=@p0 ORDER BY o.Order_ID, l.Item_ID",bill[0]);
        var text=new System.Text.StringBuilder();
        text.AppendLine($"{Hotel.HotelName}    /    {Hotel.Location}");
        text.AppendLine($"Invoice #{invoiceId}    /    Booking #{bill[0]}");
        text.AppendLine($"{bill[1]}    /    Room {bill[2]}");
        text.AppendLine($"{bill[3]:dd MMM yyyy} to {bill[4]:dd MMM yyyy}");
        text.AppendLine();
        text.AppendLine($"Room     {nights} x Rs {bill[5]:N2} = Rs {roomTotal:N2}");
        decimal food=0;
        foreach(DataRow line in lines.Rows)
        {
            decimal amount=(int)line[1]*(decimal)line[2];
            text.AppendLine($"Order #{line[3]}    {line[0]}    {line[1]} x Rs {line[2]:N2} = Rs {amount:N2}");
            food+=amount;
        }
        text.AppendLine($"Food subtotal    Rs {food:N2}");
        text.AppendLine();
        text.AppendLine($"TOTAL    Rs {bill[6]:N2}    /    {bill[7]}");
        return text.ToString();
    }

    public void MarkPaid(int invoiceId)
    {
        using var db = new SqlSession(connection);
        db.Update("UPDATE Invoice SET Payment_Status='Paid' WHERE Invoice_ID=@p0 AND Payment_Status='Unpaid'",invoiceId);
    }
}
