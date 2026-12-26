# Hotel and Restaurant Management System

UET Lahore | Institute of Data Science | Business Data Analytics | Section A | 2026(S) | CSC-103L

Hotel staff use the six Windows Forms screens to look after guests, rooms, bookings, menu prices, food orders and invoices for one hotel and its restaurant.

| Member | Registration | GitHub |
| --- | --- | --- |
| Zainab | 2026(S)-BDA-20 | @zainbzahid1122-png |
| Ghazal Khurram | 2026(S)-BDA-40 | @befkooff |
| Ahmr Ali | 2026(S)-BDA-43 | @ahmr-aly |
| Mudasir Ameen | 2026(S)-BDA-44 | @Mudasir5592 |

## Before the demo

Use a Windows x64 PC with Git, the .NET 10 SDK including the Windows desktop workload and ASP.NET Core runtime, and a local MySQL 8.4 server on port 3306 with TLS enabled. The tested SDK was 10.0.401. Visual Studio Community or VS Code can open the source. A .NET 8 target is present but the desktop checks described here used .NET 10.

The standard restore downloads MySqlConnector 2.5.0 from NuGet. For offline use on the prepared PC, place the verified .NET 10 MySqlConnector.dll from that package in the parent directory of the new clone beforehand. The project detects this dependency automatically. Keep the driver, passwords and server files outside Git.

## Get the source

Open PowerShell in a new parent directory and run

```powershell
git clone https://github.com/Mudasir5592/Hotel-Restaurant-Management-System.git
cd Hotel-Restaurant-Management-System
```

## Database setup

On the configured demo PC use the existing hotel_restaurant database. Do not run schema.sql again. The configured Windows account uses a protected local login and can start its server automatically.

On a different PC, start MySQL. As a database administrator, run database/schema.sql once in a new MySQL installation where hotel_restaurant does not yet exist. In a MySQL command prompt opened from the repository root, use the following command.

```sql
SOURCE database/schema.sql
```

The script creates the database, nine tables and fictional sample records. Use a local MySQL account with SELECT, INSERT and UPDATE rights on hotel_restaurant.* for the application. The login window accepts this account. You may instead set HOTEL_DB_USER, HOTEL_DB_PASSWORD and optionally HOTEL_DB_CA for the current process only. The host is 127.0.0.1. Never commit local credentials or screenshots of them.

## Build and run

```powershell
dotnet build HotelDesk.csproj -c Release
dotnet run --project HotelDesk.csproj -c Release --no-build
```

For the editor demonstration open HotelDesk.csproj in Visual Studio. Start with Program.cs, then inspect ui/MainForm.cs and data/HotelStore.cs. When a build cannot find MySqlConnector, check the NuGet connection or the offline driver location above.

## Check the result

The original sample uses booking 31 and room 104. Open Checkout, select invoice 70 and choose View bill. Two nights at Rs 3,000, two meals at Rs 450 and a drink at Rs 100 total Rs 7,000. In a MySQL session opened at the repository root run

```sql
SOURCE database/checks.sql
```

These queries read the data without changing it. For a new stay, add a fictional guest, book an available room, set the desk date within the stay and save a food order. Change the desk date to the departure date, create the invoice and view it before marking it paid. Entries persist. Use fictional data. A change of page or date clears unsaved edits.

An order belongs to the booking selected when the first item was added. Remove all items to switch guests. Once a bill exists, the app keeps the guest name and room number. An ordered dish keeps its name. To sell another dish, add a new menu item. Phone numbers, nightly rates and menu prices can still be updated. These rules apply to edits made through the app.

## Tests and code map

```powershell
dotnet bin/Release/net10.0-windows/HotelDesk.dll --test
```

The domain suite needs no database. On the preconfigured PC the same command with --check reads the database counts. See tests/Verification.txt for scope. The destructive test mode --exercise is for a separate disposable test schema and a restricted account only. Never run it on the project database.

| Location | Contents |
| --- | --- |
| src | Twelve classes including Booking, Charge and Invoice |
| data | Local connection, parameter binding, queries and transactions |
| ui | Windows Forms interface and input handling |
| database | Schema, seed records and read-only checks |
| diagrams | Class views and editable diagrams |
| tests | Domain tests and isolated workflow checks |

The booking interval includes arrival and excludes departure. A booking retains the room rate and each order line retains its sale price. No walk-in dining, cancellations, payroll or online payments are included.

ChatGPT (Codex) generated implementation code, tests, diagrams and documentation from the project specification. The report describes the assistance and distinguishes review roles from authorship.
