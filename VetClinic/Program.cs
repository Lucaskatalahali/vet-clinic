using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Data;
using VetClinic.Models;
using VetClinic.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<User>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>();
builder.Services.AddControllersWithViews();

builder.Services.AddScoped<PetService>();
builder.Services.AddScoped<VeterinarianService>();
builder.Services.AddScoped<AppointmentService>();
builder.Services.AddScoped<VaccinationService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<ReportService>();

var app = builder.Build();

// Seed default application roles if they do not exist
using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    string[] roles = ["Admin", "Veterinarian", "Owner"];

    foreach(var role in roles)
    {
        if(!await roleManager.RoleExistsAsync(role))
        {
            var result = await roleManager.CreateAsync(new IdentityRole(role));

            if (!result.Succeeded)
            {
                var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to create role '{role}': {errors}");
            }
        }
    }

    if (app.Environment.IsDevelopment())
    {
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var email = app.Configuration["SeedAdmin:Email"]?.Trim();
        var password = app.Configuration["SeedAdmin:Password"]?.Trim();

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Set SeedAdmin:Email and SeedAdmin:Password in User Secrets.");
        }

        var admin = await userManager.FindByEmailAsync(email);

        if(admin is null)
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync();

            admin = new User
            {
                Name = "Administrator",
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };

            // Only the development admin uses the password required by the assignment.
            admin.PasswordHash = userManager.PasswordHasher.HashPassword(admin, password);

            var result = await userManager.CreateAsync(admin);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                string.Join(", ", result.Errors.Select(error => error.Description)));
            }

            result = await userManager.AddToRoleAsync(admin, "Admin");
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                string.Join(", ", result.Errors.Select(error => error.Description)));
            }

            await transaction.CommitAsync();
        }
        else if(!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            throw new InvalidOperationException(
            "The configured admin email already belongs to a non-admin account.");
        }
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
