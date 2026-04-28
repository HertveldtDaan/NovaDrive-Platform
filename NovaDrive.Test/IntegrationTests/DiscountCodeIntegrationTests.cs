using NovaDrive.Test.Factories;

namespace NovaDrive.Test.IntegrationTests;

public class DiscountCodeRepositoryIntegrationTests : IAsyncLifetime
{
    private readonly PostgresTestContainerFactory _factory = new();

    public Task InitializeAsync() => _factory.InitializeAsync();

    public Task DisposeAsync() => _factory.DisposeAsync().AsTask();

    [Fact]
    public async Task AddAsync_ThenGetByCode_ReturnsPersistedDiscountCode()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NovaDriveDbContext>();
        var discountCodeRepository = new DiscountCodeRepository(dbContext);

        var discountCode = new DiscountCode
        {
            Code = $"SAVE-{Guid.NewGuid():N}"[..14],
            Type = DiscountType.Percentage,
            Value = 15m,
            ExpiryDate = DateTime.UtcNow.AddDays(7),
            MinimumRideValue = 0m,
            Active = true
        };

        await discountCodeRepository.Add(discountCode);

        var loaded = await discountCodeRepository.GetByCode(discountCode.Code);

        loaded.Should().NotBeNull();
        loaded!.Code.Should().Be(discountCode.Code);
        loaded.Value.Should().Be(15m);
    }

    [Fact]
    public async Task CodeExistsAsync_ReturnsTrueForStoredCode()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NovaDriveDbContext>();
        var discountCodeRepository = new DiscountCodeRepository(dbContext);

        var code = $"CODE-{Guid.NewGuid():N}"[..12];
        await discountCodeRepository.Add(new DiscountCode
        {
            Code = code,
            Type = DiscountType.Flat,
            Value = 5m,
            ExpiryDate = DateTime.UtcNow.AddDays(7),
            MinimumRideValue = 0m,
            Active = true
        });

        var exists = await discountCodeRepository.CodeExists(code);

        exists.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAsync_RemovesPersistedDiscountCode()
    {
        using var scope = _factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<NovaDriveDbContext>();
        var discountCodeRepository = new DiscountCodeRepository(dbContext);

        var discountCode = new DiscountCode
        {
            Code = $"DEL-{Guid.NewGuid():N}"[..12],
            Type = DiscountType.Flat,
            Value = 5m,
            ExpiryDate = DateTime.UtcNow.AddDays(7),
            MinimumRideValue = 0m,
            Active = true
        };

        await discountCodeRepository.Add(discountCode);

        var deleted = await discountCodeRepository.Delete(discountCode.Id);

        deleted.Should().BeTrue();
        (await discountCodeRepository.GetById(discountCode.Id)).Should().BeNull();
    }
}
