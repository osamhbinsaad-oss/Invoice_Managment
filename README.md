# Invoice Management API

A RESTful API for managing invoices, customers, and items, built with ASP.NET Core Web API and Microsoft SQL Server.

The application supports invoice creation, invoice retrieval, customer-based filtering, pagination, inventory management, financial calculations, and idempotent request handling.

**GitHub Repository:**  
[https://github.com/osamhbinsaad-oss/Invoice_Managment](https://github.com/osamhbinsaad-oss/Invoice_Managment)

---

## Table of Contents

1. [Project Overview](#1-project-overview)
2. [Technologies](#2-technologies)
3. [Architecture](#3-architecture)
4. [Database Design](#4-database-design)
5. [Financial Calculation Rules](#5-financial-calculation-rules)
6. [Prerequisites](#6-prerequisites)
7. [Installation and Setup](#7-installation-and-setup)
8. [API Endpoints](#8-api-endpoints)
9. [API Usage Examples](#9-api-usage-examples)
10. [Idempotency](#10-idempotency)
11. [Error Handling](#11-error-handling)
12. [Testing](#12-testing)

---

## 1. Project Overview

Invoice Management API is a backend application designed to manage customer invoices and their associated items.

The system provides the following capabilities:

- Create invoices for existing customers.
- Retrieve invoice details by ID.
- Retrieve all invoices with pagination.
- Filter invoices by customer name.
- Automatically calculate invoice subtotals, tax amounts, and totals.
- Validate item availability and update inventory quantities.
- Prevent duplicate invoice creation using Idempotency Keys.
- Handle errors through centralized exception handling.

The application uses SQL Server Stored Procedures for database operations and ADO.NET for data access.

---

## 2. Technologies

| Technology | Purpose |
|---|---|
| C# | Programming language |
| ASP.NET Core Web API | API development |
| .NET 9 | Target framework |
| Microsoft SQL Server | Relational database |
| ADO.NET | Database connectivity and data access |
| Microsoft.Data.SqlClient | SQL Server data provider |
| SQL Server Stored Procedures | Database operations |
| Table-Valued Parameters | Passing invoice items to stored procedures |
| SHA-256 | Request hashing for idempotency |
| Swagger / OpenAPI | API documentation and testing |
| Git & GitHub | Version control and source code hosting |

**Note:** Entity Framework Core is not used in this project.

---

## 3. Architecture

The project follows a Three-Layer Architecture combined with the Repository Pattern and Dependency Injection.

### Project Structure

```text
Invoice_Managment/
?
??? InvoiceManagement/
?   ??? Controllers/
?   ?   ??? InvoiceController.cs
?   ??? Properties/
?   ??? Program.cs
?   ??? appsettings.json
?   ??? InvoiceManagement.csproj
?
??? Invoice.Business/
?   ??? DTOs/
?   ??? Interfaces/
?   ??? Services/
?   ??? Exceptions/
?
??? Invoice.Data/
?   ??? Repositories/
?   ??? Infrastructure/
?
??? Database/
?   ??? Database Initialization Script
?
??? Invoice_Managment.sln
```

*The structure above illustrates the main project components. Actual folders and filenames may differ.*

### Layer Responsibilities

#### 1. API Layer — InvoiceManagement

Responsible for handling HTTP requests and responses.

Responsibilities:

- Exposes REST API endpoints.
- Receives and binds request data.
- Calls Business Layer services.
- Returns appropriate HTTP status codes.
- Configures dependency injection and middleware.
- Provides Swagger documentation in the Development environment.

#### 2. Business Layer — Invoice.Business

Contains the application's business logic.

Responsibilities:

- Validates incoming requests.
- Generates SHA-256 request hashes.
- Defines service and repository interfaces.
- Contains DTOs.
- Defines business-related exceptions.
- Coordinates business operations.

#### 3. Data Access Layer — Invoice.Data

Responsible for communication with SQL Server.

Responsibilities:

- Implements repository interfaces.
- Executes SQL Server Stored Procedures using ADO.NET.
- Handles database connections.
- Passes parameters to stored procedures.
- Maps database results to DTOs.

### Design Patterns

- **Three-Layer Architecture:** Separates API, business logic, and data access responsibilities.
- **Repository Pattern:** Separates database operations from business logic.
- **Dependency Injection:** Manages dependencies between application components.

---

## 4. Database Design

The application uses Microsoft SQL Server and consists of five main tables.

| Table | Description |
|---|---|
| Customers | Stores customer information. |
| Items | Stores item names, prices, and available stock quantities. |
| Invoices | Stores invoice header information and financial totals. |
| InvoiceItems | Stores invoice line items, including historical item names and prices. |
| IdempotencyKeys | Stores idempotency keys, request hashes, and associated invoice IDs. |

### Database Relationships

- One customer can have multiple invoices.
- One invoice can contain multiple invoice items.
- One item can appear in multiple invoice items.
- An idempotency key is associated with the invoice created by its request.

### Database Constraints and Indexes

The database uses appropriate constraints to maintain data integrity, including:

- Primary Keys.
- Foreign Keys.
- NOT NULL constraints.
- CHECK constraints.
- UNIQUE constraints.
- Indexes for commonly queried columns.

### Database Initialization

The repository includes a single SQL initialization script responsible for creating:

1. The `InvoiceManagementDB` database.
2. All required tables.
3. Primary and foreign keys.
4. Check and unique constraints.
5. Required indexes.
6. The `dbo.InvoiceItemInput` table-valued parameter type.
7. All required stored procedures.

The script should be executed using SQL Server Management Studio (SSMS) before running the API.

### Stored Procedures

| Stored Procedure | Purpose |
|---|---|
| `dbo.usp_Invoices_Create` | Creates an invoice, validates inventory, calculates totals, and handles idempotency. |
| `dbo.usp_Invoices_GetById` | Retrieves invoice details and associated items. |
| `dbo.usp_Invoices_GetAll` | Retrieves invoices with filtering and pagination. |

---

## 5. Financial Calculation Rules

The application uses the following financial rules:

| Rule | Value |
|---|---|
| Tax Rate | 15% |
| Tax Rate (decimal) | 0.15 |
| Unit Price Precision | DECIMAL(18,2) |
| Quantity Precision | DECIMAL(18,3) |
| Line Total Precision | 2 decimal places |
| Tax Amount Precision | 2 decimal places |

### Calculation Process

1. Calculate each invoice item's line total.
2. Round each line total to two decimal places.
3. Calculate the subtotal by summing the rounded line totals.
4. Calculate the tax amount using the 15% tax rate.
5. Round the tax amount to two decimal places.
6. Calculate the final invoice total.

**Formula:**

```text
LineTotal = ROUND(Quantity × UnitPrice, 2)

Subtotal = SUM(LineTotal)

TaxAmount = ROUND(Subtotal × 0.15, 2)

Total = Subtotal + TaxAmount
```

The server calculates all financial values. Clients cannot determine or override invoice prices, tax amounts, or totals.

---

## 6. Prerequisites

Before running the application, install:

- .NET 9 SDK.
- Microsoft SQL Server.
- SQL Server Management Studio (SSMS).
- Visual Studio 2022 or Visual Studio Code.
- Postman (optional, for API testing).

---

## 7. Installation and Setup

### Step 1: Clone the Repository

```bash
git clone https://github.com/osamhbinsaad-oss/Invoice_Managment.git
```

Navigate to the repository directory:

```bash
cd Invoice_Managment
```

### Step 2: Initialize the Database

1. Open SQL Server Management Studio.
2. Connect to your SQL Server instance.
3. Locate the database initialization SQL script in the repository.
4. Open the script.
5. Execute the entire script.

This creates the database and all required database objects, including tables, indexes, constraints, the table-valued parameter type, and stored procedures.

### Step 3: Configure the Connection String

Open `appsettings.json` in the API project.

Configure the SQL Server connection string:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.;Database=InvoiceManagementDB;Trusted_Connection=True;TrustServerCertificate=True;"
  }
}
```

For SQL Server Express:

```text
Server=.\SQLEXPRESS;Database=InvoiceManagementDB;Trusted_Connection=True;TrustServerCertificate=True;
```

Update the server name and authentication settings according to your SQL Server configuration.

### Step 4: Restore Dependencies

From the solution directory:

```bash
dotnet restore
```

### Step 5: Build the Solution

```bash
dotnet build
```

### Step 6: Run the API

Navigate to the API project directory:

```bash
cd InvoiceManagement
```

Run the application:

```bash
dotnet run
```

When the application runs in the Development environment, Swagger UI is enabled.

Open the Swagger URL displayed in the terminal.

**Note:** Swagger is configured to run only in the Development environment.

---

## 8. API Endpoints

Base URL:

```text
/api/Invoice
```

| HTTP Method | Endpoint | Description |
|---|---|---|
| POST | `/api/Invoice` | Creates a new invoice. |
| GET | `/api/Invoice/{id}` | Retrieves an invoice by ID. |
| GET | `/api/Invoice` | Retrieves invoices with optional filtering and pagination. |

---

## 9. API Usage Examples

The following examples use fictional grocery store data for demonstration purposes.

### Sample Data

The following items represent example records that should exist in the `Items` table.

| Item ID | Item Name | Unit Price (YER) |
|---:|---|---:|
| 1 | Basmati Rice 10 KG | 18,000 |
| 2 | Cooking Oil 1.8 L | 4,200 |
| 3 | Sugar 5 KG | 6,500 |
| 4 | Nido Milk 900g | 9,800 |
| 5 | Tea 450g | 3,100 |
| 6 | Pasta (6 Packs) | 2,700 |
| 7 | Tuna (4 Cans) | 3,600 |
| 8 | Flour 10 KG | 9,500 |
| 9 | Sidr Honey 500g | 22,000 |
| 10 | Yemeni Coffee 250g | 5,200 |

**Important:** The IDs above are sample identifiers. Make sure the corresponding customer and item records exist in your database before executing the requests. The examples assume that the customer IDs match the values shown in the requests.

### 9.1 Create Invoice

**HTTP Method:** POST

**Endpoint:**

```http
POST /api/Invoice
```

**Required Header:**

```http
Idempotency-Key: 12345678-1234-1234-1234-123456789012
```

**Request Body:**

Example: Invoice for Mohamed Al-Humairi.

```json
{
  "customerId": 1,
  "items": [
    {
      "itemId": 1,
      "quantity": 1
    },
    {
      "itemId": 3,
      "quantity": 2
    }
  ]
}
```

**Expected Financial Calculation:**

| Description | Amount (YER) |
|---|---:|
| Basmati Rice × 1 | 18,000.00 |
| Sugar × 2 | 13,000.00 |
| Subtotal | 31,000.00 |
| Tax (15%) | 4,650.00 |
| **Total** | **35,650.00** |

**Successful Response:**

HTTP `201 Created`

```json
{
  "invoiceId": 1001
}
```

The actual invoice ID is generated by the database.

### 9.2 Create Another Invoice

Example: Invoice for Fatima Al-Ariqi.

```http
POST /api/Invoice
```

Header:

```http
Idempotency-Key: 22345678-1234-1234-1234-123456789012
```

Request Body:

```json
{
  "customerId": 2,
  "items": [
    {
      "itemId": 5,
      "quantity": 3
    }
  ]
}
```

**Expected Calculation:**

| Description | Amount (YER) |
|---|---:|
| Tea × 3 | 9,300.00 |
| Subtotal | 9,300.00 |
| Tax (15%) | 1,395.00 |
| **Total** | **10,695.00** |

### 9.3 Create Invoice with Multiple Items

Example: Invoice for Abdullah Al-Shami.

```http
POST /api/Invoice
```

Header:

```http
Idempotency-Key: 32345678-1234-1234-1234-123456789012
```

Request Body:

```json
{
  "customerId": 3,
  "items": [
    {
      "itemId": 9,
      "quantity": 1
    },
    {
      "itemId": 10,
      "quantity": 2
    },
    {
      "itemId": 7,
      "quantity": 1
    }
  ]
}
```

**Expected Calculation:**

| Description | Amount (YER) |
|---|---:|
| Sidr Honey × 1 | 22,000.00 |
| Yemeni Coffee × 2 | 10,400.00 |
| Tuna × 1 | 3,600.00 |
| Subtotal | 36,000.00 |
| Tax (15%) | 5,400.00 |
| **Total** | **41,400.00** |

### 9.4 Get Invoice By ID

**HTTP Method:** GET

```http
GET /api/Invoice/1001
```

**Successful Response:**

HTTP `200 OK`

```json
{
  "invoiceId": 1001,
  "customerId": 1,
  "customerName": "Mohamed Al-Humairi",
  "invoiceDate": "2026-11-26T10:30:00",
  "subtotal": 31000.00,
  "taxRate": 0.15,
  "taxAmount": 4650.00,
  "total": 35650.00,
  "items": [
    {
      "invoiceItemId": 1,
      "itemId": 1,
      "itemName": "Basmati Rice 10 KG",
      "quantity": 1.000,
      "unitPrice": 18000.00,
      "lineTotal": 18000.00
    },
    {
      "invoiceItemId": 2,
      "itemId": 3,
      "itemName": "Sugar 5 KG",
      "quantity": 2.000,
      "unitPrice": 6500.00,
      "lineTotal": 13000.00
    }
  ]
}
```

*This is an illustrative response. The IDs and invoice date will be generated by the application.*

### 9.5 Get All Invoices

**HTTP Method:** GET

```http
GET /api/Invoice
```

### 9.6 Filter Invoices by Customer Name

```http
GET /api/Invoice?customerName=Mohamed
```

The search uses customer name prefix matching.

### 9.7 Pagination

```http
GET /api/Invoice?pageNumber=1&pageSize=10
```

### 9.8 Combine Filtering and Pagination

```http
GET /api/Invoice?customerName=Mohamed&pageNumber=1&pageSize=10
```

The API returns a paginated result containing the invoice records and pagination metadata.

---

## 10. Idempotency

The application implements idempotency to prevent duplicate invoice creation when clients retry requests.

It uses two values:

### Idempotency-Key

- Generated by the client.
- Sent through the `Idempotency-Key` HTTP header.
- Identifies a specific invoice creation operation.
- Must be a valid, non-empty GUID.

### RequestHash

- Generated internally by the Business Layer.
- Uses the SHA-256 hashing algorithm.
- Represents the invoice request payload.
- Is not supplied by the client.

### How It Works

1. The client sends an invoice creation request with an Idempotency-Key.
2. The Business Layer generates a SHA-256 hash of the request.
3. The repository passes the key and hash to the stored procedure.
4. The stored procedure checks whether the key already exists.
5. If the key is new, the invoice is created.
6. If the key already exists and the request hash matches, the existing invoice ID is returned.
7. If the key exists but the request hash differs, the request is rejected.

### Idempotency Scenarios

| Scenario | Expected Behavior |
|---|---|
| New key | Create a new invoice. |
| Existing key with the same request | Return the existing invoice ID without creating another invoice. |
| Existing key with a different request | Reject the request with HTTP 409 Conflict. |

This mechanism protects the application against accidental duplicate invoice creation caused by network retries.

---

## 11. Error Handling

The application uses centralized exception handling through ASP.NET Core's exception handling infrastructure.

Business and database-related errors are mapped to appropriate HTTP status codes.

| HTTP Status | Description |
|---|---|
| 200 OK | Request completed successfully. |
| 201 Created | Invoice created successfully. |
| 400 Bad Request | Invalid input or missing required header. |
| 404 Not Found | Customer, item, or invoice not found. |
| 409 Conflict | Idempotency conflict or insufficient stock. |
| 503 Service Unavailable | Service temporarily unavailable. |
| 500 Internal Server Error | Unexpected server-side error. |

The application avoids exposing internal exception details to API clients.

---

## 12. Testing

The API can be tested using:

- Swagger UI.
- Postman.

Recommended test scenarios:

1. Create an invoice with valid data.
2. Create an invoice with multiple items.
3. Retrieve an existing invoice by ID.
4. Retrieve a non-existing invoice.
5. Retrieve all invoices.
6. Filter invoices by customer name.
7. Test pagination.
8. Submit an invoice without an Idempotency-Key.
9. Submit the same request twice using the same Idempotency-Key.
10. Reuse an existing Idempotency-Key with different request data.
11. Submit an invoice with an invalid customer ID.
12. Submit an invoice with an invalid item ID.
13. Submit an invoice with an invalid quantity.
14. Submit an invoice with insufficient stock.
15. Verify that inventory quantities are updated correctly.

---

## Author

**Project:** Invoice Management API  
**Framework:** ASP.NET Core Web API (.NET 9)  
**Database:** Microsoft SQL Server  
**Data Access:** ADO.NET  
**Repository:** [Invoice_Managment](https://github.com/osamhbinsaad-oss/Invoice_Managment)

