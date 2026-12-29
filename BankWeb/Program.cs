using BankWeb.Services;

var builder = WebApplication.CreateBuilder(args);

// MVC + Session + HttpContext
builder.Services.AddHttpContextAccessor();

// If you want TempData backed by session, use this chain instead:
// builder.Services.AddControllersWithViews().AddSessionStateTempDataProvider();
builder.Services.AddControllersWithViews();

// Session: set explicit timeout + secure cookies
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(60);
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

// HttpClient factory (explicit) + typed client with API base
builder.Services.AddHttpClient();

var apiBase = builder.Configuration["Api:BaseUrl"]
              ?? throw new Exception("Api:BaseUrl not configured");

builder.Services.AddHttpClient<ApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBase);
    client.Timeout = TimeSpan.FromSeconds(30);
});




/*var apiBase = builder.Configuration["Api:BaseUrl"]
              ?? throw new Exception("Api:BaseUrl not configured");
builder.Services.AddHttpClient<ApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBase);
});*/

var app = builder.Build();

// Error handling + HSTS in prod
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Session before endpoints
app.UseSession();

app.UseAuthorization();

// Default route -> Login
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Auth}/{action=Login}/{id?}");

app.Run();
