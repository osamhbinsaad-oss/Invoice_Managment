using Invoice.Business.Interfaces;
using Invoice.Business.Services;
using Invoice.Data.Infrastructure;
using Invoice.Data.Repositories;
using InvoiceManagement.Exceptions;

var builder = WebApplication.CreateBuilder(args);
var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string is missing."
    );

builder.Services.AddSingleton<IDbConnectionFactory>(
    new SqlConnectionFactory(connectionString)
);
// Repository
builder.Services.AddScoped<IInvoiceRepository, InvoiceRepository>();
// Business Service
builder.Services.AddScoped<IInvoiceService, InvoiceService>();

builder.Services.AddControllers();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddProblemDetails();




var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();

app.Run();