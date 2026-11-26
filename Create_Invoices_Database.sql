/*
    Evan Code - Grocery Invoice API
    SQL Server database schema, constraints, indexes, sample data,
    table-valued parameter, and stored procedures.

    Notes:
    - Quantities and stock support fractional values (DECIMAL(18,3)).
    - Prices and monetary amounts use DECIMAL(18,2).
    - The API must send ItemId + Quantity only; prices/names/totals are server-owned.
    - Invoice creation, stock deduction, and idempotency persistence are atomic.
*/

USE master;
GO

IF DB_ID(N'InvoicesManagDb') IS NULL
BEGIN
    CREATE DATABASE InvoicesManagDb;
END;
GO

USE InvoicesManagDb;
GO

/*==============================================================
  1. TABLES
==============================================================*/

/* Drop dependent procedures before dropping their table-valued type. */
IF OBJECT_ID(N'dbo.usp_Invoices_Create', N'P') IS NOT NULL DROP PROCEDURE dbo.usp_Invoices_Create;
IF OBJECT_ID(N'dbo.usp_Invoices_GetById', N'P') IS NOT NULL DROP PROCEDURE dbo.usp_Invoices_GetById;
IF OBJECT_ID(N'dbo.usp_Invoices_GetAll', N'P') IS NOT NULL DROP PROCEDURE dbo.usp_Invoices_GetAll;
GO

IF OBJECT_ID(N'dbo.IdempotencyKeys', N'U') IS NOT NULL DROP TABLE dbo.IdempotencyKeys;
IF OBJECT_ID(N'dbo.InvoiceItems', N'U') IS NOT NULL DROP TABLE dbo.InvoiceItems;
IF OBJECT_ID(N'dbo.Invoices', N'U') IS NOT NULL DROP TABLE dbo.Invoices;
IF OBJECT_ID(N'dbo.Items', N'U') IS NOT NULL DROP TABLE dbo.Items;
IF OBJECT_ID(N'dbo.Customers', N'U') IS NOT NULL DROP TABLE dbo.Customers;
GO

CREATE TABLE dbo.Customers
(
    CustomerId   INT IDENTITY(1,1) NOT NULL,
    CustomerName NVARCHAR(150) NOT NULL,

    CONSTRAINT PK_Customers PRIMARY KEY CLUSTERED (CustomerId),
    CONSTRAINT CK_Customers_CustomerName_NotBlank
        CHECK (LEN(LTRIM(RTRIM(CustomerName))) > 0)
);
GO

CREATE TABLE dbo.Items
(
    ItemId          INT IDENTITY(1,1) NOT NULL,
    ItemName        NVARCHAR(150) NOT NULL,
    UnitPrice       DECIMAL(18,2) NOT NULL,
    QuantityInStock DECIMAL(18,3) NOT NULL
        CONSTRAINT DF_Items_QuantityInStock DEFAULT (0),

    CONSTRAINT PK_Items PRIMARY KEY CLUSTERED (ItemId),
    CONSTRAINT CK_Items_ItemName_NotBlank
        CHECK (LEN(LTRIM(RTRIM(ItemName))) > 0),
    CONSTRAINT CK_Items_UnitPrice_NonNegative
        CHECK (UnitPrice >= 0),
    CONSTRAINT CK_Items_QuantityInStock_NonNegative
        CHECK (QuantityInStock >= 0)
);
GO

CREATE TABLE dbo.Invoices
(
    InvoiceId   INT IDENTITY(1,1) NOT NULL,
    CustomerId  INT NOT NULL,
    InvoiceDate DATETIME2(0) NOT NULL
        CONSTRAINT DF_Invoices_InvoiceDate DEFAULT (SYSUTCDATETIME()),
    Subtotal    DECIMAL(18,2) NOT NULL,
    TaxRate     DECIMAL(5,4) NOT NULL
        CONSTRAINT DF_Invoices_TaxRate DEFAULT (0.1500),
    TaxAmount   DECIMAL(18,2) NOT NULL,
    Total       DECIMAL(18,2) NOT NULL,

    CONSTRAINT PK_Invoices PRIMARY KEY CLUSTERED (InvoiceId),
    CONSTRAINT FK_Invoices_Customers
        FOREIGN KEY (CustomerId) REFERENCES dbo.Customers(CustomerId),
    CONSTRAINT CK_Invoices_Subtotal_NonNegative CHECK (Subtotal >= 0),
    CONSTRAINT CK_Invoices_TaxRate_Range CHECK (TaxRate >= 0 AND TaxRate <= 1),
    CONSTRAINT CK_Invoices_TaxAmount_NonNegative CHECK (TaxAmount >= 0),
    CONSTRAINT CK_Invoices_Total_NonNegative CHECK (Total >= 0),
    CONSTRAINT CK_Invoices_Total_MatchesParts CHECK (Total = Subtotal + TaxAmount),
    CONSTRAINT CK_Invoices_TaxAmount_MatchesRate
        CHECK (TaxAmount = CONVERT(DECIMAL(18,2), ROUND(Subtotal * TaxRate, 2)))
);
GO

CREATE TABLE dbo.InvoiceItems
(
    InvoiceItemId INT IDENTITY(1,1) NOT NULL,
    InvoiceId     INT NOT NULL,
    ItemId        INT NOT NULL,
    ItemName      NVARCHAR(150) NOT NULL,
    Quantity      DECIMAL(18,3) NOT NULL,
    UnitPrice     DECIMAL(18,2) NOT NULL,
    LineTotal     DECIMAL(18,2) NOT NULL,

    CONSTRAINT PK_InvoiceItems PRIMARY KEY CLUSTERED (InvoiceItemId),
    CONSTRAINT FK_InvoiceItems_Invoices
        FOREIGN KEY (InvoiceId) REFERENCES dbo.Invoices(InvoiceId),
    CONSTRAINT FK_InvoiceItems_Items
        FOREIGN KEY (ItemId) REFERENCES dbo.Items(ItemId),
    CONSTRAINT CK_InvoiceItems_ItemName_NotBlank CHECK (LEN(LTRIM(RTRIM(ItemName))) > 0),
    CONSTRAINT CK_InvoiceItems_Quantity_Positive CHECK (Quantity > 0),
    CONSTRAINT CK_InvoiceItems_UnitPrice_NonNegative CHECK (UnitPrice >= 0),
    CONSTRAINT CK_InvoiceItems_LineTotal_NonNegative CHECK (LineTotal >= 0),
    CONSTRAINT CK_InvoiceItems_LineTotal_MatchesQuantityAndPrice
        CHECK (LineTotal = CONVERT(DECIMAL(18,2), ROUND(Quantity * UnitPrice, 2)))
);
GO

CREATE TABLE dbo.IdempotencyKeys
(
    IdempotencyKey UNIQUEIDENTIFIER NOT NULL,
    RequestHash    VARCHAR(64) NOT NULL,
    InvoiceId      INT NULL,
    CreatedAt      DATETIME2(0) NOT NULL
        CONSTRAINT DF_IdempotencyKeys_CreatedAt DEFAULT (SYSUTCDATETIME()),

    CONSTRAINT PK_IdempotencyKeys PRIMARY KEY CLUSTERED (IdempotencyKey),
    CONSTRAINT FK_IdempotencyKeys_Invoices
        FOREIGN KEY (InvoiceId) REFERENCES dbo.Invoices(InvoiceId),
    CONSTRAINT CK_IdempotencyKeys_RequestHash_Length
        CHECK (LEN(RequestHash) = 64)
);
GO

/* A non-null InvoiceId can be associated with at most one idempotency key. */
CREATE UNIQUE NONCLUSTERED INDEX UX_IdempotencyKeys_InvoiceId
    ON dbo.IdempotencyKeys(InvoiceId)
    WHERE InvoiceId IS NOT NULL;
GO

/*==============================================================
  2. PERFORMANCE INDEXES
==============================================================*/

CREATE NONCLUSTERED INDEX IX_Customers_CustomerName
    ON dbo.Customers(CustomerName)
    INCLUDE (CustomerId);
GO

CREATE NONCLUSTERED INDEX IX_Invoices_CustomerId_InvoiceDate
    ON dbo.Invoices(CustomerId, InvoiceDate DESC, InvoiceId DESC)
    INCLUDE (Subtotal, TaxAmount, Total);
GO

CREATE NONCLUSTERED INDEX IX_InvoiceItems_InvoiceId
    ON dbo.InvoiceItems(InvoiceId)
    INCLUDE (ItemId, Quantity, UnitPrice, LineTotal);
GO

CREATE NONCLUSTERED INDEX IX_InvoiceItems_ItemId
    ON dbo.InvoiceItems(ItemId);
GO

/*==============================================================
  3. TABLE-VALUED PARAMETER FOR INVOICE LINES
==============================================================*/
IF TYPE_ID(N'dbo.InvoiceItemInput') IS NOT NULL
    DROP TYPE dbo.InvoiceItemInput;
GO

CREATE TYPE dbo.InvoiceItemInput AS TABLE
(
    ItemId   INT NOT NULL ,
    Quantity DECIMAL(18,3) NOT NULL CHECK (Quantity > 0)
);
GO

/*==============================================================
  4. STORED PROCEDURE: CREATE INVOICE
==============================================================*/
CREATE OR ALTER PROCEDURE dbo.usp_Invoices_Create
    @CustomerId     INT,
    @IdempotencyKey UNIQUEIDENTIFIER,
    @RequestHash    VARCHAR(64),
    @Items          dbo.InvoiceItemInput READONLY
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @ExistingHash VARCHAR(64);
    DECLARE @ExistingInvoiceId INT;
    DECLARE @InvoiceId INT;
    DECLARE @Subtotal DECIMAL(18,2);
    DECLARE @TaxRate DECIMAL(5,4) = 0.1500;
    DECLARE @TaxAmount DECIMAL(18,2);
    DECLARE @Total DECIMAL(18,2);

    BEGIN TRY
        IF @IdempotencyKey IS NULL
            THROW 51000, 'Idempotency-Key is required.', 1;

        IF @RequestHash IS NULL OR DATALENGTH(@RequestHash) <> 64
			 THROW 51001, 'Invalid RequestHash length.', 1;

        IF NOT EXISTS (SELECT 1 FROM @Items)
            THROW 51002, 'An invoice must contain at least one item.', 1;

        IF EXISTS (SELECT 1 FROM @Items WHERE Quantity <= 0)
            THROW 51008, 'Item quantity must be greater than zero.', 1;

        BEGIN TRANSACTION;

        /* Serialize requests that use the same key, including the first insert. */
        SELECT
            @ExistingHash = RequestHash,
            @ExistingInvoiceId = InvoiceId
        FROM dbo.IdempotencyKeys WITH (UPDLOCK, HOLDLOCK)
        WHERE IdempotencyKey = @IdempotencyKey;

        IF @ExistingHash IS NOT NULL
        BEGIN
            IF @ExistingHash <> @RequestHash
                THROW 51003, 'This Idempotency-Key was already used with a different request.', 1;

            IF @ExistingInvoiceId IS NULL
                THROW 51004, 'The previous idempotency operation is incomplete. Please retry later.', 1;

            COMMIT TRANSACTION;

            SELECT @ExistingInvoiceId AS InvoiceId, CAST(1 AS BIT) AS IsDuplicate;
            RETURN;
        END;

        /* Reserve the key in the same transaction as the invoice. */
        INSERT INTO dbo.IdempotencyKeys (IdempotencyKey, RequestHash, InvoiceId)
        VALUES (@IdempotencyKey, @RequestHash, NULL);

        IF NOT EXISTS (SELECT 1 FROM dbo.Customers WHERE CustomerId = @CustomerId)
            THROW 51005, 'Customer was not found.', 1;

        /* Aggregate duplicate ItemIds once per transaction. */
        ;WITH AggregatedItems AS
        (
            SELECT
                ItemId,
                SUM(Quantity) AS TotalQuantity
            FROM @Items
            GROUP BY ItemId
        )
        /* Lock stock rows until commit so concurrent sales cannot oversell stock. */
        SELECT
            agg.ItemId,
            agg.TotalQuantity,
			item.ItemId AS FoundItemId,
            item.ItemName,
            item.UnitPrice,
            item.QuantityInStock
        INTO #LockedItems
        FROM AggregatedItems AS agg
        LEFT JOIN dbo.Items AS item WITH (UPDLOCK, HOLDLOCK)
            ON item.ItemId = agg.ItemId;

        IF EXISTS (SELECT 1 FROM #LockedItems  WHERE FoundItemId IS NULL)
            THROW 51006, 'One or more items do not exist.', 1;

        IF EXISTS (SELECT 1 FROM #LockedItems WHERE QuantityInStock < TotalQuantity)
            THROW 51007, 'Insufficient stock for one or more items.', 1;

        /* Calculate each line using the current database price, then sum rounded lines. */
        SELECT @Subtotal = CONVERT(DECIMAL(18,2), SUM(x.LineTotal))
        FROM
        (
            SELECT CONVERT(DECIMAL(18,2), ROUND(request.Quantity * locked.UnitPrice, 2)) AS LineTotal
            FROM @Items AS request
            INNER JOIN #LockedItems AS locked
                ON locked.ItemId = request.ItemId
        ) AS x;

        SET @TaxAmount = CONVERT(DECIMAL(18,2), ROUND(@Subtotal * @TaxRate, 2));
        SET @Total = @Subtotal + @TaxAmount;

        INSERT INTO dbo.Invoices
            (CustomerId, Subtotal, TaxRate, TaxAmount, Total)
        VALUES
            (@CustomerId, @Subtotal, @TaxRate, @TaxAmount, @Total);

        SET @InvoiceId = CONVERT(INT, SCOPE_IDENTITY());

        /* Keeps original lines from @Items; if you want merged lines per ItemId, insert from #LockedItems instead. */
        INSERT INTO dbo.InvoiceItems
            (InvoiceId, ItemId, ItemName, Quantity, UnitPrice, LineTotal)
        SELECT
            @InvoiceId,
            locked.ItemId,
            locked.ItemName,
            request.Quantity,
            locked.UnitPrice,
            CONVERT(DECIMAL(18,2), ROUND(request.Quantity * locked.UnitPrice, 2))
        FROM @Items AS request
        INNER JOIN #LockedItems AS locked
            ON locked.ItemId = request.ItemId;

        UPDATE item
        SET item.QuantityInStock = item.QuantityInStock - locked.TotalQuantity
        FROM dbo.Items AS item
        INNER JOIN #LockedItems AS locked
            ON locked.ItemId = item.ItemId;

        UPDATE dbo.IdempotencyKeys
        SET InvoiceId = @InvoiceId
        WHERE IdempotencyKey = @IdempotencyKey;

        COMMIT TRANSACTION;

        SELECT @InvoiceId AS InvoiceId, CAST(0 AS BIT) AS IsDuplicate;
    END TRY
    BEGIN CATCH
        IF XACT_STATE() <> 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO
/*==============================================================
  5. STORED PROCEDURE: GET INVOICE BY ID
     Result set 1: invoice header + current customer name
     Result set 2: invoice lines
==============================================================*/
CREATE OR ALTER PROCEDURE dbo.usp_Invoices_GetById
    @InvoiceId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        invoice.InvoiceId,
        invoice.CustomerId,
        customer.CustomerName,
        invoice.InvoiceDate,
        invoice.Subtotal,
        invoice.TaxRate,
        invoice.TaxAmount,
        invoice.Total
    FROM dbo.Invoices AS invoice
    INNER JOIN dbo.Customers AS customer
        ON customer.CustomerId = invoice.CustomerId
    WHERE invoice.InvoiceId = @InvoiceId;

    SELECT
        invoiceItem.InvoiceItemId,
        invoiceItem.InvoiceId,
        invoiceItem.ItemId,
        invoiceItem.ItemName,
        invoiceItem.Quantity,
        invoiceItem.UnitPrice,
        invoiceItem.LineTotal
    FROM dbo.InvoiceItems AS invoiceItem
    WHERE invoiceItem.InvoiceId = @InvoiceId
    ORDER BY invoiceItem.InvoiceItemId;
END;
GO

/*==============================================================
  6. STORED PROCEDURE: SEARCH + PAGINATION
     Result set 1: page rows
     Result set 2: total matching count
==============================================================*/
CREATE OR ALTER PROCEDURE dbo.usp_Invoices_GetAll
    @CustomerName NVARCHAR(150) = NULL,
    @PageNumber   INT = 1,
    @PageSize     INT = 10
AS
BEGIN
    SET NOCOUNT ON;

    IF @PageNumber < 1
        THROW 51020, 'PageNumber must be greater than or equal to 1.', 1;

    IF @PageSize < 1 OR @PageSize > 100
        THROW 51021, 'PageSize must be between 1 and 100.', 1;

    SET @CustomerName = NULLIF(LTRIM(RTRIM(@CustomerName)), N'');

    DECLARE @Offset BIGINT = (CONVERT(BIGINT, @PageNumber) - 1) * @PageSize;

    SELECT
        invoice.InvoiceId,
        invoice.CustomerId,
        customer.CustomerName,
        invoice.InvoiceDate,
        invoice.Subtotal,
        invoice.TaxRate,
        invoice.TaxAmount,
        invoice.Total
    FROM dbo.Invoices AS invoice
    INNER JOIN dbo.Customers AS customer
        ON customer.CustomerId = invoice.CustomerId
    WHERE @CustomerName IS NULL
       OR customer.CustomerName LIKE @CustomerName + N'%'
    ORDER BY invoice.InvoiceDate DESC, invoice.InvoiceId DESC
    OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;

    SELECT COUNT_BIG(*) AS TotalCount
    FROM dbo.Invoices AS invoice
    INNER JOIN dbo.Customers AS customer
        ON customer.CustomerId = invoice.CustomerId
    WHERE @CustomerName IS NULL
       OR customer.CustomerName LIKE @CustomerName + N'%';
END;
GO

/*==============================================================
  7. SAMPLE DATA
==============================================================*/

IF NOT EXISTS (SELECT 1 FROM dbo.Customers WHERE CustomerName = N'أحمد محمد')
    INSERT INTO dbo.Customers (CustomerName) VALUES (N'أحمد محمد');

IF NOT EXISTS (SELECT 1 FROM dbo.Customers WHERE CustomerName = N'محمد سالم')
    INSERT INTO dbo.Customers (CustomerName) VALUES (N'محمد سالم');

IF NOT EXISTS (SELECT 1 FROM dbo.Customers WHERE CustomerName = N'خالد عبدالله')
    INSERT INTO dbo.Customers (CustomerName) VALUES (N'خالد عبدالله');

IF NOT EXISTS (SELECT 1 FROM dbo.Items WHERE ItemName = N'أرز')
    INSERT INTO dbo.Items (ItemName, UnitPrice, QuantityInStock)
    VALUES (N'أرز', 1500.00, 100.000);

IF NOT EXISTS (SELECT 1 FROM dbo.Items WHERE ItemName = N'سكر')
    INSERT INTO dbo.Items (ItemName, UnitPrice, QuantityInStock)
    VALUES (N'سكر', 800.00, 75.000);

IF NOT EXISTS (SELECT 1 FROM dbo.Items WHERE ItemName = N'زيت')
    INSERT INTO dbo.Items (ItemName, UnitPrice, QuantityInStock)
    VALUES (N'زيت', 2500.00, 40.000);

IF NOT EXISTS (SELECT 1 FROM dbo.Items WHERE ItemName = N'دقيق')
    INSERT INTO dbo.Items (ItemName, UnitPrice, QuantityInStock)
    VALUES (N'دقيق', 1200.00, 60.000);
GO

/*==============================================================
  8. QUICK VERIFICATION QUERIES
==============================================================*/
SELECT CustomerId, CustomerName FROM dbo.Customers ORDER BY CustomerId;
SELECT ItemId, ItemName, UnitPrice, QuantityInStock FROM dbo.Items ORDER BY ItemId;
GO
