using Invoice.Business.DTOs;
using Invoice.Business.Interfaces;
using System.Security.Cryptography;
using System.Globalization;
using System.Text;

namespace Invoice.Business.Services
{
    public sealed class InvoiceService : IInvoiceService
    {
        private readonly IInvoiceRepository _invoiceRepository;

        public InvoiceService(IInvoiceRepository invoiceRepository)
        {
            _invoiceRepository = invoiceRepository;
        }

        // Create Invoice
        public async Task<int> CreateAsync(
            CreateInvoiceRequest request,
            Guid idempotencyKey)
        {
            // 1. Validate request
            ValidateCreateRequest(request, idempotencyKey);

            // 2. Generate RequestHash
            string requestHash = GenerateRequestHash(request);

            // 3. Call Repository
            return await _invoiceRepository.CreateAsync(
                request,
                idempotencyKey,
                requestHash);
        }

        // Get Invoice By ID
        public async Task<InvoiceDetailsDto?> GetByIdAsync(
            int invoiceId)
        {
            if (invoiceId <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(invoiceId),
                    "Invoice ID must be greater than zero.");
            }

            return await _invoiceRepository.GetByIdAsync(invoiceId);
        }

        // Get All Invoices
        public async Task<PagedResult<InvoiceListItemDto>> GetAllAsync(
            InvoiceQueryParameters parameters)
        {
            ArgumentNullException.ThrowIfNull(parameters);

            if (parameters.PageNumber < 1)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(parameters.PageNumber),
                    "Page number must be at least 1.");
            }

            if (parameters.PageSize < 1 || parameters.PageSize > 100)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(parameters.PageSize),
                    "Page size must be between 1 and 100.");
            }

            if (parameters.CustomerName?.Length > 150)
            {
                throw new ArgumentException(
                    "Customer name cannot exceed 150 characters.");
            }

            return await _invoiceRepository.GetAllAsync(parameters);
        }

        // Validate Create Request
        private static void ValidateCreateRequest(
            CreateInvoiceRequest request,
            Guid idempotencyKey)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (idempotencyKey == Guid.Empty)
            {
                throw new ArgumentException(
                    "Idempotency key is required.",
                    nameof(idempotencyKey));
            }

            if (request.CustomerId <= 0)
            {
                throw new ArgumentException(
                    "Customer ID must be greater than zero.");
            }

            if (request.Items is null || request.Items.Count == 0)
            {
                throw new ArgumentException(
                    "An invoice must contain at least one item.");
            }

            foreach (var item in request.Items)
            {
                if (item is null)
                {
                    throw new ArgumentException(
                        "Invoice items cannot contain null entries.");
                }

                if (item.ItemId <= 0)
                {
                    throw new ArgumentException(
                        "Item ID must be greater than zero.");
                }

                if (item.Quantity <= 0)
                {
                    throw new ArgumentException(
                        "Item quantity must be greater than zero.");
                }

                if (decimal.Round(item.Quantity, 3) != item.Quantity)
                {
                    throw new ArgumentException(
                        "Item quantity cannot have more than 3 decimal places.");
                }
            }
        }

        // Generate SHA-256 Request Hash
        private static string GenerateRequestHash(
            CreateInvoiceRequest request)
        {
            var builder = new StringBuilder();

            builder.Append("CustomerId=");
            builder.Append(request.CustomerId.ToString(
                CultureInfo.InvariantCulture));

            builder.Append("|Items=");

            var sortedItems = request.Items
                .OrderBy(item => item.ItemId)
                .ThenBy(item => item.Quantity);

            foreach (var item in sortedItems)
            {
                builder.Append(item.ItemId.ToString(
                    CultureInfo.InvariantCulture));

                builder.Append(':');

                builder.Append(item.Quantity.ToString(
                    "0.000",
                    CultureInfo.InvariantCulture));

                builder.Append(';');
            }

            byte[] data = Encoding.UTF8.GetBytes(builder.ToString());

            byte[] hash = SHA256.HashData(data);

            return Convert.ToHexString(hash);
        }
    }
}
