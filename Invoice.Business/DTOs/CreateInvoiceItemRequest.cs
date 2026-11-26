using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Invoice.Business.DTOs
{
    public sealed class CreateInvoiceItemRequest
    {
        public int ItemId { get; set; }

        public decimal Quantity { get; set; }
    }
}
