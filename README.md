# System Resource Management System (SRMS)
**Client:** Information Network Security Administration (INSA)  
**Role:** Full-Stack & Systems Security Developer (3rd-Year Engineering Project)

## Overview
A centralized system resource monitoring and USB/IP device access control platform built with **ASP.NET Core MVC**, **TCP Socket Programming**, **ASP.NET Identity (RBAC)**, **SQL Server**, and **NLog**.

## Architecture
- **`SRMS.Web`**: ASP.NET Core 8 MVC web dashboard hosting a background `TcpListener` (`SocketServerService`) on port `9050`, Role-Based Access Control (`Admin`, `SecurityAuditor`, `Operator`), Entity Framework Core with SQL Server, and structured security auditing with `NLog`.
- **`SRMS.DesktopAgent`**: Cross-platform C# console agent that streams endpoint CPU/RAM telemetry and intercepts USB/IP hardware attachment events over raw TCP sockets.

## How to Run in VS Code
1. Open the `SystemResourceManagement` folder in **VS Code**.
2. Open two integrated terminals:
   - **Terminal 1 (Web Portal & Socket Server):**
     ```bash
     cd SRMS.Web
     dotnet run
     ```
   - **Terminal 2 (Desktop Endpoint Agent):**
     ```bash
     cd SRMS.DesktopAgent
     dotnet run
     ```
3. Open the browser URL printed in Terminal 1 (e.g., `https://localhost:7142` or `http://localhost:5142`) and log in with:
   - **Email:** `admin@insa.gov.et`
   - **Password:** `Insa@2026!`
