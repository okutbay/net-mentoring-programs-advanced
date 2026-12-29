using Microsoft.EntityFrameworkCore;

using MongoDB.EntityFrameworkCore.Extensions;

using ShopOn.Carting.Domain.Entities;

namespace ShopOn.Carting.Infrastructure.Data;

public class MongoDbContext : DbContext
{
    public MongoDbContext(DbContextOptions<MongoDbContext> options) : base(options)
    {
        // Disable automatic transactions
        this.Database.AutoTransactionBehavior = AutoTransactionBehavior.Never;
    }

    public DbSet<CartItem> CartItems { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<CartItem>()
            .ToCollection("cartitems");
    }  
}