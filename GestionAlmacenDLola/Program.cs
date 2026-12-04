using GestionAlmacenDLola.Data;
using GestionAlmacenDLola.Helpers;
using GestionAlmacenDLola.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllersWithViews();

// EF Core - Code First
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

// Sesión para autenticación
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddHttpContextAccessor();

// Seguridad del login: límites/tiempos, reCAPTCHA y SMTP (valores en appsettings / variables de entorno)
builder.Services.Configure<SeguridadOptions>(builder.Configuration.GetSection("Seguridad"));
builder.Services.Configure<RecaptchaOptions>(builder.Configuration.GetSection("Recaptcha"));
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Smtp"));
builder.Services.AddHttpClient<RecaptchaService>(c => c.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddScoped<EmailService>();

var app = builder.Build();

/*Busca la base de datos, si no existe, la crea.
 Si existe pero faltan tablas, las crea.
 Si existen migraciones nuevas, las aplica.
 */
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    // Migración de contraseñas: las que sigan en texto plano se convierten a hash PBKDF2 (una sola vez)
    var pendientes = db.Usuarios.AsEnumerable().Where(u => !PasswordHelper.EsHash(u.Clave)).ToList();
    foreach (var u in pendientes) u.Clave = PasswordHelper.Hash(u.Clave);
    if (pendientes.Count > 0) db.SaveChanges();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();        // lo importante antes de Authorization
app.UseAuthorization();

// Página de inicio: Login
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Auth}/{action=Login}/{id?}");

app.Run();
