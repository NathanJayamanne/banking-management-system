using BankApi.Data;
using BankApi.Models;
using BankApi.Services;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

// Ensure Data folder exists for SQLite file
Directory.CreateDirectory(Path.Combine(builder.Environment.ContentRootPath, "Data"));

// EF Core - SQLite
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")));

// DI registrations
builder.Services.AddScoped<ITransactionService, TransactionService>();
builder.Services.AddScoped<IUserService, UserService>();          // <-- REQUIRED
builder.Services.AddScoped<BankApi.Services.ITransferService, BankApi.Services.TransferService>();
builder.Services.AddScoped<BankApi.Services.IAdminActionLogger, BankApi.Services.AdminActionLogger>();

// Web API setup
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();


builder.Services.AddSwaggerGen(c =>
{
    // Avoid schema ID collisions
    c.CustomSchemaIds(t => t.FullName);

    // Only include XML comments if the file exists
    var xmlName = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlName);
    if (File.Exists(xmlPath))
        c.IncludeXmlComments(xmlPath);
});



var app = builder.Build();

// ----- DB migrate + seeding (single scope, BEFORE app.Run) -----
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var db = services.GetRequiredService<AppDbContext>();

    // If you want a fresh DB every run, uncomment the next line:
    db.Database.EnsureDeleted();

    db.Database.Migrate(); // applies all migrations

    // Seed Users first (for profile management)
    await UserSeeder.SeedAsync(services);

    await AccountSeeder.SeedAsync(services);

    // Seed Transactions after accounts exist
    await TransactionSeeder.SeedAsync(services);
}
// ---------------------------------------------------------------



if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();
