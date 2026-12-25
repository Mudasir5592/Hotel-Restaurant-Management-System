-- Hotel and Restaurant Management System | MySQL 8.4
-- Run once on a fresh database. No existing tables are deleted or replaced.
-- The example below uses fictional records only.
CREATE DATABASE IF NOT EXISTS hotel_restaurant CHARACTER SET utf8mb4;
USE hotel_restaurant;

-- 1. The hotel and guests can exist independently.
CREATE TABLE Hotel (
    Hotel_ID INT AUTO_INCREMENT PRIMARY KEY,
    Hotel_Name VARCHAR(100) NOT NULL,
    Location VARCHAR(150) NOT NULL
) ENGINE=InnoDB;

-- 2. Phone is text so numbers can begin with zero.
CREATE TABLE Guest (
    Guest_ID INT AUTO_INCREMENT PRIMARY KEY,
    Guest_Name VARCHAR(100) NOT NULL,
    Phone VARCHAR(20) NOT NULL
) ENGINE=InnoDB;

-- 3. UNIQUE allows only one restaurant for the hotel.
CREATE TABLE Restaurant (
    Restaurant_ID INT AUTO_INCREMENT PRIMARY KEY,
    Hotel_ID INT NOT NULL UNIQUE,
    Restaurant_Name VARCHAR(100) NOT NULL,
    FOREIGN KEY (Hotel_ID) REFERENCES Hotel(Hotel_ID)
) ENGINE=InnoDB;

-- 4. Room_Number is the door label. Room_ID is the internal key.
CREATE TABLE Room (
    Room_ID INT AUTO_INCREMENT PRIMARY KEY,
    Hotel_ID INT NOT NULL,
    Room_Number VARCHAR(10) NOT NULL,
    Price_Per_Night DECIMAL(10,2) NOT NULL CHECK (Price_Per_Night > 0),
    UNIQUE (Hotel_ID, Room_Number),
    FOREIGN KEY (Hotel_ID) REFERENCES Hotel(Hotel_ID)
) ENGINE=InnoDB;

-- 5. Copy the room rate when a booking is made.
-- The application also checks for overlapping stays before saving.
CREATE TABLE Booking (
    Booking_ID INT AUTO_INCREMENT PRIMARY KEY,
    Guest_ID INT NOT NULL,
    Room_ID INT NOT NULL,
    Check_In DATE NOT NULL,
    Check_Out DATE NOT NULL,
    Booked_Rate DECIMAL(10,2) NOT NULL CHECK (Booked_Rate > 0),
    CHECK (Check_Out > Check_In),
    FOREIGN KEY (Guest_ID) REFERENCES Guest(Guest_ID),
    FOREIGN KEY (Room_ID) REFERENCES Room(Room_ID)
) ENGINE=InnoDB;

-- 6. The menu holds current prices.
CREATE TABLE Menu_Item (
    Item_ID INT AUTO_INCREMENT PRIMARY KEY,
    Restaurant_ID INT NOT NULL,
    Item_Name VARCHAR(100) NOT NULL,
    Price DECIMAL(10,2) NOT NULL CHECK (Price >= 0),
    FOREIGN KEY (Restaurant_ID) REFERENCES Restaurant(Restaurant_ID)
) ENGINE=InnoDB;

-- 7. Each order belongs to a particular stay.
CREATE TABLE Food_Order (
    Order_ID INT AUTO_INCREMENT PRIMARY KEY,
    Booking_ID INT NOT NULL,
    Restaurant_ID INT NOT NULL,
    Order_Date DATETIME NOT NULL,
    FOREIGN KEY (Booking_ID) REFERENCES Booking(Booking_ID),
    FOREIGN KEY (Restaurant_ID) REFERENCES Restaurant(Restaurant_ID)
) ENGINE=InnoDB;

-- 8. Use one line for each distinct item in an order.
-- Copy the menu price at the time of sale.
CREATE TABLE Order_Item (
    Order_ID INT NOT NULL,
    Item_ID INT NOT NULL,
    Quantity INT NOT NULL CHECK (Quantity > 0),
    Unit_Price DECIMAL(10,2) NOT NULL CHECK (Unit_Price >= 0),
    PRIMARY KEY (Order_ID, Item_ID),
    FOREIGN KEY (Order_ID) REFERENCES Food_Order(Order_ID),
    FOREIGN KEY (Item_ID) REFERENCES Menu_Item(Item_ID)
) ENGINE=InnoDB;

-- 9. At checkout the application creates one invoice for the stay.
CREATE TABLE Invoice (
    Invoice_ID INT AUTO_INCREMENT PRIMARY KEY,
    Booking_ID INT NOT NULL UNIQUE,
    Total DECIMAL(10,2) NOT NULL CHECK (Total >= 0),
    Payment_Status VARCHAR(10) NOT NULL DEFAULT 'Unpaid',
    CHECK (Payment_Status IN ('Paid', 'Unpaid')),
    FOREIGN KEY (Booking_ID) REFERENCES Booking(Booking_ID)
) ENGINE=InnoDB;

-- Fictional November stay. Explicit IDs make the links easy to follow.
START TRANSACTION;
INSERT INTO Hotel (Hotel_ID, Hotel_Name, Location)
VALUES (1, 'Example Hotel', 'Lahore');

INSERT INTO Guest (Guest_ID, Guest_Name, Phone)
VALUES (5, 'Demo Guest', '00000000000');

INSERT INTO Restaurant (Restaurant_ID, Hotel_ID, Restaurant_Name)
VALUES (2, 1, 'Example Dining');

INSERT INTO Room (Room_ID, Hotel_ID, Room_Number, Price_Per_Night)
VALUES (7, 1, '104', 3000.00), (8, 1, '105', 3500.00);

INSERT INTO Booking (Booking_ID, Guest_ID, Room_ID, Check_In, Check_Out, Booked_Rate)
VALUES (31, 5, 7, '2026-11-20', '2026-11-22', 3000.00);

INSERT INTO Menu_Item (Item_ID, Restaurant_ID, Item_Name, Price)
VALUES (11, 2, 'Meal', 450.00), (12, 2, 'Drink', 100.00);

INSERT INTO Food_Order (Order_ID, Booking_ID, Restaurant_ID, Order_Date)
VALUES (60, 31, 2, '2026-11-21 13:00:00');

INSERT INTO Order_Item (Order_ID, Item_ID, Quantity, Unit_Price)
VALUES (60, 11, 2, 450.00), (60, 12, 1, 100.00);

-- 2 nights at 3000 plus 2 meals at 450 and 1 drink at 100.
INSERT INTO Invoice (Invoice_ID, Booking_ID, Total, Payment_Status)
VALUES (70, 31, 7000.00, 'Paid');
COMMIT;
