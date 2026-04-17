#nullable enable

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.Configure<DatabaseSettings>(
    builder.Configuration.GetSection("ConnectionStrings"));
builder.Services.Configure<SmtpSettings>(
    builder.Configuration.GetSection("Smtp"));

// enable automapper
builder.Services.AddAutoMapper(cfg => cfg.AddProfile<NovaDrive.Api.Mappings.MappingProfile>());
builder.Services.AddValidatorsFromAssemblyContaining<UserInputRequestValidator>();

builder.Services.AddDbContext<NovaDriveDbContext>((serviceProvider, options) =>
{
    var databaseSettings = serviceProvider.GetRequiredService<IOptions<DatabaseSettings>>().Value;
    options.UseNpgsql(databaseSettings.PostgreSQL);
});
// register repositories
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IMaintenanceRepository, MaintenanceRepository>();
builder.Services.AddScoped<ISupportTicketRepository, SupportTicketRepository>();
builder.Services.AddScoped<IRideRepository, RideRepository>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
// register services
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IOperationsService, OperationsService>();
builder.Services.AddScoped<IRideService, RideService>();
builder.Services.AddScoped<IPdfReceiptService, PdfReceiptService>();
builder.Services.AddScoped<IReceiptEmailService, ReceiptEmailService>();

var app = builder.Build();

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

app.MapPut("/private/rides/{id:int}/assign-vehicle", async (int id, AssignVehicleInputRequest request, IRideService rideService) =>
{
    try
    {
        var ride = await rideService.AssignVehicle(id, request);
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
    catch (KeyNotFoundException exception)
    {
        return Results.BadRequest(new
        {
            message = exception.Message
        });
    }
});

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


app.Run();