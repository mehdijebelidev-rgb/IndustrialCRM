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
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<CustomerAddress> CustomerAddresses => Set<CustomerAddress>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProductAttribute> ProductAttributes => Set<ProductAttribute>();
    public DbSet<ProductPriceHistory> ProductPriceHistory => Set<ProductPriceHistory>();

    public DbSet<Competitor> Competitors => Set<Competitor>();
    public DbSet<CompetitorSource> CompetitorSources => Set<CompetitorSource>();
    public DbSet<CompetitorProduct> CompetitorProducts => Set<CompetitorProduct>();
    public DbSet<ProductCompetitorMap> ProductCompetitorMaps => Set<ProductCompetitorMap>();
    public DbSet<CompetitorPriceHistory> CompetitorPriceHistory => Set<CompetitorPriceHistory>();
    public DbSet<PriceSyncLog> PriceSyncLogs => Set<PriceSyncLog>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<CompetitorSource>().HasIndex(x => x.Url).IsUnique();
        builder.Entity<CompetitorProduct>().Property(x => x.Unit).HasDefaultValue("کیلوگرم");
        builder.Entity<CompetitorProduct>().HasIndex(x => new { x.SourceId, x.ExternalKey }).IsUnique();
        builder.Entity<CompetitorProduct>().HasOne(x => x.Map).WithOne(x => x.CompetitorProduct)
            .HasForeignKey<ProductCompetitorMap>(x => x.CompetitorProductId);
        builder.Entity<CompetitorPriceHistory>().HasIndex(x => new { x.CompetitorProductId, x.Id });
        builder.Entity<PriceSyncLog>().HasIndex(x => new { x.SourceId, x.AtUtc });
        builder.Entity<Competitor>().HasData(new { Id = 1, Name = "آهن صد", Enabled = true });
        builder.Entity<CompetitorSource>().HasData(new
        {
            Id = 1, CompetitorId = 1, Url = "https://ahan100.com/rebar/ribbed-rebar/",
            CategorySlug = "rebar", Enabled = true, IntervalMinutes = 15
        });

        builder.Entity<User>().ToTable("Users");
        builder.Entity<User>().HasOne(user => user.Customer).WithMany(customer => customer.Users)
            .HasForeignKey(user => user.CustomerId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<CustomerAddress>().HasOne(address => address.Customer).WithMany(customer => customer.Addresses)
            .HasForeignKey(address => address.CustomerId);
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

        builder.Entity<CategoryTranslation>().HasKey(row => new { row.CategoryId, row.Language });
        builder.Entity<ProductTranslation>().HasKey(row => new { row.ProductId, row.Language });
        builder.Entity<ProductAttributeTranslation>().HasKey(row => new { row.ProductAttributeId, row.Language });

        builder.Entity<Category>().HasMany(category => category.Translations).WithOne()
            .HasForeignKey(row => row.CategoryId);
        builder.Entity<Product>().HasMany(product => product.Translations).WithOne()
            .HasForeignKey(row => row.ProductId);
        builder.Entity<ProductAttribute>().HasMany(attribute => attribute.Translations).WithOne()
            .HasForeignKey(row => row.ProductAttributeId);
    }
}
