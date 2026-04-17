#nullable enable

using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
    options.SerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
});

builder.Services.Configure<DatabaseSettings>(
    builder.Configuration.GetSection("ConnectionStrings"));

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
// register services
builder.Services.AddScoped<IUserService, UserService>();

var app = builder.Build();

app.MapGet("/", () => "Hello World!");

app.MapGet("/users", async (IUserService userService) =>
    Results.Ok(await userService.GetAllUsers()));

app.MapGet("/users/{id:int}", async (int id, IUserService userService) =>
{
    var user = await userService.GetUserById(id);
    return user == null ? Results.NotFound() : Results.Ok(user);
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
        return updatedUser == null ? Results.NotFound() : Results.Ok(updatedUser);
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
    return deleted ? Results.NoContent() : Results.NotFound();
});

app.Run();