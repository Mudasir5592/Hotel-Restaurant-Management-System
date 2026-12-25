namespace HotelRestaurant;

internal static class DeskTests
{
    public static int Run(HotelStore store,string[] args)
    {
        Console.WriteLine($"Database {store.Database}: guests {store.Guests().Rows.Count}, rooms {store.Rooms().Rows.Count}, bookings {store.Bookings(DateTime.Today).Rows.Count}, menu {store.Menu().Rows.Count}, order lines {store.Orders().Rows.Count}, invoices {store.Invoices().Rows.Count}.");
        if (args[0]=="--check") return 0;
        if(args[0]=="--exercise")
        {
            if(!store.Database.StartsWith("uet_desk_qa_")) throw new InvalidOperationException("Use an isolated practice database.");
            new WorkflowTests(store).Run();
            return 0;
        }
        if (args[0]=="--screens")
        {
            using var form = new MainForm(store);
            form.StartPosition=FormStartPosition.Manual;
            form.Location=new Point(-5500,0);
            form.ShowInTaskbar=false;
            form.Show();
            for (int i=0;i<6;i++)
            {
                ((Button)form.Controls.Find("page"+i,true)[0]).PerformClick();
                Application.DoEvents();
                using var image=new Bitmap(form.Width,form.Height);
                form.DrawToBitmap(image,new Rectangle(Point.Empty,form.Size));
                image.Save(Path.Combine(args[1], $"screen{i}.png"));
                Console.WriteLine(form.Controls.Find("status",true)[0].Text);
            }
            form.Close();
            return 0;
        }
        throw new ArgumentException("Unknown test option.");
    }
}
