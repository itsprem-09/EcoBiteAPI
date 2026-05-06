# 🍃 EcoBite - Backend API & Services

EcoBite is a hyper-local, real-time food rescue platform designed to connect food donors (like restaurants, cafes, and bakeries) with local receivers (individuals or charities) to reduce food waste. 

This repository contains the **.NET Core Backend**, built with a focus on real-time spatial data, secure role-based access, and automated background processing.

---

## 🏗️ Tech Stack
*   **Framework:** .NET 8 / C# (ASP.NET Core Web API)
*   **Database:** SQL Server
*   **ORM:** Entity Framework Core
*   **Spatial Data:** NetTopologySuite (Geofencing & Radius Search)
*   **Real-Time Communication:** SignalR (WebSockets)
*   **Background Jobs:** Hangfire (Cron jobs for auto-expiring food)
*   **Authentication:** JWT (JSON Web Tokens)

---

## ⚙️ System Workflow: How It Works

The EcoBite backend operates on a closed-loop system between Donors and Receivers:

1.  **Donation Creation (Donor):** A Donor posts leftover food. The backend captures the exact latitude/longitude and stores it as a spatial `Point` in the database.
2.  **Discovery (Receiver):** Receivers query the `nearby` endpoint. The backend uses NetTopologySuite to calculate distances and returns only active food within a specific radius (e.g., 10km) of the receiver's current GPS location.
3.  **Claiming (Receiver):** A Receiver claims an item. The backend initiates a database transaction, decrements the available stock, and generates a unique `ClaimCode` (GUID) and a 30-minute `PickupDeadline`.
4.  **Real-Time Sync (SignalR):** The moment a claim is made, the backend broadcasts a `ReceiveStockUpdate` event via SignalR. All other users viewing the app see the inventory drop instantly without refreshing their page.
5.  **Verification (Donor & Receiver):** The Receiver shows their QR code (ClaimCode) to the Donor. The Donor scans it, hitting the `verify` endpoint. The backend marks the claim as `PickedUp` and sends a targeted SignalR message to the Receiver's phone confirming the pickup.
6.  **Cleanup (Hangfire):** A Hangfire background worker runs every minute to find claims that passed their 30-minute deadline without being picked up, returning the stock to the active pool.

---

## 🗄️ Database Architecture

The system uses Entity Framework Core with the following primary tables:

### 1. `Users`
Manages authentication and role-based access.
*   `Id` (int, PK)
*   `Username` (string)
*   `Email` (string)
*   `PasswordHash` (string)
*   `Role` (Enum: Donor, Receiver)

### 2. `Donations`
Stores the actual food listings.
*   `Id` (int, PK)
*   `DonorId` (int, FK to Users)
*   `Title`, `Description` (string)
*   `OriginalQuantity`, `RemainingQuantity` (int)
*   `PickupLocation` (Geometry Point - SRID 4326) - *Used for radius calculations.*
*   `AddressText` (string)
*   `ExpiryDateTime` (datetime)
*   `Status` (Enum: Active, Completed, Expired)
*   `Price` (decimal)
*   `RowVersion` (timestamp) - *Used for concurrency control to prevent double-booking.*

### 3. `Claims`
Tracks user reservations.
*   `Id` (int, PK)
*   `DonationId` (int, FK)
*   `ReceiverId` (int, FK)
*   `QuantityClaimed` (int)
*   `Status` (Enum: Reserved, PickedUp, Expired, Cancelled)
*   `ClaimedAt`, `PickupDeadline`, `PickedUpAt` (datetime)
*   `ClaimCode` (Guid) - *The value embedded in the QR Code.*

### 4. `PickupVerifications`
Audit trail for completed pickups.
*   `Id` (int, PK)
*   `ClaimId` (int, FK)
*   `VerifiedByUserId` (int, FK)
*   `ScannedAt` (datetime)
*   `IsSuccessful` (bool)

---

## 🚀 Key API Endpoints

### Auth `[Route("api/Auth")]`
*   `POST /login`: Authenticates user, returns JWT with standard Microsoft Claims URI.
*   `POST /register`: Registers new Donor/Receiver.

### Donations `[Route("api/Donation")]`
*   `POST /`: Creates a new donation (Requires `Donor` role).
*   `GET /nearby?lat={lat}&lng={lng}&radiusKm={rad}`: Uses spatial math to find food.
*   `GET /my-donations`: Returns all active listings for the logged-in Donor.

### Claims `[Route("api/Claims")]`
*   `POST /`: Reserves an item. Generates QR GUID. Broadcasts SignalR update.
*   `GET /my-claims`: Gets active and historical claims for the Receiver.
*   `POST /verify`: Donor verifies the GUID. Updates claim status and pings Receiver.

---

## 🛠️ Challenges & Solutions

During the development of this backend and its integration with the React frontend, several complex issues were encountered and resolved:

### 1. SignalR CORS Wildcard Conflict
*   **The Issue:** The browser threw a CORS error: `The value of the 'Access-Control-Allow-Origin' header must not be the wildcard '*' when credentials mode is 'include'.`
*   **The Cause:** SignalR requires `.AllowCredentials()` to pass tokens/cookies. However, web security standards forbid returning a wildcard (`*`) when credentials are allowed.
*   **The Solution:** In `Program.cs`, `.WithOrigins()` was replaced with `.SetIsOriginAllowed(origin => true)`. This securely echoed the exact origin URL back to the client instead of using a wildcard, satisfying the browser's security policy while allowing SignalR to connect.

### 2. Enum JSON Serialization Mismatch
*   **The Issue:** The frontend was checking for string statuses (e.g., `if (status === 'Reserved')`), but the backend was sending integers (e.g., `{"status": 0}`).
*   **The Solution:** Configured the .NET JSON Serializer to translate Enums into Strings globally by adding `options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());` in the `AddControllers()` setup.

### 3. Spatial Data (GeoJSON) Parsing Crash
*   **The Issue:** `Program.cs` threw an assembly reference error regarding `NetTopologySuite.IO.Converters`.
*   **The Solution:** Installed the specific JSON conversion package for NetTopologySuite (`NetTopologySuite.IO.GeoJSON4STJ`) and explicitly registered `new GeoJsonConverterFactory()` to allow .NET to serialize spatial `Point` data into JSON coordinates for the frontend map.

---

## 💻 Local Setup Instructions

1.  **Clone the Repo:**
    ```bash
    git clone [repository-url]
    cd EcoBite
    ```
2.  **Database Setup:**
    *   Ensure SQL Server is running.
    *   Update the `DefaultConnection` string in `appsettings.json`.
    *   Run migrations:
        ```bash
        dotnet ef database update
        ```
3.  **Run the Server:**
    ```bash
    dotnet run
    ```
    *The API will be available at `https://localhost:7162`.*
4.  **Swagger UI:** Navigate to `https://localhost:7162/swagger` to explore and test the API endpoints interactively.

---
*Built for a greener future. 🌍*