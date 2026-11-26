using Invoice.Business.DTOs;


namespace Invoice.Business.Interfaces
{
    public interface IInvoiceRepository
    {
        Task<int> CreateAsync(
            CreateInvoiceRequest request,
            Guid idempotencyKey,
            string requestHash
        );

        Task<InvoiceDetailsDto?> GetByIdAsync(
            int invoiceId
        );

        Task<PagedResult<InvoiceListItemDto>> GetAllAsync(
            InvoiceQueryParameters parameters
        );
    }
}
