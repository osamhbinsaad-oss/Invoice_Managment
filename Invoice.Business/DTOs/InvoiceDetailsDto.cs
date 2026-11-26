using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Invoice.Business.DTOs
{
    public sealed class InvoiceDetailsDto
    {
        public int InvoiceId { get; set; }

        public int CustomerId { get; set; }

        public string CustomerName { get; set; } = string.Empty;

        public DateTime InvoiceDate { get; set; }

        public decimal Subtotal { get; set; }

        public decimal TaxRate { get; set; }

        public decimal TaxAmount { get; set; }

        public decimal Total { get; set; }

        public List<InvoiceItemDto> Items { get; set; } = [];
    }
}
