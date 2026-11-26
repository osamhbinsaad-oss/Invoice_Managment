using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Invoice.Business.DTOs
{
    public sealed class CreateInvoiceRequest
    {
        public int CustomerId { get; set; }

        public List<CreateInvoiceItemRequest> Items { get; set; } = [];
    }
}
