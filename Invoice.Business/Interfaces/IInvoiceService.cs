using Invoice.Business.DTOs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Invoice.Business.Interfaces
{
    public interface IInvoiceService
    {
        Task<int> CreateAsync(
            CreateInvoiceRequest request,
            Guid idempotencyKey
        );

        Task<InvoiceDetailsDto?> GetByIdAsync(
            int invoiceId
        );

        Task<PagedResult<InvoiceListItemDto>> GetAllAsync(
            InvoiceQueryParameters parameters
        );
    }
}
