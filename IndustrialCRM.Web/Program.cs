using IndustrialCRM.Application.Services;
using IndustrialCRM.ApplicationContract.Interfaces;
using IndustrialCRM.Domain.Entities.User;
using IndustrialCRM.Infrastructure.CompetitorScrapers;
using IndustrialCRM.Infrastructure.Persistence;
using IndustrialCRM.Web;
using IndustrialCRM.Web.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient("ahan100", client =>
{
    client.Timeout = TimeSpan.FromSeconds(25);
    client.MaxResponseContentBufferSize = 5_000_000;
    client.DefaultRequestHeaders.UserAgent.ParseAdd("IndustrialCRM/1.0");
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    AllowAutoRedirect = false, AutomaticDecompression = System.Net.DecompressionMethods.All
});
foreach (var page in Ahan100Catalog.Pages)
    builder.Services.AddTransient<ICompetitorScraper>(sp =>
        new Ahan100Scraper(sp.GetRequiredService<IHttpClientFactory>().CreateClient("ahan100"), page));
builder.Services.AddScoped<MappingService>();
builder.Services.AddScoped<CompetitorSync>();
builder.Services.AddScoped<PricingService>();
builder.Services.AddSingleton<ProductImages>();
builder.Services.AddScoped<ProductAdminService>();
if (builder.Configuration.GetValue("Competitors:WorkerEnabled", true))
    builder.Services.AddHostedService<IndustrialCRM.Web.BackgroundServices.CompetitorPriceWorker>();
using var localSession = LocalDemoDatabase.TrackSession(builder.Environment, builder.Configuration);
var demo = LocalDemoDatabase.Resolve(builder.Environment, builder.Configuration);
var connectionString = demo?.ConnectionString ?? builder.Configuration.GetConnectionString("Crm")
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
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
builder.Services.Configure<RequestLocalizationOptions>(CustomerCulture.Configure);
builder.Services.AddControllersWithViews()
    .AddDataAnnotationsLocalization(options =>
        options.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(CustomerText)));

builder.Services.AddOptions<MvcOptions>().Configure<IStringLocalizer<CustomerText>>((options, text) =>
{
    var messages = options.ModelBindingMessageProvider;
    messages.SetAttemptedValueIsInvalidAccessor((_, field) => text["InvalidField", field]);
    messages.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => text["InvalidValue"]);
    messages.SetUnknownValueIsInvalidAccessor(field => text["InvalidField", field]);
    messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => text["InvalidValue"]);
    messages.SetValueMustNotBeNullAccessor(_ => text["InvalidValue"]);
    messages.SetValueIsInvalidAccessor(_ => text["InvalidValue"]);
});

var app = builder.Build();
var seedOnly = app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("Seed:Only");

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<CrmDbContext>().Database.MigrateAsync();
    await IndustrialCRM.Web.DatabaseSeed.RunAsync(scope.ServiceProvider, app.Configuration, app.Environment);
}

if (demo is not null)
{
    demo.RememberAfterSeed();
    app.Logger.LogInformation("Local demo database: {FileName}", Path.GetFileName(demo.PathName));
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
// Language selection checks the authenticated user's role.
app.UseRequestLocalization();
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}").WithStaticAssets();

app.Run();
