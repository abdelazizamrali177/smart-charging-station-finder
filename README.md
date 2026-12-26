# ⚡ Smart Charging Station Finder (`SmartChargingApp`)

A full-stack web application for discovering EV charging stations, managing bay reservations and live charging sessions, and administering charging network operations. Built with **ASP.NET Core Razor Pages (.NET 8)**, **C#**, and a live **SQL Server** relational database (`SmartChargingDB`) 
![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-ASP.NET%20Core%20Razor%20Pages-239120?logo=csharp&logoColor=white)
![SQL Server](https://img.shields.io/badge/Database-SQL%20Server%20LocalDB-CC2927?logo=microsoftsqlserver&logoColor=white)

---

## Overview

Finding an available, compatible EV charger while managing stations, pricing, and maintenance in one place requires tight relational integrity. **Smart Charging Station Finder** connects **16 operational screens** directly to a **17-table SQL Server database** using parameterized SQL queries and transactions (`Microsoft.Data.SqlClient`).

### Key Highlights
- **3 Role-Based Dashboards:** Dedicated workflows and sidebar navigation for **EV Drivers**, **Station Managers**, and **Administrators**.
- **Interactive Discovery & Cost Estimator:** Filter approved stations by connector type and vehicle compatibility, explore stations on an interactive Greater Cairo map, and estimate session costs by kWh.
- **Transactional Integrity:** Multi-step actions (user registration, adding vehicles with connector compatibility, starting/completing charging sessions, and generating payments) are wrapped in `SqlTransaction` blocks.
- **Bright & Dark UI Theme:** Modern sidebar layout with a built-in theme toggle and toast notifications.

---

## Features by User Role 

### Account & Authentication 
- **Login & Role Routing:** Authenticates users via SHA-256 password verification, blocks suspended accounts, and routes each role to its dashboard.
- **Sign Up:** Registers new EV Drivers or Station Managers with input validation inside a SQL transaction.
- **Profile & Password Management:** Update contact details (with duplicate-email checks) and securely change passwords.

### EV Driver 
- **Find Charging Stations:** Search approved stations, available bays, active tariffs, and vehicle-compatible connectors.
- **My Vehicles:** Register vehicles and map compatible connector types (`CCS2`, `Type 2`, etc.); prevents deleting vehicles tied to historical sessions.
- **Reservations & Live Sessions:** Book non-overlapping time slots on compatible bays, start live sessions, and complete sessions with automatic cost calculation (`Energy_Consumed × Price_Per_kWh`) and payment logging.
- **Sessions & Reviews:** View charging and payment history, settle pending payments, and submit 1–5 star ratings and comments.
- **Support Tickets:** Submit and track station, port, or payment issues.

### Station Manager 
- **Stations & Tariffs:** Register new charging stations for admin approval and update active per-kWh tariff pricing.
- **Ports & Bookings:** Monitor all bay statuses (`Available`, `Occupied`, `Maintenance`) and view incoming reservations.
- **Maintenance & Technicians:** Assign technicians to open repair tickets and track fix completion.
- **Respond to Reviews:** Review driver feedback and acknowledge or respond directly.
- **Station Revenue Report:** Compare total sessions, kWh delivered, and collected revenue across managed stations.

### Administrator 
- **Stations & Users:** Approve or reject pending station applications and suspend or restore user accounts.
- **Support Tickets & Admins:** Resolve escalated driver support tickets and create new administrator accounts.
- **System Overview Report:** Network-wide KPIs covering collected revenue, total sessions, active users, bay availability, and top-performing stations.

---

# 🎥 Demo Video

## ▶ Watch Airexon Demo
https://github.com/user-attachments/assets/84d47c6f-5382-451e-82cc-66a9215e3360



---
## Tech Stack

| Layer | Technology |
|---|---|
| **Backend** | C#, ASP.NET Core Razor Pages (.NET 8) |
| **Database** | Microsoft SQL Server / `(localdb)\MSSQLLocalDB` (`SmartChargingDB`) |
| **Data Access** | `Microsoft.Data.SqlClient` (v7.1.2) with parameterized queries & `SqlTransaction` |
| **Frontend** | Razor (`.cshtml`), HTML5, CSS3 (Bright/Dark theme), Vanilla JavaScript, HTML5 Canvas |



