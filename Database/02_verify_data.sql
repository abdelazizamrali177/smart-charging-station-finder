USE SmartChargingDB;
GO

-- A. Row counts
SELECT 'Users' AS TableName, COUNT(*) AS TotalRows FROM Users
UNION ALL
SELECT 'Driver' AS TableName, COUNT(*) AS TotalRows FROM Driver
UNION ALL
SELECT 'StationManager' AS TableName, COUNT(*) AS TotalRows FROM StationManager
UNION ALL
SELECT 'Admin' AS TableName, COUNT(*) AS TotalRows FROM Admin
UNION ALL
SELECT 'Vehicle' AS TableName, COUNT(*) AS TotalRows FROM Vehicle
UNION ALL
SELECT 'PortType' AS TableName, COUNT(*) AS TotalRows FROM PortType
UNION ALL
SELECT 'Vehicle_Port_Compatibility' AS TableName, COUNT(*) AS TotalRows FROM Vehicle_Port_Compatibility
UNION ALL
SELECT 'ChargingStation' AS TableName, COUNT(*) AS TotalRows FROM ChargingStation
UNION ALL
SELECT 'ChargingPort' AS TableName, COUNT(*) AS TotalRows FROM ChargingPort
UNION ALL
SELECT 'Tariff' AS TableName, COUNT(*) AS TotalRows FROM Tariff
UNION ALL
SELECT 'Reservation' AS TableName, COUNT(*) AS TotalRows FROM Reservation
UNION ALL
SELECT 'ChargingSession' AS TableName, COUNT(*) AS TotalRows FROM ChargingSession
UNION ALL
SELECT 'PaymentTransaction' AS TableName, COUNT(*) AS TotalRows FROM PaymentTransaction
UNION ALL
SELECT 'Review' AS TableName, COUNT(*) AS TotalRows FROM Review
UNION ALL
SELECT 'SupportTicket' AS TableName, COUNT(*) AS TotalRows FROM SupportTicket
UNION ALL
SELECT 'Technician' AS TableName, COUNT(*) AS TotalRows FROM Technician
UNION ALL
SELECT 'MaintenanceTicket' AS TableName, COUNT(*) AS TotalRows FROM MaintenanceTicket;

-- B. Foreign key checks
SELECT 'Driver.UID -> Users.User_ID' AS CheckName, COUNT(*) AS Violations
FROM Driver C LEFT JOIN Users P ON C.UID = P.User_ID
WHERE C.UID IS NOT NULL AND P.User_ID IS NULL
UNION ALL
SELECT 'StationManager.UID -> Users.User_ID' AS CheckName, COUNT(*) AS Violations
FROM StationManager C LEFT JOIN Users P ON C.UID = P.User_ID
WHERE C.UID IS NOT NULL AND P.User_ID IS NULL
UNION ALL
SELECT 'Admin.UID -> Users.User_ID' AS CheckName, COUNT(*) AS Violations
FROM Admin C LEFT JOIN Users P ON C.UID = P.User_ID
WHERE C.UID IS NOT NULL AND P.User_ID IS NULL
UNION ALL
SELECT 'Vehicle.DID -> Driver.UID' AS CheckName, COUNT(*) AS Violations
FROM Vehicle C LEFT JOIN Driver P ON C.DID = P.UID
WHERE C.DID IS NOT NULL AND P.UID IS NULL
UNION ALL
SELECT 'Vehicle_Port_Compatibility.VID -> Vehicle.Vehicle_ID' AS CheckName, COUNT(*) AS Violations
FROM Vehicle_Port_Compatibility C LEFT JOIN Vehicle P ON C.VID = P.Vehicle_ID
WHERE C.VID IS NOT NULL AND P.Vehicle_ID IS NULL
UNION ALL
SELECT 'Vehicle_Port_Compatibility.PTID -> PortType.PortType_ID' AS CheckName, COUNT(*) AS Violations
FROM Vehicle_Port_Compatibility C LEFT JOIN PortType P ON C.PTID = P.PortType_ID
WHERE C.PTID IS NOT NULL AND P.PortType_ID IS NULL
UNION ALL
SELECT 'ChargingStation.MID -> StationManager.UID' AS CheckName, COUNT(*) AS Violations
FROM ChargingStation C LEFT JOIN StationManager P ON C.MID = P.UID
WHERE C.MID IS NOT NULL AND P.UID IS NULL
UNION ALL
SELECT 'ChargingStation.AID -> Admin.UID' AS CheckName, COUNT(*) AS Violations
FROM ChargingStation C LEFT JOIN Admin P ON C.AID = P.UID
WHERE C.AID IS NOT NULL AND P.UID IS NULL
UNION ALL
SELECT 'ChargingPort.SID -> ChargingStation.Station_ID' AS CheckName, COUNT(*) AS Violations
FROM ChargingPort C LEFT JOIN ChargingStation P ON C.SID = P.Station_ID
WHERE C.SID IS NOT NULL AND P.Station_ID IS NULL
UNION ALL
SELECT 'ChargingPort.PTID -> PortType.PortType_ID' AS CheckName, COUNT(*) AS Violations
FROM ChargingPort C LEFT JOIN PortType P ON C.PTID = P.PortType_ID
WHERE C.PTID IS NOT NULL AND P.PortType_ID IS NULL
UNION ALL
SELECT 'Tariff.SID -> ChargingStation.Station_ID' AS CheckName, COUNT(*) AS Violations
FROM Tariff C LEFT JOIN ChargingStation P ON C.SID = P.Station_ID
WHERE C.SID IS NOT NULL AND P.Station_ID IS NULL
UNION ALL
SELECT 'Reservation.DID -> Driver.UID' AS CheckName, COUNT(*) AS Violations
FROM Reservation C LEFT JOIN Driver P ON C.DID = P.UID
WHERE C.DID IS NOT NULL AND P.UID IS NULL
UNION ALL
SELECT 'Reservation.PID -> ChargingPort.Port_ID' AS CheckName, COUNT(*) AS Violations
FROM Reservation C LEFT JOIN ChargingPort P ON C.PID = P.Port_ID
WHERE C.PID IS NOT NULL AND P.Port_ID IS NULL
UNION ALL
SELECT 'ChargingSession.RID -> Reservation.Res_ID' AS CheckName, COUNT(*) AS Violations
FROM ChargingSession C LEFT JOIN Reservation P ON C.RID = P.Res_ID
WHERE C.RID IS NOT NULL AND P.Res_ID IS NULL
UNION ALL
SELECT 'ChargingSession.PID -> ChargingPort.Port_ID' AS CheckName, COUNT(*) AS Violations
FROM ChargingSession C LEFT JOIN ChargingPort P ON C.PID = P.Port_ID
WHERE C.PID IS NOT NULL AND P.Port_ID IS NULL
UNION ALL
SELECT 'ChargingSession.VID -> Vehicle.Vehicle_ID' AS CheckName, COUNT(*) AS Violations
FROM ChargingSession C LEFT JOIN Vehicle P ON C.VID = P.Vehicle_ID
WHERE C.VID IS NOT NULL AND P.Vehicle_ID IS NULL
UNION ALL
SELECT 'ChargingSession.TID -> Tariff.Tariff_ID' AS CheckName, COUNT(*) AS Violations
FROM ChargingSession C LEFT JOIN Tariff P ON C.TID = P.Tariff_ID
WHERE C.TID IS NOT NULL AND P.Tariff_ID IS NULL
UNION ALL
SELECT 'PaymentTransaction.SessID -> ChargingSession.Session_ID' AS CheckName, COUNT(*) AS Violations
FROM PaymentTransaction C LEFT JOIN ChargingSession P ON C.SessID = P.Session_ID
WHERE C.SessID IS NOT NULL AND P.Session_ID IS NULL
UNION ALL
SELECT 'PaymentTransaction.DID -> Driver.UID' AS CheckName, COUNT(*) AS Violations
FROM PaymentTransaction C LEFT JOIN Driver P ON C.DID = P.UID
WHERE C.DID IS NOT NULL AND P.UID IS NULL
UNION ALL
SELECT 'Review.SessID -> ChargingSession.Session_ID' AS CheckName, COUNT(*) AS Violations
FROM Review C LEFT JOIN ChargingSession P ON C.SessID = P.Session_ID
WHERE C.SessID IS NOT NULL AND P.Session_ID IS NULL
UNION ALL
SELECT 'Review.MID -> StationManager.UID' AS CheckName, COUNT(*) AS Violations
FROM Review C LEFT JOIN StationManager P ON C.MID = P.UID
WHERE C.MID IS NOT NULL AND P.UID IS NULL
UNION ALL
SELECT 'SupportTicket.DID -> Driver.UID' AS CheckName, COUNT(*) AS Violations
FROM SupportTicket C LEFT JOIN Driver P ON C.DID = P.UID
WHERE C.DID IS NOT NULL AND P.UID IS NULL
UNION ALL
SELECT 'SupportTicket.AID -> Admin.UID' AS CheckName, COUNT(*) AS Violations
FROM SupportTicket C LEFT JOIN Admin P ON C.AID = P.UID
WHERE C.AID IS NOT NULL AND P.UID IS NULL
UNION ALL
SELECT 'SupportTicket.SID -> ChargingStation.Station_ID' AS CheckName, COUNT(*) AS Violations
FROM SupportTicket C LEFT JOIN ChargingStation P ON C.SID = P.Station_ID
WHERE C.SID IS NOT NULL AND P.Station_ID IS NULL
UNION ALL
SELECT 'SupportTicket.PID -> ChargingPort.Port_ID' AS CheckName, COUNT(*) AS Violations
FROM SupportTicket C LEFT JOIN ChargingPort P ON C.PID = P.Port_ID
WHERE C.PID IS NOT NULL AND P.Port_ID IS NULL
UNION ALL
SELECT 'SupportTicket.TransID -> PaymentTransaction.Transaction_ID' AS CheckName, COUNT(*) AS Violations
FROM SupportTicket C LEFT JOIN PaymentTransaction P ON C.TransID = P.Transaction_ID
WHERE C.TransID IS NOT NULL AND P.Transaction_ID IS NULL
UNION ALL
SELECT 'Technician.MID -> StationManager.UID' AS CheckName, COUNT(*) AS Violations
FROM Technician C LEFT JOIN StationManager P ON C.MID = P.UID
WHERE C.MID IS NOT NULL AND P.UID IS NULL
UNION ALL
SELECT 'MaintenanceTicket.PID -> ChargingPort.Port_ID' AS CheckName, COUNT(*) AS Violations
FROM MaintenanceTicket C LEFT JOIN ChargingPort P ON C.PID = P.Port_ID
WHERE C.PID IS NOT NULL AND P.Port_ID IS NULL
UNION ALL
SELECT 'MaintenanceTicket.MID -> StationManager.UID' AS CheckName, COUNT(*) AS Violations
FROM MaintenanceTicket C LEFT JOIN StationManager P ON C.MID = P.UID
WHERE C.MID IS NOT NULL AND P.UID IS NULL
UNION ALL
SELECT 'MaintenanceTicket.TechID -> Technician.Technician_ID' AS CheckName, COUNT(*) AS Violations
FROM MaintenanceTicket C LEFT JOIN Technician P ON C.TechID = P.Technician_ID
WHERE C.TechID IS NOT NULL AND P.Technician_ID IS NULL;

-- C. Business rule checks
SELECT 'Session vehicle does not belong to the reservation''s driver' AS CheckName, COUNT(*) AS Violations
FROM ChargingSession S JOIN Reservation R ON S.RID = R.Res_ID JOIN Vehicle V ON S.VID = V.Vehicle_ID WHERE V.DID <> R.DID
UNION ALL
SELECT 'Session port differs from the reserved port' AS CheckName, COUNT(*) AS Violations
FROM ChargingSession S JOIN Reservation R ON S.RID = R.Res_ID WHERE S.PID <> R.PID
UNION ALL
SELECT 'Session tariff belongs to another station' AS CheckName, COUNT(*) AS Violations
FROM ChargingSession S JOIN ChargingPort P ON S.PID = P.Port_ID JOIN Tariff T ON S.TID = T.Tariff_ID WHERE T.SID <> P.SID
UNION ALL
SELECT 'Vehicle not compatible with the port type used' AS CheckName, COUNT(*) AS Violations
FROM ChargingSession S JOIN ChargingPort P ON S.PID = P.Port_ID WHERE NOT EXISTS (SELECT * FROM Vehicle_Port_Compatibility C WHERE C.VID = S.VID AND C.PTID = P.PTID)
UNION ALL
SELECT 'Payment driver differs from the session''s reservation driver' AS CheckName, COUNT(*) AS Violations
FROM PaymentTransaction PT JOIN ChargingSession S ON PT.SessID = S.Session_ID JOIN Reservation R ON S.RID = R.Res_ID WHERE PT.DID <> R.DID
UNION ALL
SELECT 'Payment amount differs from the session cost' AS CheckName, COUNT(*) AS Violations
FROM PaymentTransaction PT JOIN ChargingSession S ON PT.SessID = S.Session_ID WHERE PT.Amount <> S.Total_Cost
UNION ALL
SELECT 'Maintenance ticket manager does not manage the port''s station' AS CheckName, COUNT(*) AS Violations
FROM MaintenanceTicket M JOIN ChargingPort P ON M.PID = P.Port_ID JOIN ChargingStation ST ON P.SID = ST.Station_ID WHERE M.MID <> ST.MID
UNION ALL
SELECT 'Technician does not work for the ticket''s manager' AS CheckName, COUNT(*) AS Violations
FROM MaintenanceTicket M JOIN Technician T ON M.TechID = T.Technician_ID WHERE T.MID <> M.MID
UNION ALL
SELECT 'Occupied port without an active session' AS CheckName, COUNT(*) AS Violations
FROM ChargingPort P WHERE P.Status = 'Occupied' AND NOT EXISTS (SELECT * FROM ChargingSession S WHERE S.PID = P.Port_ID AND S.End_Time IS NULL)
UNION ALL
SELECT 'Active session on a port that is not Occupied' AS CheckName, COUNT(*) AS Violations
FROM ChargingSession S JOIN ChargingPort P ON S.PID = P.Port_ID WHERE S.End_Time IS NULL AND P.Status <> 'Occupied'
UNION ALL
SELECT 'Overlapping non-cancelled reservations on the same port' AS CheckName, COUNT(*) AS Violations
FROM Reservation R1 JOIN Reservation R2 ON R1.PID = R2.PID AND R1.Res_ID < R2.Res_ID WHERE R1.Status <> 'Cancelled' AND R2.Status <> 'Cancelled' AND R1.Start_Time < R2.End_Time AND R2.Start_Time < R1.End_Time
UNION ALL
SELECT 'Duplicate emails' AS CheckName, COUNT(*) AS Violations
FROM (SELECT Email FROM Users GROUP BY Email HAVING COUNT(*) > 1) D
UNION ALL
SELECT 'Invalid Users.Status' AS CheckName, COUNT(*) AS Violations
FROM Users WHERE Status NOT IN ('Active','Suspended')
UNION ALL
SELECT 'Invalid ChargingStation.Status' AS CheckName, COUNT(*) AS Violations
FROM ChargingStation WHERE Status NOT IN ('Pending','Approved','Rejected')
UNION ALL
SELECT 'Invalid ChargingPort.Status' AS CheckName, COUNT(*) AS Violations
FROM ChargingPort WHERE Status NOT IN ('Available','Occupied','Maintenance')
UNION ALL
SELECT 'Invalid Reservation.Status' AS CheckName, COUNT(*) AS Violations
FROM Reservation WHERE Status NOT IN ('Confirmed','Completed','Cancelled')
UNION ALL
SELECT 'Invalid PaymentTransaction.Status' AS CheckName, COUNT(*) AS Violations
FROM PaymentTransaction WHERE Status NOT IN ('Paid','Pending','Failed')
UNION ALL
SELECT 'Invalid SupportTicket.Status' AS CheckName, COUNT(*) AS Violations
FROM SupportTicket WHERE Status NOT IN ('Open','In Progress','Resolved')
UNION ALL
SELECT 'Invalid MaintenanceTicket.Status' AS CheckName, COUNT(*) AS Violations
FROM MaintenanceTicket WHERE Status NOT IN ('Open','In Progress','Fixed');
GO
