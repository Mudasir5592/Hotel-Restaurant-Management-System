# Hotel and Restaurant Management System

UET Lahore | Business Data Analytics | Section A | 2026(S) | CSC-103L

This Windows app lets hotel staff book rooms, take food orders and prepare a single bill at checkout. Each order belongs to a booking, so two guests who use the same room on different dates get separate bills.

| Group member | Registration number | GitHub |
| --- | --- | --- |
| Zainab | 2026(S)-BDA-20 | @zainbzahid1122-png |
| Ghazal Khurram | 2026(S)-BDA-40 | @befkooff |
| Ahmr Ali | 2026(S)-BDA-43 | @ahmr-aly |
| Mudasir Ameen | 2026(S)-BDA-44 | @Mudasir5592 |

## Tools

- C# and Windows Forms on Windows x64
- .NET 10 SDK (tested with 10.0.401)
- MySQL 8.4 and MySqlConnector 2.5.0
- Git and Visual Studio or VS Code

## Download the project

Run these commands in PowerShell.

```powershell
git clone https://github.com/Mudasir5592/OOP-IDS-A-HotelRestaurantManagementSystem.git
cd OOP-IDS-A-HotelRestaurantManagementSystem
```

## Set up MySQL

The app connects to a local MySQL server at `127.0.0.1` on port `3306` using TLS. If the project database is already set up, skip this step.

For a new installation, start MySQL and open the MySQL command line from the project folder. Use an account that can create a database. Run the following script once to create `hotel_restaurant`, its nine tables and sample records.

```sql
SOURCE database/schema.sql
```

The app needs a local account with `SELECT`, `INSERT` and `UPDATE` permissions on `hotel_restaurant.*`. Enter the account details when the login window appears.

## Build and run

Back in PowerShell, run these commands from the project folder.

```powershell
dotnet build HotelDesk.csproj -c Release
dotnet run --project HotelDesk.csproj -c Release --no-build
```

The build normally downloads MySqlConnector from NuGet. For an offline .NET 10 build, put the .NET 10 version of `MySqlConnector.dll` in the folder directly above the project folder. This option also needs the ASP.NET Core 10 runtime.

## Sample bill

Open **Checkout**, select invoice **70** and click **View bill**. Booking 31 covers two nights in room 104.

| Charge | Calculation | Amount |
| --- | --- | ---: |
| Room | 2 nights x Rs 3,000 | Rs 6,000 |
| Meals | 2 x Rs 450 | Rs 900 |
| Drink | 1 x Rs 100 | Rs 100 |
| **Total** | | **Rs 7,000** |

The booking keeps the original nightly rate. Each order line keeps the price of the item when it was ordered. Changing the current prices leaves this bill unchanged.

To compare the saved bill with the calculated total, run the read-only queries in MySQL.

```sql
SOURCE database/checks.sql
```

## Tests

Run the C# class tests from PowerShell after building the project. These tests do not need MySQL.

```powershell
dotnet bin/Release/net10.0-windows/HotelDesk.dll --test
```

The [test results](tests/Verification.txt) also cover the forms and database. The `--exercise` checks write sample records and require a separate test database. Never run them on the main database.

## Project files

- [src](src) contains the 12 main classes, including Booking and Invoice.
- [ui/MainForm.cs](ui/MainForm.cs) handles the six screens.
- [data/HotelStore.cs](data/HotelStore.cs) reads and saves records in MySQL.
- [database](database) contains the setup script and queries.
- [diagrams](diagrams) contains the UML diagrams and editable files.

## AI use

We used ChatGPT (Codex) to generate code, tests, diagrams and documentation from the project requirements. Appendix C of the report describes this work.
