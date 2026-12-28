USE SmartChargingDB;

-- 1. LOGIN & ACCOUNT 

SELECT User_ID, F_name, Last_name, Status
FROM Users
WHERE Email = 'driver@example.com' AND Password = 'Driver@123';

-- Sign Up 
INSERT INTO Users (User_ID, F_name, Sec_Name, Last_name, Email, Password, Phone_Number, Status, Created_At)
VALUES (101, 'Omar', 'Ali', 'Hassan', 'omar.hassan101@example.com', 'Omar@123', '01012345678', 'Active', GETDATE());

INSERT INTO Driver (UID)
VALUES (101);

-- View Profile
SELECT User_ID, F_name, Sec_Name, Last_name, Email, Phone_Number, Status
FROM Users
WHERE User_ID = 12;

-- Change Password
UPDATE Users
SET Password = 'Driver@1235'
WHERE User_ID = 12;



-- 2. DRIVER SCREENS 
 

-- Find Approved Stations with Available Ports & Current Price 
SELECT cs.Station_ID, cs.Name, cs.Location, cp.Port_Number, pt.Type_Name, cp.Max_Power_kW, t.Price_Per_kWh
FROM ChargingStation cs
INNER JOIN ChargingPort cp ON cs.Station_ID = cp.SID
INNER JOIN PortType pt ON cp.PTID = pt.PortType_ID
INNER JOIN Tariff t ON cs.Station_ID = t.SID
WHERE cs.Status = 'Approved'
  AND cp.Status = 'Available'
  AND t.Effective_To IS NULL
ORDER BY t.Price_Per_kWh ASC;

-- Find Available Ports Compatible with a Driver's Vehicle
SELECT cs.Name, cs.Location, cp.Port_Number, pt.Type_Name
FROM Vehicle_Port_Compatibility vpc
INNER JOIN PortType pt ON vpc.PTID = pt.PortType_ID
INNER JOIN ChargingPort cp ON pt.PortType_ID = cp.PTID
INNER JOIN ChargingStation cs ON cp.SID = cs.Station_ID
WHERE vpc.VID = 1
  AND cs.Status = 'Approved'
  AND cp.Status = 'Available';

--  View Driver's Vehicles & Compatible Port Types 
SELECT v.Vehicle_ID, v.Plate_Number, v.Model, pt.Type_Name
FROM Vehicle v
LEFT JOIN Vehicle_Port_Compatibility vpc ON v.Vehicle_ID = vpc.VID
LEFT JOIN PortType pt ON vpc.PTID = pt.PortType_ID
WHERE v.DID = 12;

--  Add a New Vehicle
INSERT INTO Vehicle (Vehicle_ID, Plate_Number, Model, DID)
VALUES (201, 'ABC 1234', 'Tesla Model 3', 12);

-- Delete a Vehicle
DELETE FROM Vehicle
WHERE Vehicle_ID = 201;

-- Book a Reservation (Driver 12 books Available Port 2)
INSERT INTO Reservation (Res_ID, Booking_Time, Start_Time, End_Time, Status, DID, PID)
VALUES (301, GETDATE(), '2026-12-20 10:00:00', '2026-12-20 11:00:00', 'Confirmed', 12, 2);

-- View Driver's Reservations 
SELECT r.Res_ID, cs.Name, cp.Port_Number, r.Start_Time, r.End_Time, r.Status
FROM Reservation r
INNER JOIN ChargingPort cp ON r.PID = cp.Port_ID
INNER JOIN ChargingStation cs ON cp.SID = cs.Station_ID
WHERE r.DID = 13
ORDER BY r.Start_Time DESC;

--  Cancel a Reservation
UPDATE Reservation
SET Status = 'Cancelled'
WHERE Res_ID = 301;

-- View Driver's Past Sessions, Payments & Reviews 
SELECT s.Session_ID, s.Start_Time, s.Energy_Consumed, s.Total_Cost, p.Method, p.Status, r.Rating, r.Comment
FROM ChargingSession s
INNER JOIN Reservation res ON s.RID = res.Res_ID
LEFT JOIN PaymentTransaction p ON s.Session_ID = p.SessID
LEFT JOIN Review r ON s.Session_ID = r.SessID
WHERE res.DID = 13
ORDER BY s.Start_Time DESC;

-- Submit a Review for a Completed Session
INSERT INTO Review (Review_ID, Rating, Comment, Review_Date, SessID)
VALUES (401, 5, 'Fast charging and clean station.', GETDATE(), 36);

-- Submit a Support Ticket
INSERT INTO SupportTicket (Ticket_ID, Subject, Description, Status, Created_Date, DID, SID)
VALUES (501, 'Port Error', 'Port 2 did not start charging.', 'Open', GETDATE(), 13, 1);


-- 3. STATION MANAGER SCREENS 

-- View Manager's Stations & Active Tariffs 
SELECT cs.Station_ID, cs.Name, cs.Location, cs.Status, t.Tariff_Name, t.Price_Per_kWh
FROM ChargingStation cs
LEFT JOIN Tariff t ON cs.Station_ID = t.SID AND t.Effective_To IS NULL
WHERE cs.MID = 4;

--  Add a New Charging Station (Starts as Pending)
INSERT INTO ChargingStation (Station_ID, Name, Location, Status, MID)
VALUES (601, 'October Green Charge', '6th of October City, Giza', 'Pending', 4);

-- Update Station Tariff Price
UPDATE Tariff
SET Price_Per_kWh = 4.50
WHERE Tariff_ID = 2;

--  View All Ports & Their Reservations in Station 1 
SELECT cp.Port_ID, cp.Port_Number, cp.Status, r.Res_ID, r.Start_Time
FROM Reservation r
RIGHT JOIN ChargingPort cp ON r.PID = cp.Port_ID
WHERE cp.SID = 1
ORDER BY cp.Port_Number ASC;

-- Update Port Status
UPDATE ChargingPort
SET Status = 'Available'
WHERE Port_ID = 2;

-- View All Technicians & Their Maintenance Tickets 
SELECT t.Technician_ID, t.Name, t.Specialty, mt.Ticket_ID, mt.Issue_Description, mt.Status
FROM Technician t
LEFT JOIN MaintenanceTicket mt ON t.Technician_ID = mt.TechID
WHERE t.MID = 4;

-- Assign Technician to Open Maintenance Ticket
UPDATE MaintenanceTicket
SET TechID = 1, Status = 'In Progress'
WHERE Ticket_ID = 12;

-- View Reviews on Manager's Stations 
SELECT r.Review_ID, cs.Name, r.Rating, r.Comment, r.Review_Date, r.Respond_Date
FROM Review r
INNER JOIN ChargingSession s ON r.SessID = s.Session_ID
INNER JOIN ChargingPort cp ON s.PID = cp.Port_ID
INNER JOIN ChargingStation cs ON cp.SID = cs.Station_ID
WHERE cs.MID = 4
ORDER BY r.Review_Date DESC;

-- Respond to a Driver Review
UPDATE Review
SET MID = 4, Respond_Date = GETDATE()
WHERE Review_ID = 2;

-- Station Revenue & Energy Report 
SELECT cs.Name,
       COUNT(s.Session_ID) AS Total_Sessions,
       SUM(s.Energy_Consumed) AS Total_kWh,
       SUM(s.Total_Cost) AS Total_Revenue
FROM ChargingStation cs
INNER JOIN ChargingPort cp ON cs.Station_ID = cp.SID
INNER JOIN ChargingSession s ON cp.Port_ID = s.PID
WHERE cs.MID = 4
GROUP BY cs.Name;


-- 4. ADMIN SCREENS (Screens 14 - 16)


--  View Pending Stations Waiting for Approval
SELECT cs.Station_ID, cs.Name, cs.Location, u.F_name, u.Last_name
FROM ChargingStation cs
INNER JOIN StationManager sm ON cs.MID = sm.UID
INNER JOIN Users u ON sm.UID = u.User_ID
WHERE cs.Status = 'Pending';

-- Approve a Pending Station
UPDATE ChargingStation
SET Status = 'Approved', AID = 1, Approve_Date = GETDATE()
WHERE Station_ID = 10;

-- Suspend a User Account
UPDATE Users
SET Status = 'Suspended'
WHERE User_ID = 101;

--  View All Support Tickets & Admins 
SELECT st.Ticket_ID, st.Subject, st.Status, a.UID, a.Admin_Role
FROM SupportTicket st
FULL OUTER JOIN Admin a ON st.AID = a.UID;

-- Resolve an Open Support Ticket
UPDATE SupportTicket
SET Status = 'Resolved', AID = 1, Solve_Date = GETDATE()
WHERE Ticket_ID = 13;

-- Create a New Admin Account
INSERT INTO Users (User_ID, F_name, Sec_Name, Last_name, Email, Password, Phone_Number, Status, Created_At)
VALUES (102, 'Youssef', 'Adel', 'Sami', 'admin2@example.com', 'Admin2@123', '01212345678', 'Active', GETDATE());

INSERT INTO Admin (UID, Admin_Role)
VALUES (102, 'Operations Admin');

-- System Overview - Revenue per Station 
SELECT cs.Name,
       COUNT(s.Session_ID) AS Total_Sessions,
       SUM(s.Energy_Consumed) AS Total_kWh,
       SUM(s.Total_Cost) AS Total_Revenue
FROM ChargingStation cs
INNER JOIN ChargingPort cp ON cs.Station_ID = cp.SID
INNER JOIN ChargingSession s ON cp.Port_ID = s.PID
GROUP BY cs.Name
ORDER BY Total_Revenue DESC;

-- Overall System Paid Revenue & Ticket Summary
SELECT SUM(Amount) AS Total_Paid_Revenue
FROM PaymentTransaction
WHERE Status = 'Paid';

SELECT Status, COUNT(*) AS Support_Ticket_Count
FROM SupportTicket
GROUP BY Status;
