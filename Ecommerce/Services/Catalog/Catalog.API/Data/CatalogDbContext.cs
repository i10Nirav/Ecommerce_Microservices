using Microsoft.EntityFrameworkCore;

namespace Catalog.API.Data;

public class Product
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int Stock { get; set; }
}

public class CatalogDbContext : DbContext
{
    public CatalogDbContext(DbContextOptions<CatalogDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>().HasData(
            new Product { Id = Guid.Parse("a1111111-1111-1111-1111-111111111111"), Name = "Wireless Mouse", Description = "Ergonomic 2.4GHz wireless mouse", Price = 19.99m, Stock = 150 },
            new Product { Id = Guid.Parse("a2222222-2222-2222-2222-222222222222"), Name = "Mechanical Keyboard", Description = "RGB backlit mechanical keyboard", Price = 59.99m, Stock = 80 },
            new Product { Id = Guid.Parse("a3333333-3333-3333-3333-333333333333"), Name = "27in 4K Monitor", Description = "IPS panel, HDR support", Price = 329.00m, Stock = 25 }
        );
    }
}
