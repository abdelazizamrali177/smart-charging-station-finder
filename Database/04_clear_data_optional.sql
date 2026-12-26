-- Delete all rows
USE SmartChargingDB;
GO
BEGIN TRANSACTION;
DELETE FROM MaintenanceTicket;
DELETE FROM SupportTicket;
DELETE FROM Review;
DELETE FROM PaymentTransaction;
DELETE FROM ChargingSession;
DELETE FROM Reservation;
DELETE FROM Technician;
DELETE FROM Tariff;
DELETE FROM ChargingPort;
DELETE FROM ChargingStation;
DELETE FROM Vehicle_Port_Compatibility;
DELETE FROM Vehicle;
DELETE FROM PortType;
DELETE FROM StationManager;
DELETE FROM Driver;
DELETE FROM Admin;
DELETE FROM Users;
COMMIT TRANSACTION;
GO
