using System.Globalization;
using MySqlConnector;

namespace HotelRestaurant;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        ApplicationConfiguration.Initialize();
        bool test = args.Length > 0;
        try
        {
            if (args.Contains("--test")) return CoreTests.Run();
            bool showApp = !test;
            string connection = LocalServer.Connect(showApp);
            if (connection == "") return 0;
            var store = new HotelStore(connection);
            if (test) return DeskTests.Run(store, args);
            Application.Run(new MainForm(store));
            return 0;
        }
        catch (Exception error)
        {
            if (test)
            {
                Console.Error.WriteLine(error);
                return 1;
            }
            MessageBox.Show("Could not open the hotel database.\n\n" + error.Message +
                "\n\nCheck the local MySQL server and the setup steps in README.md.", "Hotel Desk",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return 1;
        }
    }
}
