using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

using System.Text;

using Template.Core;
using Template.Infrastructure;
using Template.Modules.Auth;
using Template.Modules.Users;
using Template.Shared;

var builder = WebApplication.CreateBuilder(args);

// Swagger / OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // include XML comments if present
    var xmlFile = System.IO.Path.ChangeExtension(System.Reflection.Assembly.GetExecutingAssembly().Location, ".xml");
    if (System.IO.File.Exists(xmlFile)) options.IncludeXmlComments(xmlFile);
});

// configuration
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ??
    "Server=(localdb)\\mssqllocaldb;Database=TemplateDb;Trusted_Connection=True;MultipleActiveResultSets=true";

// DbContext and Identity
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddIdentity<IdentityUser, IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Current user (for auditing)
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<Template.Core.Services.ICurrentUserService, Template.Infrastructure.Services.CurrentUserService>();
// Audit service
builder.Services.AddScoped<Template.Core.Services.IAuditService, Template.Infrastructure.Services.AuditService>();

// MediatR
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblies(AppDomain.CurrentDomain.GetAssemblies()));

// Generic repository registration example
builder.Services.AddScoped(typeof(IRepository<>), typeof(GenericRepository<>));

// Email services
builder.Services.Configure<IConfiguration>(builder.Configuration);
builder.Services.AddScoped<Template.Core.Services.IEmailSender, Template.Infrastructure.Services.SmtpEmailSender>();
builder.Services.AddScoped<Template.Core.Services.IEmailQueue, Template.Infrastructure.Repositories.EmailQueueRepository>();
// Register modules
builder.Services.AddUsersModule();
builder.Services.AddAuthModule();

// JWT Authentication
var jwtKey = builder.Configuration.GetValue<string>("Jwt:Key");
if (!string.IsNullOrEmpty(jwtKey))
{
    var keyBytes = Encoding.UTF8.GetBytes(jwtKey);
    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    }).AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = false;
        options.SaveToken = true;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration.GetValue<string>("Jwt:Issuer"),
            ValidateAudience = true,
            ValidAudience = builder.Configuration.GetValue<string>("Jwt:Audience"),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });
    builder.Services.AddAuthorization();
}

// Add controllers and register the global model validation filter
builder.Services.AddControllers(options =>
{
    options.Filters.Add<Template.API.Filters.ValidateModelFilter>();
});
var app = builder.Build();

// Global exception handling middleware
app.UseMiddleware<Template.Shared.Middleware.ExceptionHandlingMiddleware>();

// Enable Swagger UI
if (app.Environment.IsDevelopment() || true)
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Template API V1");
        c.RoutePrefix = "swagger"; // serve at /swagger
    });
}

if (!string.IsNullOrEmpty(builder.Configuration.GetValue<string>("Jwt:Key")))
{
    app.UseAuthentication();
    app.UseAuthorization();
}

app.MapControllers();

// Seed roles and default admin (centralized)
// Apply any pending EF Core migrations automatically, then run seeding.
using (var scope = app.Services.CreateScope())
{
    var provider = scope.ServiceProvider;
    try
    {
        var db = provider.GetRequiredService<Template.Infrastructure.ApplicationDbContext>();
        // apply migrations
        db.Database.Migrate();
    }
    catch (Exception ex)
    {
        var loggerFactory = provider.GetService<Microsoft.Extensions.Logging.ILoggerFactory>();
        var logger = loggerFactory?.CreateLogger("DatabaseMigration") ;
        logger?.LogError(ex, "An error occurred while migrating or initializing the database.");
        // rethrow to prevent app from starting in inconsistent state
        throw;
    }

    await Template.Infrastructure.Data.IdentitySeeder.SeedAsync(app.Services, builder.Configuration);
}

app.Run();
