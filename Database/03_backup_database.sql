-- Full backup
USE master;
GO
BACKUP DATABASE SmartChargingDB
TO DISK = N'C:\Backup\SmartChargingDB.bak'
WITH FORMAT, INIT, NAME = N'SmartChargingDB full backup', STATS = 10;
GO

-- Verify backup
RESTORE VERIFYONLY FROM DISK = N'C:\Backup\SmartChargingDB.bak';
GO
