#nullable enable

using Microsoft.AspNetCore.Authentication.BearerToken;
using Serilog;
using Serilog.Events;

QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) =>
{
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .MinimumLevel.Information()
        .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
        .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
        .WriteTo.Console()
        .WriteTo.File("logs/novadrive-.log", rollingInterval: RollingInterval.Day, retainedFileCountLimit: 7);
});

// Separate ports for local development:
// - REST + SignalR over HTTP/1
// - gRPC over HTTP/2
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5147, listenOptions =>
    {
        listenOptions.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http1;
    });

    options.ListenAnyIP(50051, listenOptions =>
    {
        listenOptions.Protocols = Microsoft.AspNetCore.Server.Kestrel.Core.HttpProtocols.Http2;
    });
});

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.Configure<DatabaseSettings>(
    builder.Configuration.GetSection("ConnectionStrings"));
builder.Services.Configure<MongoSettings>(
    builder.Configuration.GetSection("Mongo"));
builder.Services.Configure<PricingSettings>(
    builder.Configuration.GetSection("Pricing"));
builder.Services.Configure<SecuritySeedSettings>(
    builder.Configuration.GetSection("SecuritySeed"));

// enable automapper
builder.Services.AddAutoMapper(cfg => cfg.AddProfile<NovaDrive.Api.Mappings.MappingProfile>());
builder.Services.AddValidatorsFromAssemblyContaining<UserInputRequestValidator>();

builder.Services.AddDbContext<NovaDriveDbContext>((serviceProvider, options) =>
{
    var databaseSettings = serviceProvider.GetRequiredService<IOptions<DatabaseSettings>>().Value;
    options.UseNpgsql(databaseSettings.PostgreSQL);
});
builder.Services.AddSingleton<IMongoClient>(serviceProvider =>
{
    var mongoSettings = serviceProvider.GetRequiredService<IOptions<MongoSettings>>().Value;
    return new MongoClient(mongoSettings.ConnectionString);
});
builder.Services.AddSingleton(serviceProvider =>
{
    var mongoSettings = serviceProvider.GetRequiredService<IOptions<MongoSettings>>().Value;
    var mongoClient = serviceProvider.GetRequiredService<IMongoClient>();
    return mongoClient.GetDatabase(mongoSettings.DatabaseName);
});
builder.Services.AddGrpc();
builder.Services.AddSignalR();
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = BearerTokenDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = BearerTokenDefaults.AuthenticationScheme;
})
    .AddBearerToken(BearerTokenDefaults.AuthenticationScheme, options =>
    {
        options.BearerTokenExpiration = TimeSpan.FromMinutes(60);
        options.RefreshTokenExpiration = TimeSpan.FromDays(7);
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("PassengerOnly", policy => policy.RequireRole("Passenger"));
    options.AddPolicy("PassengerOrAdmin", policy => policy.RequireRole("Passenger", "Admin"));
});
builder.Services.AddCors(options =>
{
    options.AddPolicy("PulseCors", corsPolicyBuilder =>
    {
        corsPolicyBuilder
            .SetIsOriginAllowed(_ => true)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});
builder.Services
    .AddGraphQLServer()
    .AddQueryType<VehicleQueries>()
    .AddType<VehicleGraphQLType>()
    .AddType<VehicleTypeGraphQLType>()
    .AddFiltering()
    .AddSorting()
    .AddProjections();
// register repositories
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IMaintenanceRepository, MaintenanceRepository>();
builder.Services.AddScoped<ISupportTicketRepository, SupportTicketRepository>();
builder.Services.AddScoped<IRideRepository, RideRepository>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IDiscountCodeRepository, DiscountCodeRepository>();
builder.Services.AddSingleton<IPulseTelemetryRepository, PulseTelemetryRepository>();
builder.Services.AddSingleton<IPulseDiagnosticRepository, PulseDiagnosticRepository>();
// register services
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IOperationsService, OperationsService>();
builder.Services.AddScoped<IRideService, RideService>();
builder.Services.AddScoped<IPricingCalculationService, PricingCalculationService>();
builder.Services.AddScoped<IPdfReceiptService, PdfReceiptService>();
builder.Services.AddScoped<ISecuritySeeder, SecuritySeeder>();
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<PulseGrpcService>();

var app = builder.Build();
app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
});
app.UseCors("PulseCors");
app.UseAuthentication();
app.UseAuthorization();

var authRoutes = app.MapGroup("/auth");
var adminRoutes = app.MapGroup("/admin");
var passengerRoutes = app.MapGroup("/passenger");

authRoutes.MapPost("/login", LoginAsync);

using (var scope = app.Services.CreateScope())
{
    var seeder = scope.ServiceProvider.GetRequiredService<ISecuritySeeder>();
    app.Logger.LogInformation("Running security seed process.");
    try
    {
        await seeder.SeedAsync();
        app.Logger.LogInformation("Security seed process completed.");
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Security seed process failed.");
        throw;
    }
}

static async Task<Passenger?> GetAuthenticatedPassengerAsync(ClaimsPrincipal principal, NovaDriveDbContext dbContext)
{
    var userIdClaim = principal.FindFirstValue(ClaimTypes.NameIdentifier);
    if (!int.TryParse(userIdClaim, out var userId))
    {
        return null;
    }

    return await dbContext.Passengers
        .AsNoTracking()
        .FirstOrDefaultAsync(passenger => passenger.UserId == userId);
}

app.MapPost("/auth/register-passenger", async (
    RegisterPassengerRequest request,
    IPasswordHasher<User> passwordHasher,
    NovaDriveDbContext dbContext) =>
{
    var email = request.Email.Trim().ToLowerInvariant();
    if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(request.Password))
    {
        return Results.BadRequest(new { message = "Email and password are required." });
    }

    var existing = await dbContext.Users.AnyAsync(user => user.Email == email);
    if (existing)
    {
        return Results.BadRequest(new { message = "Email is already in use." });
    }

    var user = new User
    {
        Email = email,
        Role = UserRole.Passenger,
        LastLoginAt = DateTime.UtcNow,
        CreatedAt = DateTime.UtcNow
    };

    user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

    dbContext.Users.Add(user);
    await dbContext.SaveChangesAsync();

    var passenger = new Passenger
    {
        UserId = user.Id,
        FullName = request.FullName,
        HomeAddress = request.HomeAddress,
        PreferredPaymentMethod = request.PreferredPaymentMethod,
        Points = 0
    };

    dbContext.Passengers.Add(passenger);
    await dbContext.SaveChangesAsync();

    return Results.Created($"/passengers/{passenger.Id}", new
    {
        passenger.Id,
        passenger.FullName,
        passenger.HomeAddress,
        passenger.PreferredPaymentMethod,
        user.Email
    });
});

app.MapGet("/auth/me", (ClaimsPrincipal principal) =>
{
    var id = principal.FindFirstValue(ClaimTypes.NameIdentifier);
    var email = principal.FindFirstValue(ClaimTypes.Email);
    var role = principal.FindFirstValue(ClaimTypes.Role);

    return Results.Ok(new { id, email, role });
}).RequireAuthorization();

static async Task<IResult> LoginAsync(
    LoginRequest request,
    NovaDriveDbContext dbContext,
    IPasswordHasher<User> passwordHasher)
{
    var email = request.Email.Trim().ToLowerInvariant();
    if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(request.Password))
    {
        return Results.BadRequest(new { message = "Email and password are required." });
    }

    var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == email);
    if (user == null)
    {
        return Results.Unauthorized();
    }

    var verificationResult = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
    if (verificationResult == PasswordVerificationResult.Failed)
    {
        return Results.Unauthorized();
    }

    user.LastLoginAt = DateTime.UtcNow;
    await dbContext.SaveChangesAsync();

    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new(ClaimTypes.Email, user.Email),
        new(ClaimTypes.Role, user.Role.ToString())
    };

    var principal = new ClaimsPrincipal(
        new ClaimsIdentity(claims, BearerTokenDefaults.AuthenticationScheme));

    return TypedResults.SignIn(
        principal,
        authenticationScheme: BearerTokenDefaults.AuthenticationScheme);
}


adminRoutes.MapPost("/vehicles", async (
    AdminVehicleCreateRequest request,
    NovaDriveDbContext dbContext,
    IPasswordHasher<User> passwordHasher) =>
{
    if (await dbContext.Vehicles.AnyAsync(vehicle => vehicle.Vin == request.Vin))
    {
        return Results.BadRequest(new { message = "Vehicle VIN already exists." });
    }

    if (await dbContext.Vehicles.AnyAsync(vehicle => vehicle.LicensePlate == request.LicensePlate))
    {
        return Results.BadRequest(new { message = "Vehicle license plate already exists." });
    }

    var vehicleUser = new User
    {
        Email = $"vehicle-{request.Vin.ToLowerInvariant()}@novadrive.local",
        Role = UserRole.Vehicle,
        LastLoginAt = DateTime.UtcNow,
        CreatedAt = DateTime.UtcNow
    };

    vehicleUser.PasswordHash = passwordHasher.HashPassword(vehicleUser, $"Vehicle-{Guid.NewGuid():N}!");

    var vehicle = new Vehicle
    {
        User = vehicleUser,
        Vin = request.Vin,
        LicensePlate = request.LicensePlate,
        Model = request.Model,
        VehicleType = request.VehicleType,
        BuildYear = request.BuildYear,
        IsActive = request.IsActive
    };

    dbContext.Users.Add(vehicleUser);
    dbContext.Vehicles.Add(vehicle);
    await dbContext.SaveChangesAsync();

    return Results.Created($"/admin/vehicles/{vehicle.Id}", new AdminVehicleCreateResponse
    {
        Id = vehicle.Id,
        Vin = vehicle.Vin,
        LicensePlate = vehicle.LicensePlate,
        Model = vehicle.Model,
        VehicleType = vehicle.VehicleType,
        BuildYear = vehicle.BuildYear,
        IsActive = vehicle.IsActive
    });
}).RequireAuthorization("AdminOnly");

// ----------------------- Endpoints for Users ------------------------------------------

adminRoutes.MapGet("/users", async (IUserService userService) =>
    Results.Ok(await userService.GetAllUsers()))
    .RequireAuthorization("AdminOnly");

adminRoutes.MapGet("/users/{id:int}", async (int id, IUserService userService) =>
{
    var user = await userService.GetUserById(id);
    return user == null ? Results.NotFound($"User with id {id} was not found.") : Results.Ok(user);
}).RequireAuthorization("AdminOnly");

adminRoutes.MapPost("/users", async (UserInputRequest request, IUserService userService) =>
{
    try
    {
        var createdUser = await userService.CreateUser(request);
        return Results.Created($"/users/{createdUser.Id}", createdUser);
    }
    catch (ValidationException exception)
    {
        var errors = exception.Errors.Select(error => new
        {
            field = error.PropertyName,
            message = error.ErrorMessage
        });

        return Results.BadRequest(new
        {
            message = exception.Message,
            errors
        });
    }
}).RequireAuthorization("AdminOnly");

adminRoutes.MapPut("/users/{id:int}", async (int id, UserInputRequest request, IUserService userService) =>
{
    request.Id = id;

    try
    {
        var updatedUser = await userService.UpdateUser(id, request);
        return updatedUser == null ? Results.NotFound($"User with id {id} was not found.") : Results.Ok(updatedUser);
    }
    catch (ValidationException exception)
    {
        var errors = exception.Errors.Select(error => new
        {
            field = error.PropertyName,
            message = error.ErrorMessage
        });

        return Results.BadRequest(new
        {
            message = exception.Message,
            errors
        });
    }
}).RequireAuthorization("AdminOnly");

adminRoutes.MapDelete("/users/{id:int}", async (int id, IUserService userService) =>
{
    var deleted = await userService.DeleteUser(id);
    return deleted ? Results.NoContent() : Results.NotFound($"User with id {id} was not found.");
}).RequireAuthorization("AdminOnly");

adminRoutes.MapGet("/vehicles/active-ids", async (NovaDriveDbContext dbContext) =>
{
    var activeVehicleIds = await dbContext.Vehicles
        .AsNoTracking()
        .Where(vehicle => vehicle.IsActive)
        .OrderBy(vehicle => vehicle.Id)
        .Select(vehicle => vehicle.Id)
        .ToListAsync();

    return Results.Ok(activeVehicleIds);
}).RequireAuthorization("PassengerOrAdmin");

app.MapGet("/vehicles/active-ids", async (IUserService userService) =>
{
    return Results.Ok(await userService.GetActiveVehicleIds());
});


// ----------------------- Endpoints for Maintenance ------------------------------------------

adminRoutes.MapGet("/maintenances", async (IMaintenanceRepository maintenanceRepository, IMapper mapper) =>
{
    var maintenances = await maintenanceRepository.GetAllMaintenances();
    var response = mapper.Map<ICollection<MaintenanceResponse>>(maintenances);
    return Results.Ok(response);
}).RequireAuthorization("AdminOnly");

adminRoutes.MapGet("/maintenances/{id:int}", async (int id, IMaintenanceRepository maintenanceRepository, IMapper mapper) =>
{
    var maintenance = await maintenanceRepository.GetMaintenanceById(id);
    return maintenance == null
        ? Results.NotFound($"Maintenance with id {id} was not found.")
        : Results.Ok(mapper.Map<MaintenanceResponse>(maintenance));
}).RequireAuthorization("AdminOnly");

adminRoutes.MapPost("/maintenances", async (MaintenanceInputRequest request, NovaDriveDbContext dbContext, IMaintenanceRepository maintenanceRepository, IMapper mapper, IValidator<MaintenanceInputRequest> validator) =>
{
    var validationResult = await validator.ValidateAsync(request);
    if (!validationResult.IsValid)
    {
        var errors = validationResult.Errors.Select(error => new
        {
            field = error.PropertyName,
            message = error.ErrorMessage
        });

        return Results.BadRequest(new
        {
            message = "Invalid maintenance data.",
            errors
        });
    }

    try
    {
        var vehicleExists = await dbContext.Vehicles.AnyAsync(v => v.Id == request.VehicleId);
        if (!vehicleExists)
        {
            return Results.NotFound(new { message = $"Vehicle with id {request.VehicleId} was not found." });
        }

        var maintenance = mapper.Map<Maintenance>(request);

        await maintenanceRepository.AddMaintenance(maintenance);

        var createdMaintenance = await maintenanceRepository.GetMaintenanceById(maintenance.Id);
        var source = createdMaintenance ?? maintenance;
        var response = mapper.Map<MaintenanceResponse>(source);

        return Results.Created($"/maintenances/{maintenance.Id}", response);
    }
    catch (KeyNotFoundException exception)
    {
        return Results.BadRequest(new
        {
            message = exception.Message
        });
    }
}).RequireAuthorization("AdminOnly");

adminRoutes.MapDelete("/maintenances/{id:int}", async (int id, IMaintenanceRepository maintenanceRepository) =>
{
    await maintenanceRepository.DeleteMaintenance(id);
    return Results.NoContent();
}).RequireAuthorization("AdminOnly");


// ----------------------- Endpoints for Support Tickets ------------------------------------------

adminRoutes.MapGet("/support-tickets", async (ISupportTicketRepository supportTicketRepository, IMapper mapper) =>
{
    var supportTickets = await supportTicketRepository.GetAllSupportTickets();
    var response = mapper.Map<ICollection<SupportTicketResponse>>(supportTickets);
    return Results.Ok(response);
}).RequireAuthorization("AdminOnly");

app.MapGet("/support-tickets/{id:int}", async (int id, ClaimsPrincipal principal, ISupportTicketRepository supportTicketRepository, NovaDriveDbContext dbContext, IMapper mapper) =>
{
    var supportTicket = await supportTicketRepository.GetSupportTicketById(id);
    if (supportTicket == null)
    {
        return Results.NotFound($"Support ticket with id {id} was not found.");
    }

    if (!principal.IsInRole("Admin"))
    {
        var passenger = await GetAuthenticatedPassengerAsync(principal, dbContext);
        if (passenger == null || supportTicket.PassengerId != passenger.Id)
        {
            return Results.Forbid();
        }
    }

    return Results.Ok(mapper.Map<SupportTicketResponse>(supportTicket));
}).RequireAuthorization("PassengerOrAdmin");

app.MapPost("/support-tickets", async (SupportTicketInputRequest request, ClaimsPrincipal principal, ISupportTicketRepository supportTicketRepository, NovaDriveDbContext dbContext, IMapper mapper, IValidator<SupportTicketInputRequest> validator) =>
{
    var passenger = await GetAuthenticatedPassengerAsync(principal, dbContext);
    if (passenger == null)
    {
        return Results.Forbid();
    }

    request.PassengerId = passenger.Id;

    var validationResult = await validator.ValidateAsync(request);
    if (!validationResult.IsValid)
    {
        var errors = validationResult.Errors.Select(error => new
        {
            field = error.PropertyName,
            message = error.ErrorMessage
        });

        return Results.BadRequest(new
        {
            message = "Invalid support ticket data.",
            errors
        });
    }

    try
    {
        var supportTicket = mapper.Map<SupportTicket>(request);

        await supportTicketRepository.AddSupportTicket(supportTicket);

        var createdSupportTicket = await supportTicketRepository.GetSupportTicketById(supportTicket.Id);
        var source = createdSupportTicket ?? supportTicket;

        return Results.Created($"/support-tickets/{supportTicket.Id}", mapper.Map<SupportTicketResponse>(source));
    }
    catch (KeyNotFoundException exception)
    {
        return Results.BadRequest(new
        {
            message = exception.Message
        });
    }
}).RequireAuthorization("PassengerOnly");

adminRoutes.MapPut("/support-tickets/{id:int}/priority", async (int id, SupportTicketPriority priority, ISupportTicketRepository supportTicketRepository, IMapper mapper, IValidator<SupportTicketPriority> validator) =>
{
    var validationResult = await validator.ValidateAsync(priority);
    if (!validationResult.IsValid)
    {
        var errors = validationResult.Errors.Select(error => new
        {
            field = error.PropertyName,
            message = error.ErrorMessage
        });

        return Results.BadRequest(new
        {
            message = "Invalid support ticket priority.",
            errors
        });
    }

    await supportTicketRepository.UpdateSupportTicketPriority(id, priority);
    var updatedSupportTicket = await supportTicketRepository.GetSupportTicketById(id);
    return updatedSupportTicket == null
        ? Results.NotFound($"Support ticket with id {id} was not found.")
    : Results.Ok(mapper.Map<SupportTicketResponse>(updatedSupportTicket));
}).RequireAuthorization("AdminOnly");

adminRoutes.MapPut("/support-tickets/{id:int}/status", async (int id, SupportTicketStatus status, ISupportTicketRepository supportTicketRepository, IMapper mapper, IValidator<SupportTicketStatus> validator) =>
{
    var validationResult = await validator.ValidateAsync(status);
    if (!validationResult.IsValid)
    {
        var errors = validationResult.Errors.Select(error => new
        {
            field = error.PropertyName,
            message = error.ErrorMessage
        });

        return Results.BadRequest(new
        {
            message = "Invalid support ticket status.",
            errors
        });
    }

    await supportTicketRepository.UpdateSupportTicketStatus(id, status);
    var updatedSupportTicket = await supportTicketRepository.GetSupportTicketById(id);
    return updatedSupportTicket == null
        ? Results.NotFound($"Support ticket with id {id} was not found.")
    : Results.Ok(mapper.Map<SupportTicketResponse>(updatedSupportTicket));
}).RequireAuthorization("AdminOnly");

adminRoutes.MapDelete("/support-tickets/{id:int}", async (int id, ISupportTicketRepository supportTicketRepository) =>
{
    await supportTicketRepository.DeleteSupportTicket(id);
    return Results.NoContent();
}).RequireAuthorization("AdminOnly");


passengerRoutes.MapGet("/support-tickets", async (ClaimsPrincipal principal, NovaDriveDbContext dbContext, ISupportTicketRepository supportTicketRepository, IMapper mapper) =>
{
    var supportTickets = await supportTicketRepository.GetAllSupportTickets();
    var response = mapper.Map<ICollection<SupportTicketResponse>>(supportTickets);
    
    if (principal.IsInRole("Admin"))
    {
        return Results.Ok(response);
    }

    var passenger = await GetAuthenticatedPassengerAsync(principal, dbContext);
    if (passenger == null)
    {
        return Results.Forbid();
    }

    return Results.Ok(response.Where(ticket => ticket.PassengerId == passenger.Id));
}).RequireAuthorization("PassengerOrAdmin");

// ---------------------------- Endpoints for Rides ---------------------------------------------------------

passengerRoutes.MapGet("/rides", async (ClaimsPrincipal principal, NovaDriveDbContext dbContext, IRideService rideService) =>
{
    var rides = await rideService.GetAllRides();
    if (principal.IsInRole("Admin"))
    {
        return Results.Ok(rides);
    }

    var passenger = await GetAuthenticatedPassengerAsync(principal, dbContext);
    if (passenger == null)
    {
        return Results.Forbid();
    }

    return Results.Ok(rides.Where(ride => ride.PassengerId == passenger.Id));
}).RequireAuthorization("PassengerOrAdmin");

passengerRoutes.MapGet("/rides/{id:int}", async (int id, ClaimsPrincipal principal, NovaDriveDbContext dbContext, IRideService rideService) =>
{
    var ride = await rideService.GetRideById(id);
    if (ride == null)
    {
        return Results.NotFound($"Ride with id {id} was not found.");
    }

    if (!principal.IsInRole("Admin"))
    {
        var passenger = await GetAuthenticatedPassengerAsync(principal, dbContext);
        if (passenger == null || ride.PassengerId != passenger.Id)
        {
            return Results.Forbid();
        }
    }

    return Results.Ok(ride);
}).RequireAuthorization("PassengerOrAdmin");

passengerRoutes.MapPost("/rides", async (RideRequestInputRequest request, ClaimsPrincipal principal, NovaDriveDbContext dbContext, IRideService rideService) =>
{
    var passenger = await GetAuthenticatedPassengerAsync(principal, dbContext);
    if (passenger == null)
    {
        return Results.Forbid();
    }

    request.PassengerId = passenger.Id;

    try
    {
        var ride = await rideService.RequestRide(request);
        return Results.Created($"/passenger/rides/{ride.Id}", ride);
    }
    catch (ValidationException exception)
    {
        var errors = exception.Errors.Select(error => new
        {
            field = error.PropertyName,
            message = error.ErrorMessage
        });

        return Results.BadRequest(new
        {
            message = exception.Message,
            errors
        });
    }
    catch (KeyNotFoundException exception)
    {
        return Results.BadRequest(new
        {
            message = exception.Message
        });
    }
}).RequireAuthorization("PassengerOnly");

passengerRoutes.MapPut("/rides/{id:int}/status", async (int id, RideStatusUpdateInputRequest request, ClaimsPrincipal principal, NovaDriveDbContext dbContext, IRideService rideService) =>
{
    var ride = await rideService.GetRideById(id);
    if (ride == null)
    {
        return Results.NotFound($"Ride with id {id} was not found.");
    }

    if (!principal.IsInRole("Admin"))
    {
        var passenger = await GetAuthenticatedPassengerAsync(principal, dbContext);
        if (passenger == null || ride.PassengerId != passenger.Id)
        {
            return Results.Forbid();
        }
    }

    try
    {
        var updatedRide = await rideService.UpdateRideStatus(id, request, ride.VehicleId);
        return updatedRide == null ? Results.NotFound($"Ride with id {id} was not found.") : Results.Ok(updatedRide);
    }
    catch (ValidationException exception)
    {
        var errors = exception.Errors.Select(error => new
        {
            field = error.PropertyName,
            message = error.ErrorMessage
        });

        return Results.BadRequest(new
        {
            message = exception.Message,
            errors
        });
    }
}).RequireAuthorization("PassengerOrAdmin");

passengerRoutes.MapPut("/rides/{id:int}/cancel", async (int id, ClaimsPrincipal principal, NovaDriveDbContext dbContext, IRideService rideService) =>
{
    var ride = await rideService.GetRideById(id);
    if (ride == null)
    {
        return Results.NotFound($"Ride with id {id} was not found.");
    }

    if (!principal.IsInRole("Admin"))
    {
        var passenger = await GetAuthenticatedPassengerAsync(principal, dbContext);
        if (passenger == null || ride.PassengerId != passenger.Id)
        {
            return Results.Forbid();
        }
    }

    var request = new RideStatusUpdateInputRequest
    {
        Status = RideStatus.Cancelled
    };

    try
    {
        var updatedRide = await rideService.UpdateRideStatus(id, request);
        return updatedRide == null ? Results.NotFound($"Ride with id {id} was not found.") : Results.Ok(updatedRide);
    }
    catch (ValidationException exception)
    {
        var errors = exception.Errors.Select(error => new
        {
            field = error.PropertyName,
            message = error.ErrorMessage
        });

        return Results.BadRequest(new
        {
            message = exception.Message,
            errors
        });
    }
}).RequireAuthorization("PassengerOrAdmin");

passengerRoutes.MapPost("/rides/{id:int}/pay-now", async (int id, RidePayNowInputRequest request, ClaimsPrincipal principal, NovaDriveDbContext dbContext, IRideService rideService) =>
{
    var passenger = await GetAuthenticatedPassengerAsync(principal, dbContext);
    
    var existingRide = await rideService.GetRideById(id);
    if (existingRide == null)
    {
        return Results.NotFound($"Ride with id {id} was not found.");
    }

    if (!principal.IsInRole("Admin"))
    {
        if (passenger == null || existingRide.PassengerId != passenger.Id)
        {
            return Results.Forbid();
        }
    }

    try
    {
        var ride = await rideService.PayRideNow(id, request);
        return ride == null ? Results.NotFound($"Ride with id {id} was not found.") : Results.Ok(ride);
    }
    catch (ValidationException exception)
    {
        var errors = exception.Errors.Select(error => new
        {
            field = error.PropertyName,
            message = error.ErrorMessage
        });

        return Results.BadRequest(new
        {
            message = exception.Message,
            errors
        });
    }
}).RequireAuthorization("PassengerOrAdmin");

adminRoutes.MapGet("/discount-codes", async (IDiscountCodeRepository discountCodeRepository) =>
{
    var discountCodes = await discountCodeRepository.GetAllAsync();
    var response = discountCodes.Select(discountCode => new DiscountCodeResponse
    {
        Id = discountCode.Id,
        Code = discountCode.Code,
        Type = discountCode.Type,
        Value = discountCode.Value,
        ExpiryDate = discountCode.ExpiryDate,
        MinimumRideValue = discountCode.MinimumRideValue,
        Active = discountCode.Active
    });

    return Results.Ok(response);
}).RequireAuthorization("AdminOnly");

adminRoutes.MapPost("/discount-codes", async (DiscountCodeInputRequest request, IDiscountCodeRepository discountCodeRepository, IValidator<DiscountCodeInputRequest> validator) =>
{
    var validationResult = await validator.ValidateAsync(request);
    if (!validationResult.IsValid)
    {
        var errors = validationResult.Errors.Select(error => new
        {
            field = error.PropertyName,
            message = error.ErrorMessage
        });

        return Results.BadRequest(new
        {
            message = "Invalid discount code data.",
            errors
        });
    }

    if (await discountCodeRepository.CodeExistsAsync(request.Code))
    {
        return Results.BadRequest(new
        {
            message = $"Discount code '{request.Code}' already exists."
        });
    }

    var discountCode = new DiscountCode
    {
        Code = request.Code,
        Type = request.Type,
        Value = request.Value,
        ExpiryDate = request.ExpiryDate,
        MinimumRideValue = request.MinimumRideValue,
        Active = true
    };

    await discountCodeRepository.AddAsync(discountCode);

    var response = new DiscountCodeResponse
    {
        Id = discountCode.Id,
        Code = discountCode.Code,
        Type = discountCode.Type,
        Value = discountCode.Value,
        ExpiryDate = discountCode.ExpiryDate,
        MinimumRideValue = discountCode.MinimumRideValue,
        Active = discountCode.Active
    };

    return Results.Created($"/admin/discount-codes/{discountCode.Id}", response);
}).RequireAuthorization("AdminOnly");

adminRoutes.MapDelete("/discount-codes/{id:int}", async (int id, IDiscountCodeRepository discountCodeRepository) =>
{
    var deleted = await discountCodeRepository.DeleteAsync(id);
    return deleted ? Results.NoContent() : Results.NotFound($"Discount code with id {id} was not found.");
}).RequireAuthorization("AdminOnly");

// ---------------------------- Endpoints for Pulse ---------------------------------------------------------

adminRoutes.MapGet("/pulse/telemetry/{vehicleId}", async (string vehicleId, int? count, IPulseTelemetryRepository telemetryRepository, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(vehicleId))
    {
        return Results.BadRequest(new
        {
            message = "VehicleId is required."
        });
    }

    var safeCount = Math.Clamp(count ?? 50, 1, 500);
    var telemetryDocuments = await telemetryRepository.GetRecentByVehicleIdAsync(vehicleId, safeCount, cancellationToken);
    var response = telemetryDocuments
        .Select(document => new TelemetryResponse
        {
            Id = document.Id.ToString(),
            VehicleId = document.VehicleId,
            TimestampUtc = document.TimestampUtc,
            Latitude = document.Latitude,
            Longitude = document.Longitude,
            SpeedKph = document.SpeedKph,
            BatteryPercentage = document.BatteryPercentage,
            HardwareTemperatureCelsius = document.HardwareTemperatureCelsius
        })
        .ToList();

    return Results.Ok(response);
}).RequireAuthorization("AdminOnly");

adminRoutes.MapGet("/pulse/diagnostics/{vehicleId}", async (string vehicleId, int? count, IPulseDiagnosticRepository diagnosticRepository, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(vehicleId))
    {
        return Results.BadRequest(new
        {
            message = "VehicleId is required."
        });
    }

    var safeCount = Math.Clamp(count ?? 50, 1, 500);
    var diagnosticsDocuments = await diagnosticRepository.GetRecentByVehicleIdAsync(vehicleId, safeCount, cancellationToken);
    var response = diagnosticsDocuments
        .Select(document => new SensorDiagnosticResponse
        {
            Id = document.Id.ToString(),
            VehicleId = document.VehicleId,
            TimestampUtc = document.TimestampUtc,
            SensorType = document.SensorType,
            ErrorCode = document.ErrorCode,
            Severity = document.Severity,
            RawDataJson = document.RawData.ToJson()
        })
        .ToList();

    return Results.Ok(response);
}).RequireAuthorization("AdminOnly");

adminRoutes.MapGet("/pulse/snapshot/{vehicleId}", async (string vehicleId, int? recentCount, IPulseTelemetryRepository telemetryRepository, IPulseDiagnosticRepository diagnosticRepository, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(vehicleId))
    {
        return Results.BadRequest(new
        {
            message = "VehicleId is required."
        });
    }

    var safeCount = Math.Clamp(recentCount ?? 50, 1, 500);

    var latestTelemetry = await telemetryRepository.GetLatestByVehicleIdAsync(vehicleId, cancellationToken);
    var latestDiagnostic = await diagnosticRepository.GetLatestByVehicleIdAsync(vehicleId, cancellationToken);
    var recentTelemetry = await telemetryRepository.GetRecentByVehicleIdAsync(vehicleId, safeCount, cancellationToken);
    var recentDiagnostics = await diagnosticRepository.GetRecentByVehicleIdAsync(vehicleId, safeCount, cancellationToken);

    var snapshot = new PulseSnapshotResponse
    {
        VehicleId = vehicleId,
        LatestTelemetry = latestTelemetry == null
            ? null
            : new TelemetryResponse
            {
                Id = latestTelemetry.Id.ToString(),
                VehicleId = latestTelemetry.VehicleId,
                TimestampUtc = latestTelemetry.TimestampUtc,
                Latitude = latestTelemetry.Latitude,
                Longitude = latestTelemetry.Longitude,
                SpeedKph = latestTelemetry.SpeedKph,
                BatteryPercentage = latestTelemetry.BatteryPercentage,
                HardwareTemperatureCelsius = latestTelemetry.HardwareTemperatureCelsius
            },
        LatestDiagnostic = latestDiagnostic == null
            ? null
            : new SensorDiagnosticResponse
            {
                Id = latestDiagnostic.Id.ToString(),
                VehicleId = latestDiagnostic.VehicleId,
                TimestampUtc = latestDiagnostic.TimestampUtc,
                SensorType = latestDiagnostic.SensorType,
                ErrorCode = latestDiagnostic.ErrorCode,
                Severity = latestDiagnostic.Severity,
                RawDataJson = latestDiagnostic.RawData.ToJson()
            },
        RecentTelemetryCount = recentTelemetry.Count,
        RecentDiagnosticsCount = recentDiagnostics.Count
    };

    return Results.Ok(snapshot);
}).RequireAuthorization("AdminOnly");

app.MapGrpcService<PulseGrpcService>();
app.MapHub<PulseHub>("/pulse-hub");
app.MapGraphQL("/graphql");


app.Run();