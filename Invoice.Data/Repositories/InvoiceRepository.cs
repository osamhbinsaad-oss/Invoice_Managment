using Invoice.Business.DTOs;
using Invoice.Business.Exceptions;
using Invoice.Business.Interfaces;
using Invoice.Data.Infrastructure;
using Microsoft.Data.SqlClient;
using System.Data;


namespace Invoice.Data.Repositories
{
    public sealed class InvoiceRepository : IInvoiceRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;

        public InvoiceRepository(
            IDbConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory;
        }



        public async Task<int> CreateAsync(
            CreateInvoiceRequest request,
            Guid idempotencyKey,
            string requestHash)
        {
            try
            {
                await using var connection =
                    _connectionFactory.CreateConnection();

                await using var command = new SqlCommand(
                    "dbo.usp_Invoices_Create",
                    connection);

                command.CommandType = CommandType.StoredProcedure;

                command.Parameters.Add(
                    "@CustomerId",
                    SqlDbType.Int).Value = request.CustomerId;

                command.Parameters.Add(
                    "@IdempotencyKey",
                    SqlDbType.UniqueIdentifier).Value = idempotencyKey;

                command.Parameters.Add(
                    "@RequestHash",
                    SqlDbType.VarChar,
                    64).Value = requestHash;

                var itemsTable = new DataTable();

                itemsTable.Columns.Add("ItemId", typeof(int));
                itemsTable.Columns.Add("Quantity", typeof(decimal));

                foreach (var item in request.Items)
                {
                    itemsTable.Rows.Add(
                        item.ItemId,
                        item.Quantity);
                }

                var itemsParameter = command.Parameters.Add(
                    "@Items",
                    SqlDbType.Structured);

                itemsParameter.TypeName = "dbo.InvoiceItemInput";
                itemsParameter.Value = itemsTable;

                await connection.OpenAsync();

                await using var reader =
                    await command.ExecuteReaderAsync();

                if (!await reader.ReadAsync())
                {
                    throw new InvalidOperationException(
                        "The stored procedure did not return an invoice ID.");
                }

                int invoiceId = reader.GetInt32(
                    reader.GetOrdinal("InvoiceId"));

                bool isDuplicate = reader.GetBoolean(
                    reader.GetOrdinal("IsDuplicate"));

                return invoiceId;
            }

            catch (SqlException ex) when (ex.Number == 51000)
            {
                throw new ArgumentException(
                    "Idempotency-Key is required.");
            }
            catch (SqlException ex) when (ex.Number == 51002)
            {
                throw new ArgumentException(
                    "An invoice must contain at least one item.");
            }
            catch (SqlException ex) when (ex.Number == 51003)
            {
                throw new ConflictException(
                    "This Idempotency-Key was already used with a different request.");
            }
            catch (SqlException ex) when (ex.Number == 51004)
            {
                throw new ServiceUnavailableException(
                    "The previous idempotency operation is incomplete. Please retry later.");
            }
            catch (SqlException ex) when (ex.Number == 51005)
            {
                throw new ResourceNotFoundException(
                    "The specified customer was not found.");
            }
            catch (SqlException ex) when (ex.Number == 51006)
            {
                throw new ResourceNotFoundException(
                    "One or more specified items were not found.");
            }
            catch (SqlException ex) when (ex.Number == 51007)
            {
                throw new ConflictException(
                    "Insufficient stock for one or more items.");
            }
            catch (SqlException ex) when (ex.Number == 51008)
            {
                throw new ArgumentException(
                    "Item quantity must be greater than zero.");
            }


        }

        public async Task<InvoiceDetailsDto?> GetByIdAsync(
    int invoiceId)
        {
            await using var connection =
                _connectionFactory.CreateConnection();

            await using var command = new SqlCommand(
                "dbo.usp_Invoices_GetById",
                connection);

            command.CommandType = CommandType.StoredProcedure;

            command.Parameters.Add(
                "@InvoiceId",
                SqlDbType.Int).Value = invoiceId;

            await connection.OpenAsync();

            await using var reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                return null;
            }

            var invoice = new InvoiceDetailsDto
            {
                InvoiceId = reader.GetInt32(
                    reader.GetOrdinal("InvoiceId")),

                CustomerId = reader.GetInt32(
                    reader.GetOrdinal("CustomerId")),

                CustomerName = reader.GetString(
                    reader.GetOrdinal("CustomerName")),

                InvoiceDate = reader.GetDateTime(
                    reader.GetOrdinal("InvoiceDate")),

                Subtotal = reader.GetDecimal(
                    reader.GetOrdinal("Subtotal")),

                TaxRate = reader.GetDecimal(
                    reader.GetOrdinal("TaxRate")),

                TaxAmount = reader.GetDecimal(
                    reader.GetOrdinal("TaxAmount")),

                Total = reader.GetDecimal(
                    reader.GetOrdinal("Total"))
            };

            if (await reader.NextResultAsync())
            {
                while (await reader.ReadAsync())
                {
                    var item = new InvoiceItemDto
                    {
                        InvoiceItemId = reader.GetInt32(
                            reader.GetOrdinal("InvoiceItemId")),

                        ItemId = reader.GetInt32(
                            reader.GetOrdinal("ItemId")),

                        ItemName = reader.GetString(
                            reader.GetOrdinal("ItemName")),

                        Quantity = reader.GetDecimal(
                            reader.GetOrdinal("Quantity")),

                        UnitPrice = reader.GetDecimal(
                            reader.GetOrdinal("UnitPrice")),

                        LineTotal = reader.GetDecimal(
                            reader.GetOrdinal("LineTotal"))
                    };

                    invoice.Items.Add(item);
                }
            }

            return invoice;
        }


        public async Task<PagedResult<InvoiceListItemDto>> GetAllAsync(
            InvoiceQueryParameters parameters)
        {
            await using var connection =
                _connectionFactory.CreateConnection();

            await using var command = new SqlCommand(
                "dbo.usp_Invoices_GetAll",
                connection);

            command.CommandType = CommandType.StoredProcedure;

            command.Parameters.Add(
                "@CustomerName",
                SqlDbType.NVarChar,
                150).Value = string.IsNullOrWhiteSpace(parameters.CustomerName)
                    ? DBNull.Value
                    : parameters.CustomerName.Trim();

            command.Parameters.Add(
                "@PageNumber",
                SqlDbType.Int).Value = parameters.PageNumber;

            command.Parameters.Add(
                "@PageSize",
                SqlDbType.Int).Value = parameters.PageSize;

            await connection.OpenAsync();

            await using var reader =
                await command.ExecuteReaderAsync();

            var result = new PagedResult<InvoiceListItemDto>
            {
                PageNumber = parameters.PageNumber,
                PageSize = parameters.PageSize
            };

            while (await reader.ReadAsync())
            {
                var invoice = new InvoiceListItemDto
                {
                    InvoiceId = reader.GetInt32(
                        reader.GetOrdinal("InvoiceId")),

                    CustomerId = reader.GetInt32(
                        reader.GetOrdinal("CustomerId")),

                    CustomerName = reader.GetString(
                        reader.GetOrdinal("CustomerName")),

                    InvoiceDate = reader.GetDateTime(
                        reader.GetOrdinal("InvoiceDate")),

                    Subtotal = reader.GetDecimal(
                        reader.GetOrdinal("Subtotal")),

                    TaxRate = reader.GetDecimal(
                        reader.GetOrdinal("TaxRate")),

                    TaxAmount = reader.GetDecimal(
                        reader.GetOrdinal("TaxAmount")),

                    Total = reader.GetDecimal(
                        reader.GetOrdinal("Total"))
                };

                result.Items.Add(invoice);
            }

            // 6. Move to the second Result Set (TotalCount)
            if (await reader.NextResultAsync())
            {
                if (await reader.ReadAsync())
                {
                    result.TotalCount = reader.GetInt64(
                        reader.GetOrdinal("TotalCount"));
                }
            }

            return result;
        }

    }
}
