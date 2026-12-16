using IndustrialCRM.Application.Services;
using IndustrialCRM.ApplicationContract.Interfaces;
using IndustrialCRM.Domain.Entities.User;
using IndustrialCRM.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Crm")
    ?? $"Data Source={Path.Combine(builder.Environment.ContentRootPath, "industrialcrm.db")}";

builder.Services.AddDbContext<CrmDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddIdentity<User, Role>()
    .AddEntityFrameworkStores<CrmDbContext>();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Login";
    options.AccessDeniedPath = "/Login/AccessDenied";
});
builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IAccountDirectory, AccountDirectory>();
builder.Services.AddScoped<IUserRegistrationService, UserRegistrationService>();
builder.Services.AddControllersWithViews();

var app = builder.Build();
var seedOnly = app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("Seed:Only");

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<CrmDbContext>().Database.MigrateAsync();
    await IndustrialCRM.Web.DatabaseSeed.RunAsync(scope.ServiceProvider, app.Configuration, app.Environment);
}

if (seedOnly)
    return;

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();

app.Run();
