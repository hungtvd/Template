using Hangfire;

using Microsoft.EntityFrameworkCore;

using Template.Core;
using Template.Infrastructure;
using Template.Shared;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ??
    "Server=(localdb)\\mssqllocaldb;Database=TemplateDb;Trusted_Connection=True;MultipleActiveResultSets=true";

// DbContext
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(connectionString));

// DI: repository, email services
builder.Services.AddScoped(typeof(IRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<Template.Core.Services.IEmailSender, Template.Infrastructure.Services.SmtpEmailSender>();
builder.Services.AddScoped<Template.Core.Services.IEmailQueue, Template.Infrastructure.Repositories.EmailQueueRepository>();
// Current user for auditing in scheduler (no HttpContext available in background host)
builder.Services.AddSingleton<Template.Core.Services.ICurrentUserService>(new Template.Infrastructure.Services.CurrentUserService(new Microsoft.AspNetCore.Http.HttpContextAccessor()));

// Hangfire
builder.Services.AddHangfire(config => config.UseSqlServerStorage(connectionString));
builder.Services.AddHangfireServer();

// register scheduler jobs
builder.Services.AddTransient<Template.Scheduler.Jobs.EmailSenderJob>();
// Audit service (for scheduler host queries if needed)
builder.Services.AddScoped<Template.Core.Services.IAuditService, Template.Infrastructure.Services.AuditService>();

var app = builder.Build();

// Seed roles and default admin for scheduler host as well
using (var scope = app.Services.CreateScope())
{
    // call the same seeder used by API
    await Template.Infrastructure.Data.IdentitySeeder.SeedAsync(scope.ServiceProvider, builder.Configuration);
}

// Hangfire dashboard auth
var hangfireUser = builder.Configuration.GetSection("Hangfire").GetValue<string>("DashboardUser") ?? "admin";
var hangfirePass = builder.Configuration.GetSection("Hangfire").GetValue<string>("DashboardPass") ?? "password";

app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = new[] { new Template.Scheduler.Hangfire.BasicAuthAuthorizationFilter(hangfireUser, hangfirePass) }
});

// schedule recurring job every 5 minutes
Hangfire.RecurringJob.AddOrUpdate<Template.Scheduler.Jobs.EmailSenderJob>("email-queue-processor", job => job.ExecuteAsync(), "*/5 * * * *");

app.MapGet("/", () => Results.Ok(new { status = "Scheduler running" }));

app.Run();
