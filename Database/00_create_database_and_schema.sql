IF DB_ID(N'SmartChargingDB') IS NULL CREATE DATABASE SmartChargingDB;
GO
USE SmartChargingDB;
GO

CREATE TABLE Users (
    User_ID INT PRIMARY KEY,
    F_name VARCHAR(50) NOT NULL,
    Sec_Name VARCHAR(50) NULL,
    Last_name VARCHAR(50) NOT NULL,
    Email VARCHAR(100) NULL,
    Password VARCHAR(255) NOT NULL,
    Phone_Number CHAR(11) NOT NULL,
    Status VARCHAR(30) NOT NULL,
    Created_At DATETIME NULL
);

CREATE TABLE Driver (
    UID INT PRIMARY KEY,
    FOREIGN KEY (UID) REFERENCES Users(User_ID)
);

CREATE TABLE StationManager (
    UID INT PRIMARY KEY,
    FOREIGN KEY (UID) REFERENCES Users(User_ID)
);

CREATE TABLE Admin (
    UID INT PRIMARY KEY,
    Admin_Role VARCHAR(50) NULL,
    FOREIGN KEY (UID) REFERENCES Users(User_ID)
);

CREATE TABLE Vehicle (
    Vehicle_ID INT PRIMARY KEY,
    Plate_Number VARCHAR(20) NOT NULL,
    Model VARCHAR(100) NULL,
    DID INT NOT NULL,
    FOREIGN KEY (DID) REFERENCES Driver(UID)
);

CREATE TABLE PortType (
    PortType_ID INT PRIMARY KEY,
    Type_Name VARCHAR(50) NOT NULL,
    Power_Rating DECIMAL(6,2) NULL
);

CREATE TABLE Vehicle_Port_Compatibility (
    VID INT NOT NULL,
    PTID INT NOT NULL,
    PRIMARY KEY (VID, PTID),
    FOREIGN KEY (VID) REFERENCES Vehicle(Vehicle_ID),
    FOREIGN KEY (PTID) REFERENCES PortType(PortType_ID)
);

CREATE TABLE ChargingStation (
    Station_ID INT PRIMARY KEY,
    Name VARCHAR(100) NOT NULL,
    Location VARCHAR(255) NOT NULL,
    Status VARCHAR(30) NOT NULL,
    MID INT NOT NULL,
    AID INT NULL,
    Approve_Date DATETIME NULL,
    FOREIGN KEY (MID) REFERENCES StationManager(UID),
    FOREIGN KEY (AID) REFERENCES Admin(UID)
);

CREATE TABLE ChargingPort (
    Port_ID INT PRIMARY KEY,
    Port_Number INT NOT NULL,
    Max_Power_kW DECIMAL(6,2) NULL,
    Status VARCHAR(30) NOT NULL,
    SID INT NOT NULL,
    PTID INT NOT NULL,
    FOREIGN KEY (SID) REFERENCES ChargingStation(Station_ID),
    FOREIGN KEY (PTID) REFERENCES PortType(PortType_ID)
);

CREATE TABLE Tariff (
    Tariff_ID INT PRIMARY KEY,
    Tariff_Name VARCHAR(100) NULL,
    Price_Per_kWh DECIMAL(10,2) NOT NULL,
    Effective_From DATETIME NULL,
    Effective_To DATETIME NULL,
    SID INT NOT NULL,
    FOREIGN KEY (SID) REFERENCES ChargingStation(Station_ID)
);

CREATE TABLE Reservation (
    Res_ID INT PRIMARY KEY,
    Booking_Time DATETIME NULL,
    Start_Time DATETIME NOT NULL,
    End_Time DATETIME NULL,
    Status VARCHAR(30) NOT NULL,
    DID INT NOT NULL,
    PID INT NOT NULL,
    FOREIGN KEY (DID) REFERENCES Driver(UID),
    FOREIGN KEY (PID) REFERENCES ChargingPort(Port_ID)
);

CREATE TABLE ChargingSession (
    Session_ID INT PRIMARY KEY,
    Start_Time DATETIME NOT NULL,
    End_Time DATETIME NULL,
    Energy_Consumed DECIMAL(10,2) NULL,
    Total_Cost DECIMAL(10,2) NULL,
    RID INT NOT NULL,
    PID INT NOT NULL,
    VID INT NOT NULL,
    TID INT NOT NULL,
    FOREIGN KEY (RID) REFERENCES Reservation(Res_ID),
    FOREIGN KEY (PID) REFERENCES ChargingPort(Port_ID),
    FOREIGN KEY (VID) REFERENCES Vehicle(Vehicle_ID),
    FOREIGN KEY (TID) REFERENCES Tariff(Tariff_ID)
);

CREATE TABLE PaymentTransaction (
    Transaction_ID INT PRIMARY KEY,
    Amount DECIMAL(10,2) NOT NULL,
    Method VARCHAR(50) NULL,
    Status VARCHAR(30) NOT NULL,
    Created_At DATETIME NULL,
    SessID INT NOT NULL,
    DID INT NOT NULL,
    FOREIGN KEY (SessID) REFERENCES ChargingSession(Session_ID),
    FOREIGN KEY (DID) REFERENCES Driver(UID)
);

CREATE TABLE Review (
    Review_ID INT PRIMARY KEY,
    Rating INT NOT NULL,
    Comment VARCHAR(500) NULL,
    Review_Date DATETIME NULL,
    SessID INT NOT NULL,
    MID INT NULL,
    Respond_Date DATETIME NULL,
    FOREIGN KEY (SessID) REFERENCES ChargingSession(Session_ID),
    FOREIGN KEY (MID) REFERENCES StationManager(UID)
);

CREATE TABLE SupportTicket (
    Ticket_ID INT PRIMARY KEY,
    Subject VARCHAR(150) NOT NULL,
    Description VARCHAR(500) NULL,
    Status VARCHAR(30) NOT NULL,
    Created_Date DATETIME NULL,
    DID INT NOT NULL,
    AID INT NULL,
    Solve_Date DATETIME NULL,
    SID INT NULL,
    PID INT NULL,
    TransID INT NULL,
    FOREIGN KEY (DID) REFERENCES Driver(UID),
    FOREIGN KEY (AID) REFERENCES Admin(UID),
    FOREIGN KEY (SID) REFERENCES ChargingStation(Station_ID),
    FOREIGN KEY (PID) REFERENCES ChargingPort(Port_ID),
    FOREIGN KEY (TransID) REFERENCES PaymentTransaction(Transaction_ID)
);

CREATE TABLE Technician (
    Technician_ID INT PRIMARY KEY,
    Name VARCHAR(100) NOT NULL,
    Specialty VARCHAR(100) NULL,
    Phone CHAR(11) NOT NULL,
    MID INT NOT NULL,
    FOREIGN KEY (MID) REFERENCES StationManager(UID)
);

CREATE TABLE MaintenanceTicket (
    Ticket_ID INT PRIMARY KEY,
    Issue_Description VARCHAR(500) NULL,
    Status VARCHAR(30) NOT NULL,
    Created_Time DATETIME NULL,
    PID INT NOT NULL,
    MID INT NOT NULL,
    TechID INT NULL,
    Fix_Date DATETIME NULL,
    FOREIGN KEY (PID) REFERENCES ChargingPort(Port_ID),
    FOREIGN KEY (MID) REFERENCES StationManager(UID),
    FOREIGN KEY (TechID) REFERENCES Technician(Technician_ID)
);
GO
