using Invoice.Business.DTOs;
using Invoice.Business.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace InvoiceManagement.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public sealed class InvoiceController : ControllerBase
    {
        private readonly IInvoiceService _invoiceService;

        public InvoiceController(IInvoiceService invoiceService)
        {
            _invoiceService = invoiceService;
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Create(
         [FromBody] CreateInvoiceRequest request,
         [FromHeader(Name = "Idempotency-Key")] Guid? idempotencyKey)
        {
            if (idempotencyKey is null || idempotencyKey == Guid.Empty)
            {
                return BadRequest(new
                {
                    message = "Idempotency-Key header is required."
                });
            }

            int invoiceId = await _invoiceService.CreateAsync(
                request, idempotencyKey.Value);

            return CreatedAtAction(
                nameof(GetById),
                new { id = invoiceId },
                new { invoiceId });
        }

        // GET: api/invoice/15
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(InvoiceDetailsDto), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<InvoiceDetailsDto>> GetById(
            int id)
        {
            var invoice = await _invoiceService.GetByIdAsync(id);

            if (invoice is null)
            {
                return NotFound(new
                {
                    message = $"Invoice with ID {id} was not found."
                });
            }

            return Ok(invoice);
        }

        // GET: api/invoice
        // GET: api/invoice?customerName=Ahmed&pageNumber=1&pageSize=10
        [HttpGet]
        [ProducesResponseType(typeof(PagedResult<InvoiceListItemDto>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<PagedResult<InvoiceListItemDto>>> GetAll(
            [FromQuery] InvoiceQueryParameters parameters)
        {
            var result = await _invoiceService.GetAllAsync(parameters);

            return Ok(result);
        }
    }
}
