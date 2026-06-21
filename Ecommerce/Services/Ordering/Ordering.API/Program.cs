using Microsoft.EntityFrameworkCore;
using Ordering.API.Data;
using Ordering.API.Services;
using Shared.Contracts;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<OrderingDbContext>(options =>
    options.UseInMemoryDatabase("OrderingDb"));

builder.Services.AddHttpClient<ICatalogServiceClient, CatalogServiceClient>(client =>
{
    var catalogBaseUrl = builder.Configuration["Services:Catalog"] ?? "http://localhost:5001";
    client.BaseAddress = new Uri(catalogBaseUrl);
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Ordering API", Version = "v1" });
});

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrderingDbContext>();
    db.Database.EnsureCreated();
}

app.UseSwagger();
app.UseSwaggerUI();
app.UseCors();

var orders = app.MapGroup("/api/orders").WithTags("Orders");

orders.MapGet("/", async (OrderingDbContext db) =>
{
    var allOrders = await db.Orders.Include(o => o.Items).ToListAsync();
    return Results.Ok(allOrders.Select(MapToDto));
});

orders.MapGet("/{id:guid}", async (Guid id, OrderingDbContext db) =>
{
    var order = await db.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
    return order is null ? Results.NotFound() : Results.Ok(MapToDto(order));
});

orders.MapPost("/", async (CreateOrderDto dto, OrderingDbContext db, ICatalogServiceClient catalogClient) =>
{
    if (dto.Items.Count == 0)
        return Results.BadRequest("Order must contain at least one item.");

    var order = new Order { CustomerEmail = dto.CustomerEmail };
    decimal total = 0;

    foreach (var item in dto.Items)
    {
        var product = await catalogClient.GetProductAsync(item.ProductId);
        if (product is null)
            return Results.BadRequest($"Product {item.ProductId} not found in catalog.");

        var reserved = await catalogClient.ReserveStockAsync(item.ProductId, item.Quantity);
        if (!reserved)
            return Results.BadRequest($"Insufficient stock for product '{product.Name}'.");

        var lineTotal = product.Price * item.Quantity;
        total += lineTotal;

        order.Items.Add(new Ordering.API.Data.OrderItem
        {
            ProductId = product.Id,
            ProductName = product.Name,
            Quantity = item.Quantity,
            UnitPrice = product.Price
        });
    }

    order.Total = total;
    order.Status = "Confirmed";

    db.Orders.Add(order);
    await db.SaveChangesAsync();

    return Results.Created($"/api/orders/{order.Id}", MapToDto(order));
});

orders.MapPut("/{id:guid}/status", async (Guid id, string status, OrderingDbContext db) =>
{
    var order = await db.Orders.FindAsync(id);
    if (order is null) return Results.NotFound();

    order.Status = status;
    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "Ordering.API" }));

app.Run();

static OrderDto MapToDto(Order order) => new(
    order.Id,
    order.CustomerEmail,
    order.Items.Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.Quantity, i.UnitPrice)).ToList(),
    order.Total,
    order.Status,
    order.CreatedAt
);
