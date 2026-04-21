#nullable enable

namespace NovaDrive.Api.Services;

public interface ISecuritySeeder
{
    Task SeedAsync(CancellationToken cancellationToken = default);
}

public sealed class SecuritySeeder(
    NovaDriveDbContext dbContext,
    IPasswordHasher<User> passwordHasher,
    IOptions<SecuritySeedSettings> seedSettingsOptions) : ISecuritySeeder
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var settings = seedSettingsOptions.Value;
        var adminEmail = settings.AdminEmail.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(settings.AdminPassword))
        {
            return;
        }

        var existingAdmin = await dbContext.Set<User>()
            .FirstOrDefaultAsync(user => user.Email == adminEmail, cancellationToken);

        if (existingAdmin != null)
        {
            existingAdmin.Role = UserRole.Admin;
            await dbContext.SaveChangesAsync(cancellationToken);
            return;
        }

        var admin = new User
        {
            Email = adminEmail,
            Role = UserRole.Admin,
            LastLoginAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        admin.PasswordHash = passwordHasher.HashPassword(admin, settings.AdminPassword);

        dbContext.Set<User>().Add(admin);
        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
