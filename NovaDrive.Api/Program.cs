#nullable enable

var builder = WebApplication.CreateBuilder(args);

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
builder.Services.Configure<SmtpSettings>(
    builder.Configuration.GetSection("Smtp"));
builder.Services.Configure<MongoSettings>(
    builder.Configuration.GetSection("Mongo"));
builder.Services.Configure<PricingSettings>(
    builder.Configuration.GetSection("Pricing"));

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
builder.Services.AddScoped<IReceiptEmailService, ReceiptEmailService>();
builder.Services.AddScoped<PulseGrpcService>();

var app = builder.Build();
app.UseCors("PulseCors");

// ----------------------- Endpoints for Users ------------------------------------------

app.MapGet("/users", async (IUserService userService) =>
    Results.Ok(await userService.GetAllUsers()));

app.MapGet("/users/{id:int}", async (int id, IUserService userService) =>
{
    var user = await userService.GetUserById(id);
    return user == null ? Results.NotFound($"User with id {id} was not found.") : Results.Ok(user);
});

app.MapPost("/users", async (UserInputRequest request, IUserService userService) =>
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
});

app.MapPut("/users/{id:int}", async (int id, UserInputRequest request, IUserService userService) =>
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
});

app.MapDelete("/users/{id:int}", async (int id, IUserService userService) =>
{
    var deleted = await userService.DeleteUser(id);
    return deleted ? Results.NoContent() : Results.NotFound($"User with id {id} was not found.");
});

app.MapGet("/vehicles/active-ids", async (NovaDriveDbContext dbContext) =>
{
    var activeVehicleIds = await dbContext.Vehicles
        .AsNoTracking()
        .Where(vehicle => vehicle.IsActive)
        .OrderBy(vehicle => vehicle.Id)
        .Select(vehicle => vehicle.Id)
        .ToListAsync();

    return Results.Ok(activeVehicleIds);
});


// ----------------------- Endpoints for Maintenance ------------------------------------------

app.MapGet("/maintenances", async (IMaintenanceRepository maintenanceRepository, IMapper mapper) =>
{
    var maintenances = await maintenanceRepository.GetAllMaintenances();
    var response = mapper.Map<ICollection<MaintenanceResponse>>(maintenances);
    return Results.Ok(response);
});

app.MapGet("/maintenances/{id:int}", async (int id, IMaintenanceRepository maintenanceRepository, IMapper mapper) =>
{
    var maintenance = await maintenanceRepository.GetMaintenanceById(id);
    return maintenance == null
        ? Results.NotFound($"Maintenance with id {id} was not found.")
        : Results.Ok(mapper.Map<MaintenanceResponse>(maintenance));
});

app.MapPost("/maintenances", async (MaintenanceInputRequest request, IMaintenanceRepository maintenanceRepository, IMapper mapper) =>
{
    try
    {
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
});

app.MapDelete("/maintenances/{id:int}", async (int id, IMaintenanceRepository maintenanceRepository) =>
{
    await maintenanceRepository.DeleteMaintenance(id);
    return Results.NoContent();
});


// ----------------------- Endpoints for Support Tickets ------------------------------------------

app.MapGet("/support-tickets", async (ISupportTicketRepository supportTicketRepository, IMapper mapper) =>
{
    var supportTickets = await supportTicketRepository.GetAllSupportTickets();
    var response = mapper.Map<ICollection<SupportTicketResponse>>(supportTickets);
    return Results.Ok(response);
});

app.MapGet("/support-tickets/{id:int}", async (int id, ISupportTicketRepository supportTicketRepository, IMapper mapper) =>
{
    var supportTicket = await supportTicketRepository.GetSupportTicketById(id);
    return supportTicket == null
        ? Results.NotFound($"Support ticket with id {id} was not found.")
        : Results.Ok(mapper.Map<SupportTicketResponse>(supportTicket));
});

app.MapPost("/support-tickets", async (SupportTicketInputRequest request, ISupportTicketRepository supportTicketRepository, IMapper mapper) =>
{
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
});

app.MapPut("/support-tickets/{id:int}/priority", async (int id, SupportTicketPriority priority, ISupportTicketRepository supportTicketRepository, IMapper mapper) =>
{
    await supportTicketRepository.UpdateSupportTicketPriority(id, priority);
    var updatedSupportTicket = await supportTicketRepository.GetSupportTicketById(id);
    return updatedSupportTicket == null
        ? Results.NotFound($"Support ticket with id {id} was not found.")
    : Results.Ok(mapper.Map<SupportTicketResponse>(updatedSupportTicket));
});

app.MapPut("/support-tickets/{id:int}/status", async (int id, SupportTicketStatus status, ISupportTicketRepository supportTicketRepository, IMapper mapper) =>
{
    await supportTicketRepository.UpdateSupportTicketStatus(id, status);
    var updatedSupportTicket = await supportTicketRepository.GetSupportTicketById(id);
    return updatedSupportTicket == null
        ? Results.NotFound($"Support ticket with id {id} was not found.")
    : Results.Ok(mapper.Map<SupportTicketResponse>(updatedSupportTicket));
});

app.MapDelete("/support-tickets/{id:int}", async (int id, ISupportTicketRepository supportTicketRepository) =>
{
    await supportTicketRepository.DeleteSupportTicket(id);
    return Results.NoContent();
});


// ---------------------------- Endpoints for Rides ---------------------------------------------------------

app.MapGet("/rides", async (IRideService rideService) =>
    Results.Ok(await rideService.GetAllRides()));

app.MapGet("/rides/{id:int}", async (int id, IRideService rideService) =>
{
    var ride = await rideService.GetRideById(id);
    return ride == null ? Results.NotFound($"Ride with id {id} was not found.") : Results.Ok(ride);
});

app.MapPost("/rides", async (RideRequestInputRequest request, IRideService rideService) =>
{
    try
    {
        var ride = await rideService.RequestRide(request);
        return Results.Created($"/rides/{ride.Id}", ride);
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
});

// app.MapPut("/private/rides/{id:int}/assign-vehicle", async (int id, AssignVehicleInputRequest request, IRideService rideService) =>
// {
//     try
//     {
//         var ride = await rideService.AssignVehicle(id, request);
//         return ride == null ? Results.NotFound($"Ride with id {id} was not found.") : Results.Ok(ride);
//     }
//     catch (ValidationException exception)
//     {
//         var errors = exception.Errors.Select(error => new
//         {
//             field = error.PropertyName,
//             message = error.ErrorMessage
//         });

//         return Results.BadRequest(new
//         {
//             message = exception.Message,
//             errors
//         });
//     }
//     catch (KeyNotFoundException exception)
//     {
//         return Results.BadRequest(new
//         {
//             message = exception.Message
//         });
//     }
// });

app.MapPut("/private/rides/{id:int}/status", async (int id, RideStatusUpdateInputRequest request, IRideService rideService) =>
{
    try
    {
        var ride = await rideService.UpdateRideStatus(id, request);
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
});

// ---------------------------- Endpoints for Discount Codes (Private) ---------------------------------------------

app.MapGet("/private/discount-codes", async (IDiscountCodeRepository discountCodeRepository) =>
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
});

app.MapPost("/private/discount-codes", async (DiscountCodeInputRequest request, IDiscountCodeRepository discountCodeRepository, IValidator<DiscountCodeInputRequest> validator) =>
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
        Active = request.Active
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

    return Results.Created($"/private/discount-codes/{discountCode.Id}", response);
});

app.MapDelete("/private/discount-codes/{id:int}", async (int id, IDiscountCodeRepository discountCodeRepository) =>
{
    var deleted = await discountCodeRepository.DeleteAsync(id);
    return deleted ? Results.NoContent() : Results.NotFound($"Discount code with id {id} was not found.");
});

// ---------------------------- Endpoints for Pulse ---------------------------------------------------------

app.MapGet("/pulse/telemetry/{vehicleId}", async (string vehicleId, int? count, IPulseTelemetryRepository telemetryRepository, CancellationToken cancellationToken) =>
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
});

app.MapGet("/pulse/diagnostics/{vehicleId}", async (string vehicleId, int? count, IPulseDiagnosticRepository diagnosticRepository, CancellationToken cancellationToken) =>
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
});

app.MapGet("/pulse/snapshot/{vehicleId}", async (string vehicleId, int? recentCount, IPulseTelemetryRepository telemetryRepository, IPulseDiagnosticRepository diagnosticRepository, CancellationToken cancellationToken) =>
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
});

app.MapGrpcService<PulseGrpcService>();
app.MapHub<PulseHub>("/pulse-hub");


app.Run();