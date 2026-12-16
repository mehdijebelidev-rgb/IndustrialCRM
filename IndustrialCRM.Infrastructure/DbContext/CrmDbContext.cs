using IndustrialCRM.Domain.Entities;
using IndustrialCRM.Domain.Entities.User;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace IndustrialCRM.Infrastructure.Persistence;

public sealed class CrmDbContext(DbContextOptions<CrmDbContext> options)
    : IdentityDbContext<User, Role, int, IdentityUserClaim<int>, UserRole,
        IdentityUserLogin<int>, IdentityRoleClaim<int>, IdentityUserToken<int>>(options)
{
    public DbSet<UserAddress> UserAddresses => Set<UserAddress>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductAttribute> ProductAttributes => Set<ProductAttribute>();
    public DbSet<ProductPriceHistory> ProductPriceHistory => Set<ProductPriceHistory>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<User>().ToTable("Users");
        builder.Entity<Role>().ToTable("Roles");
        builder.Entity<UserRole>().ToTable("UserRoles");
        builder.Entity<UserRole>().HasOne(link => link.User).WithMany(user => user.UserRoles)
            .HasForeignKey(link => link.UserId).IsRequired();
        builder.Entity<UserRole>().HasOne(link => link.Role).WithMany(role => role.UserRoles)
            .HasForeignKey(link => link.RoleId).IsRequired();

        builder.Entity<Category>().HasIndex(category => category.Slug).IsUnique();
        builder.Entity<Category>().HasOne(category => category.Parent)
            .WithMany(category => category.Children).HasForeignKey(category => category.ParentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Product>().HasIndex(product => product.Code).IsUnique();
        builder.Entity<Product>().HasOne(product => product.Category)
            .WithMany(category => category.Products).HasForeignKey(product => product.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
