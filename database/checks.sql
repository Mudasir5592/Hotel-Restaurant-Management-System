-- Read-only exercises for MySQL 8.4. Run after schema.sql.
-- Dates in the sample are in November 2026, so it is a finished stay.
USE hotel_restaurant;

-- 1. There should be nine tables.
SHOW TABLES;

-- 2. Find the guest, room number and dates for the sample stay.
SELECT b.Booking_ID, g.Guest_Name, r.Room_Number, b.Check_In, b.Check_Out
FROM Booking b
JOIN Guest g ON g.Guest_ID = b.Guest_ID
JOIN Room r ON r.Room_ID = b.Room_ID
WHERE b.Booking_ID = 31;

-- 3. Find rooms available from 21 to 23 November. Expect room 105.
-- Try changing the arrival to 22 November. Both rooms should be free.
SELECT r.Room_Number
FROM Room r
WHERE NOT EXISTS (
    SELECT 1 FROM Booking b
    WHERE b.Room_ID = r.Room_ID
      AND b.Check_In < '2026-11-23'
      AND b.Check_Out > '2026-11-21'
)
ORDER BY r.Room_Number;

-- 4. Which bookings can accept a food order on the example date?
-- The date must be within the stay and no invoice may exist.
-- The sample is already invoiced, so the result should be empty.
SELECT b.Booking_ID
FROM Booking b
LEFT JOIN Invoice i ON i.Booking_ID = b.Booking_ID
WHERE b.Check_In <= '2026-11-21' AND b.Check_Out > '2026-11-21'
  AND i.Invoice_ID IS NULL;

-- 5. Inspect the two order lines and their original prices.
SELECT f.Order_ID, m.Item_Name, oi.Quantity, oi.Unit_Price,
       oi.Quantity * oi.Unit_Price AS Line_Total
FROM Food_Order f
JOIN Order_Item oi ON oi.Order_ID = f.Order_ID
JOIN Menu_Item m ON m.Item_ID = oi.Item_ID
WHERE f.Booking_ID = 31
ORDER BY f.Order_ID, oi.Item_ID;

-- 6. Add the food lines first so multiple meals do not multiply the room bill.
-- A guest with no food orders owes only the room charge.
SELECT b.Booking_ID,
       DATEDIFF(b.Check_Out, b.Check_In) * b.Booked_Rate AS Room_Total,
       COALESCE(food.Food_Total, 0) AS Food_Total,
       DATEDIFF(b.Check_Out, b.Check_In) * b.Booked_Rate
           + COALESCE(food.Food_Total, 0) AS Calculated_Total,
       i.Total AS Saved_Total, i.Payment_Status
FROM Booking b
LEFT JOIN (
    SELECT f.Booking_ID, SUM(oi.Quantity * oi.Unit_Price) AS Food_Total
    FROM Food_Order f
    JOIN Order_Item oi ON oi.Order_ID = f.Order_ID
    GROUP BY f.Booking_ID
) food ON food.Booking_ID = b.Booking_ID
LEFT JOIN Invoice i ON i.Booking_ID = b.Booking_ID
WHERE b.Booking_ID = 31;
