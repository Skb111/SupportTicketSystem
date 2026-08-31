using SupportTicketSystem.Application;
using SupportTicketSystem.Domain;
using SupportTicketSystem.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IAppDbContext, AppDbContext>();
builder.Services.AddScoped<ITicketService, TicketService>();
builder.Services.AddScoped<IStatisticService, StatisticService>();
builder.Services.AddScoped<IPasswordService, PasswordService>();

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddHttpContextAccessor();
builder.Services.AddSession();

builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("Customer", p => p.RequireRole(UserRole.Customer.ToString()));
    o.AddPolicy("Agent", p => p.RequireRole(UserRole.SupportAgent.ToString(), UserRole.SupportManager.ToString()));
    o.AddPolicy("Manager", p => p.RequireRole(UserRole.SupportManager.ToString()));
    o.AddPolicy("Admin", p => p.RequireRole(UserRole.Administrator.ToString()));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Error/{0}");
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseSession();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute("default", "{controller=Auth}/{action=Login}/{id?}");

using var scope = app.Services.CreateScope();
await SeedData.Initialize(scope.ServiceProvider.GetRequiredService<IAppDbContext>());

app.Run();