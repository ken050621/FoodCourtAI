using Microsoft.EntityFrameworkCore;
using FoodCourt.WebAPI.Data;
using FoodCourt.WebAPI.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Configure PostgreSQL DbContext
builder.Services.AddDbContext<FoodCourtDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddControllers();

// Configure ToyyibPay Options and Service
builder.Services.Configure<FoodCourt.WebAPI.Options.ToyyibPayOptions>(
    builder.Configuration.GetSection(FoodCourt.WebAPI.Options.ToyyibPayOptions.SectionName));
builder.Services.AddHttpClient<ToyyibPayService>();

// Configure Email Settings and Service
builder.Services.Configure<EmailSettings>(
    builder.Configuration.GetSection("EmailSettings"));
builder.Services.AddScoped<IEmailService, EmailService>();

// Configure Cookie Authentication
builder.Services.AddAuthentication("Cookies")
    .AddCookie("Cookies", options =>
    {
        options.Cookie.Name = "FoodCourtAuth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = 401; // Return 401 instead of redirecting for API requests
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = 403; // Return 403 instead of redirecting
            return Task.CompletedTask;
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value?.ToLower();
    if (path != null)
    {
        if (path.StartsWith("/admin") && !path.Contains("login.html"))
        {
            if (!context.User.Identity!.IsAuthenticated)
            {
                context.Response.Redirect("/admin/login.html");
                return;
            }
            if (!context.User.IsInRole("Admin"))
            {
                if (context.User.IsInRole("Vendor"))
                    context.Response.Redirect("/vendor/dashboard.html");
                else
                    context.Response.Redirect("/");
                return;
            }
        }
        else if (path.StartsWith("/vendor") && !path.Contains("login.html"))
        {
            if (!context.User.Identity!.IsAuthenticated)
            {
                context.Response.Redirect("/vendor/login.html");
                return;
            }
            if (!context.User.IsInRole("Vendor"))
            {
                if (context.User.IsInRole("Admin"))
                    context.Response.Redirect("/admin/dashboard.html");
                else
                    context.Response.Redirect("/");
                return;
            }
        }
    }
    await next();
});

// Enable serving static files (HTML, CSS, JS) from wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();

app.Run();
