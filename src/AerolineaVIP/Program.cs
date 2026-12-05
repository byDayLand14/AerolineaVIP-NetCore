using AerolineaVIP.Data;
using AerolineaVIP.Models;
using AerolineaVIP.Roles;
using AerolineaVIP.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

// SQL Server: solo Identity
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.User.RequireUniqueEmail = true;
})
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// MongoDB: datos operacionales
builder.Services.Configure<MongoDbSettings>(builder.Configuration.GetSection("MongoDb"));
builder.Services.Configure<ReglasNegocio>(builder.Configuration.GetSection("Reglas"));
builder.Services.AddSingleton<IMongoClient>(sp =>
    new MongoClient(builder.Configuration.GetSection("MongoDb")["ConnectionString"]));
builder.Services.AddSingleton<IMongoDatabase>(sp =>
    sp.GetRequiredService<IMongoClient>().GetDatabase(builder.Configuration.GetSection("MongoDb")["DatabaseName"]));
builder.Services.AddSingleton<AerolineaMongoContext>();
builder.Services.AddSingleton<MongoInicializador>();
builder.Services.AddScoped<ServicioOperaciones>();

var msId = builder.Configuration["Authentication:Microsoft:ClientId"];
var msSecret = builder.Configuration["Authentication:Microsoft:ClientSecret"];
if (!string.IsNullOrWhiteSpace(msId) && !string.IsNullOrWhiteSpace(msSecret))
{
    builder.Services.AddAuthentication().AddMicrosoftAccount(o =>
    {
        o.ClientId = msId;
        o.ClientSecret = msSecret;
    });
}

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Identity/Account/Login";
    o.AccessDeniedPath = "/Identity/Account/AccessDenied";
});

builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.EnsureCreatedAsync();
        await RolesUsuarios.InitializeRoles(scope.ServiceProvider);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "No se pudo inicializar SQL Server (Identity). Verifique la cadena de conexion.");
    }
    try
    {
        await scope.ServiceProvider.GetRequiredService<MongoInicializador>().InicializarAsync();
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "No se pudo inicializar MongoDB. Verifique que el servicio este activo en localhost:27017.");
    }
}

app.Run();
