using Catalog.API.Data;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<CatalogDbContext>(options =>
    options.UseInMemoryDatabase("CatalogDb"));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Catalog API", Version = "v1" });
});

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
    db.Database.EnsureCreated();
}

app.UseSwagger();
app.UseSwaggerUI();
app.UseCors();

var products = app.MapGroup("/api/products").WithTags("Products");

products.MapGet("/", async (CatalogDbContext db) =>
{
    var items = await db.Products.ToListAsync();
    return Results.Ok(items.Select(p => new ProductDto(p.Id, p.Name, p.Description, p.Price, p.Stock)));
});

products.MapGet("/{id:guid}", async (Guid id, CatalogDbContext db) =>
{
    var p = await db.Products.FindAsync(id);
    return p is null
        ? Results.NotFound()
        : Results.Ok(new ProductDto(p.Id, p.Name, p.Description, p.Price, p.Stock));
});

products.MapPost("/", async (CreateProductDto dto, CatalogDbContext db) =>
{
    var product = new Product
    {
        Name = dto.Name,
        Description = dto.Description,
        Price = dto.Price,
        Stock = dto.Stock
    };
    db.Products.Add(product);
    await db.SaveChangesAsync();
    var result = new ProductDto(product.Id, product.Name, product.Description, product.Price, product.Stock);
    return Results.Created($"/api/products/{product.Id}", result);
});

products.MapPut("/{id:guid}", async (Guid id, CreateProductDto dto, CatalogDbContext db) =>
{
    var p = await db.Products.FindAsync(id);
    if (p is null) return Results.NotFound();

    p.Name = dto.Name;
    p.Description = dto.Description;
    p.Price = dto.Price;
    p.Stock = dto.Stock;
    await db.SaveChangesAsync();
    return Results.NoContent();
});

products.MapDelete("/{id:guid}", async (Guid id, CatalogDbContext db) =>
{
    var p = await db.Products.FindAsync(id);
    if (p is null) return Results.NotFound();

    db.Products.Remove(p);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

// Internal endpoint used by Ordering service to reserve stock
products.MapPost("/{id:guid}/reserve", async (Guid id, int quantity, CatalogDbContext db) =>
{
    var p = await db.Products.FindAsync(id);
    if (p is null) return Results.NotFound();
    if (p.Stock < quantity) return Results.BadRequest("Insufficient stock");

    p.Stock -= quantity;
    await db.SaveChangesAsync();
    return Results.Ok();
});

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "Catalog.API" }));

app.Run();
