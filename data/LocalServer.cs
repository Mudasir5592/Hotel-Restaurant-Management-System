using MySqlConnector;
using System.Diagnostics;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace HotelRestaurant;

internal static class LocalServer
{
    // Use the existing installation on this PC. No passwords are in the source.
    private static readonly string Home = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
        @"Documents\Codex\2026-12-16\new-chat\LocalMySQL");

    private static bool Listening()
    {
        using var socket = new TcpClient();
        try { return socket.ConnectAsync("127.0.0.1", 3306).Wait(300) && socket.Connected; }
        catch (AggregateException) { return false; }
    }

    private static void StartIfNeeded()
    {
        if (Listening()) return;
        string exe = Path.Combine(Home, @"mysql-8.4.13.1-winx64\bin\mysqld.exe");
        using (var stream = File.OpenRead(exe))
        {
            string hash = Convert.ToHexString(SHA256.HashData(stream));
            if (hash != "FA13136EE4C0F48E79C15A71F07038E05C3C7E134487F8B83C93473C5900AEAD")
                throw new InvalidOperationException("The local MySQL program has changed. Start the verified server manually.");
        }
        var start = new ProcessStartInfo(exe) {
            WorkingDirectory = Home, UseShellExecute = false, CreateNoWindow = true
        };
        start.ArgumentList.Add("--defaults-file=" + Path.Combine(Home, "my.ini"));
        using var process = Process.Start(start);
        for (int i = 0; i < 80; i++)
        {
            Thread.Sleep(250);
            if (Listening()) return;
            if (process == null || process.HasExited) break;
        }
        throw new InvalidOperationException("Local MySQL did not start. Check LocalMySQL\\mysql.log.");
    }

    public static string Connect(bool interactive)
    {
        var settings = new MySqlConnectionStringBuilder {
            Server = "127.0.0.1", Port = 3306, Database = "hotel_restaurant",
            SslMode = MySqlSslMode.Required, ConnectionTimeout = 6, DefaultCommandTimeout = 12
        };
        string? user = Environment.GetEnvironmentVariable("HOTEL_DB_USER");
        string file = Path.Combine(Home, "local.bin");
        if (!string.IsNullOrWhiteSpace(user))
        {
            settings.UserID = user;
            settings.Password = Environment.GetEnvironmentVariable("HOTEL_DB_PASSWORD") ?? "";
            string? ca = Environment.GetEnvironmentVariable("HOTEL_DB_CA");
            if (!string.IsNullOrEmpty(ca)) { settings.SslCa = ca; settings.SslMode = MySqlSslMode.VerifyCA; }
            string? testDb = Environment.GetEnvironmentVariable("HOTEL_TEST_DATABASE");
            if (!interactive && testDb != null && testDb.StartsWith("uet_desk_qa_"))
                settings.Database = testDb;
        }
        else if (File.Exists(file))
        {
            StartIfNeeded();
            settings.UserID = "uet_local";
            settings.SslMode = MySqlSslMode.VerifyCA;
            settings.SslCa = Path.Combine(Home, @"Data\ca.pem");
            byte[] bytes = ProtectedData.Unprotect(File.ReadAllBytes(file), null, DataProtectionScope.CurrentUser);
            settings.Password = Encoding.UTF8.GetString(bytes);
            CryptographicOperations.ZeroMemory(bytes);
        }
        else
        {
            if (!interactive) throw new InvalidOperationException("Choose a local MySQL login.");
            using var dialog = new Form { Text = "Connect to local MySQL", ClientSize = new Size(385,236),
                StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog,
                Font = new Font("Segoe UI", 10), MaximizeBox = false, MinimizeBox = false };
            var login = new TextBox { Left=20, Top=80, Width=343, PlaceholderText="MySQL username" };
            var password = new TextBox { Left=20, Top=119, Width=343, UseSystemPasswordChar=true, PlaceholderText="Password" };
            var connect = new Button { Text="Connect", Left=245, Top=176, Width=118, Height=37, DialogResult=DialogResult.OK };
            dialog.Controls.AddRange(new Control[] {new Label { Left=20, Top=15, Width=345, Height=56,
                Text="127.0.0.1  /  hotel_restaurant\nUse your own MySQL account on this PC." },login,password,connect});
            dialog.AcceptButton=connect;
            if (dialog.ShowDialog()!=DialogResult.OK) return "";
            settings.UserID=login.Text.Trim();
            settings.Password=password.Text;
        }
        return settings.ConnectionString;
    }
}
