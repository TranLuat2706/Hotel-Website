using HotelBookingSystem.Data;
using HotelBookingSystem.Models;
using HotelBookingSystem.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<HotelDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("HotelConn")));

builder.Services.AddScoped<JwtTokenService>();

// Add Background Service for auto-cancelling expired bookings
builder.Services.AddHostedService<BookingCleanupService>();

builder.Services.AddControllersWithViews();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Hotel Booking System API",
        Version = "v1",
        Description = "RESTful API for Hotel Booking Management System"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter 'Bearer' [space] and then your token"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddAuthentication(options =>
{
    // Default cho MVC
    options.DefaultScheme = "app-cookie";
    options.DefaultChallengeScheme = "app-cookie";
})
.AddCookie("app-cookie", opt =>
{
    opt.Cookie.Name = "hotelapp.auth";
    opt.LoginPath = "/Account/Login";
    opt.AccessDeniedPath = "/Account/AccessDenied";
    opt.SlidingExpiration = true;
    opt.ExpireTimeSpan = TimeSpan.FromHours(8);

    opt.Events = new Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationEvents
    {
        OnRedirectToLogin = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.StatusCode = 401;
                return Task.CompletedTask;
            }
            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        },
        OnRedirectToAccessDenied = context =>
        {
            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.StatusCode = 403;
                return Task.CompletedTask;
            }
            context.Response.Redirect(context.RedirectUri);
            return Task.CompletedTask;
        }
    };
})
.AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
{
    var jwtSettings = builder.Configuration.GetSection("JwtSettings");
    var secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey not configured");
    
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
        ValidateIssuer = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidateAudience = true,
        ValidAudience = jwtSettings["Audience"],
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
    
    options.Events = new JwtBearerEvents
    {
        OnChallenge = context =>
        {
            context.HandleResponse();
            context.Response.StatusCode = 401;
            context.Response.ContentType = "application/json";
            return context.Response.WriteAsJsonAsync(new { error = "Unauthorized", message = "Valid JWT token required" });
        },
        OnForbidden = context =>
        {
            context.Response.StatusCode = 403;
            context.Response.ContentType = "application/json";
            return context.Response.WriteAsJsonAsync(new { error = "Forbidden", message = "Insufficient permissions" });
        }
    };
});

builder.Services.AddAuthorization();
builder.Services.AddHttpContextAccessor();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddControllers();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HotelDbContext>();

    // Create basic account types
    if (!db.AccountTypes.Any())
    {
        using var tx = db.Database.BeginTransaction();
        db.Database.ExecuteSqlRaw("SET IDENTITY_INSERT [AccountTypes] ON");

        db.AccountTypes.AddRange(
            new AccountType { AccountTypeId = 1, AccountTypeName = "Admin" },
            new AccountType { AccountTypeId = 2, AccountTypeName = "Customer" },
            new AccountType { AccountTypeId = 3, AccountTypeName = "Receptionist" }
        );
        db.SaveChanges();

        db.Database.ExecuteSqlRaw("SET IDENTITY_INSERT [AccountTypes] OFF");
        tx.Commit();
    }
    else
    {
        // Ensure Receptionist AccountType exists
        if (!db.AccountTypes.Any(at => at.AccountTypeId == 3))
        {
            using var tx = db.Database.BeginTransaction();
            db.Database.ExecuteSqlRaw("SET IDENTITY_INSERT [AccountTypes] ON");
            
            db.AccountTypes.Add(new AccountType { AccountTypeId = 3, AccountTypeName = "Receptionist" });
            db.SaveChanges();
            
            db.Database.ExecuteSqlRaw("SET IDENTITY_INSERT [AccountTypes] OFF");
            tx.Commit();
        }
    }

    // Create booking statuses
    if (!db.BookingStatuses.Any())
    {
        using var tx = db.Database.BeginTransaction();
        db.Database.ExecuteSqlRaw("SET IDENTITY_INSERT [BookingStatuses] ON");

        db.BookingStatuses.AddRange(
            new BookingStatus { BookingStatusId = 1, StatusName = "Pending" },
            new BookingStatus { BookingStatusId = 2, StatusName = "Confirmed" },
            new BookingStatus { BookingStatusId = 3, StatusName = "Cancelled" },
            new BookingStatus { BookingStatusId = 4, StatusName = "Completed" }
        );
        db.SaveChanges();

        db.Database.ExecuteSqlRaw("SET IDENTITY_INSERT [BookingStatuses] OFF");
        tx.Commit();
    }

    // Create default admin account
    if (!db.Accounts.Any(a => a.Username == "admin"))
    {
        var hash = BCrypt.Net.BCrypt.HashPassword("Admin@123");
        db.Accounts.Add(new Account
        {
            Username = "admin",
            Password = hash,
            IsActive = true,
            AccountTypeId = 1
        });
        db.SaveChanges();
    }

    // Create default receptionist account
    if (!db.Accounts.Any(a => a.Username == "receptionist"))
    {
        var hash = BCrypt.Net.BCrypt.HashPassword("Receptionist@123");
        db.Accounts.Add(new Account
        {
            Username = "receptionist",
            Password = hash,
            IsActive = true,
            AccountTypeId = 3
        });
        db.SaveChanges();
    }

    // Create receptionist details
    if (!db.Receptionists.Any(r => r.Username == "receptionist"))
    {
        db.Receptionists.Add(new Receptionist
        {
            Username = "receptionist",
            FullName = "Front Desk Staff",
            Phone = "0123456789",
            Email = "receptionist@hotel.com",
            Shift = "Morning Shift"
        });
        db.SaveChanges();
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}
else
{
    app.UseStatusCodePages();
    // Enable Swagger in Development
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Hotel Booking API V1");
        c.RoutePrefix = "api-docs"; // Swagger UI at /api-docs
    });
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseCors("AllowAll");

app.Use(async (ctx, next) => {
    if (ctx.Request.Cookies["jwt_token"] is string t)
        ctx.Request.Headers["Authorization"] = "Bearer " + t;
    await next();
});

app.UseAuthentication();
app.UseAuthorization();

// Map API routes FIRST (higher priority)
app.MapControllers();

// Then map MVC routes
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
