# NovaDrive.Test - Comprehensive Testing Guide

## 📚 Overview

This test suite demonstrates **best practices** for testing a modern .NET API with:

- ✅ **Unit Tests** - Testing business logic in isolation
- ✅ **Integration Tests** - Testing the full API stack with real database
- ✅ **Test Containers** - Automated PostgreSQL database for testing
- ✅ **Mocking** - Isolating dependencies with Moq
- ✅ **Fluent Assertions** - Readable and expressive test assertions

## 🏗️ Project Structure

```
NovaDrive.Test/
├── Factories/
│   └── PostgresTestContainerFactory.cs    # WebApplicationFactory with TestContainer
├── UnitTests/
│   └── ServiceTests/
│       ├── PricingCalculationServiceTests.cs     # Service unit tests
│       └── UserServiceTests.cs                    # Repository mocking examples
├── IntegrationTests/
│   ├── UserManagementIntegrationTests.cs    # Full user API flow
│   ├── RideManagementIntegrationTests.cs    # Full ride API flow
│   ├── PaymentProcessingIntegrationTests.cs # Full payment API flow
│   ├── DiscountCodeIntegrationTests.cs      # Full discount API flow
│   └── MaintenanceIntegrationTests.cs       # Full maintenance API flow
└── README.md (this file)
```

## 🚀 Getting Started

### Prerequisites

- .NET 10.0 or later
- Docker Desktop (for Test Containers)
- Visual Studio 2022 or VS Code

### Installation

1. **Build the test project:**

```bash
cd NovaDrive.Test
dotnet build
```

2. **Run all tests:**

```bash
dotnet test
```

3. **Run specific test class:**

```bash
dotnet test --filter "ClassName=PricingCalculationServiceTests"
```

4. **Run with verbose output:**

```bash
dotnet test --verbosity detailed
```

## 📖 Understanding Test Containers

### What is Test Containers?

**Test Containers** is a library that provides lightweight, throwaway Docker containers for testing. Instead of using:

- ❌ In-memory databases (unrealistic)
- ❌ Shared test databases (flaky, hard to debug)
- ✅ **Isolated real PostgreSQL containers for each test run**

### How We Use It

```csharp
// PostgresTestContainerFactory.cs
public class PostgresTestContainerFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:latest")
        .WithDatabase("novadrivetest")
        .WithUsername("testuser")
        .WithPassword("testpassword")
        .Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();  // Starts fresh PostgreSQL
    }

    public async Task DisposeAsync()
    {
        await _container.StopAsync();   // Cleans up after test
    }
}
```

**Benefits:**

- 🔄 Each test gets a fresh database
- 🐋 No external dependencies needed
- 🚀 Fast startup (< 1 second)
- 📊 Tests data persistence correctly

## 🧪 Test Types Explained

### Unit Tests (UnitTests/)

Tests **individual services** in isolation using mocks:

```csharp
[Fact]
public void CalculateRidePrice_ValidDistance_ReturnsCorrectPrice()
{
    // Arrange
    decimal distance = 10m;
    decimal basePricePerKm = 1.5m;

    // Act
    var result = _service.CalculateBasePrice(distance, basePricePerKm);

    // Assert
    result.Should().Be(15m);
}
```

**When to use Unit Tests:**

- Testing pure business logic
- Validating calculations and transformations
- Testing error handling

### Integration Tests (IntegrationTests/)

Tests **full API endpoints** with real database:

```csharp
[Fact]
public async Task CreateRide_WithValidData_ReturnsCreatedResult()
{
    // Arrange
    var createRequest = new { /* ride data */ };

    // Act
    var response = await _client.PostAsJsonAsync("/api/rides", createRequest);

    // Assert
    response.StatusCode.Should().Be(HttpStatusCode.Created);
}
```

**When to use Integration Tests:**

- Testing API endpoints
- Validating database persistence
- Testing business workflows

## 🧬 Mocking with Moq

### Example: UserServiceTests.cs

```csharp
private readonly Mock<IUserRepository> _mockUserRepository;

[Fact]
public async Task GetUser_WithValidId_ReturnsUser()
{
    // Arrange - Setup mock behavior
    var userId = Guid.NewGuid();
    _mockUserRepository.Setup(r => r.GetByIdAsync(userId))
        .ReturnsAsync(testUser);

    // Act
    var result = await _mockUserRepository.Object.GetByIdAsync(userId);

    // Assert
    result.Should().NotBeNull();
    _mockUserRepository.Verify(r => r.GetByIdAsync(userId), Times.Once);
}
```

**Key Moq Methods:**

- `Setup()` - Configure mock behavior
- `ReturnsAsync()` - Return async value
- `ThrowsAsync()` - Throw exception
- `Verify()` - Verify method was called

## 📊 Fluent Assertions

Readable assertion syntax:

```csharp
// Instead of:
Assert.Equal(45.99m, price);
Assert.NotNull(user);
Assert.Contains("Downtown", location);

// Write:
price.Should().Be(45.99m);
user.Should().NotBeNull();
location.Should().Contain("Downtown");
```

## 🧪 Test Patterns Used

### Arrange-Act-Assert (AAA)

Every test follows this pattern:

```csharp
[Fact]
public void Example_Pattern_Works()
{
    // ARRANGE - Setup test data
    var input = 10;

    // ACT - Perform action
    var result = Calculate(input);

    // ASSERT - Verify result
    result.Should().Be(20);
}
```

### Theory Tests

Test multiple scenarios with different data:

```csharp
[Theory]
[InlineData(100, 10, 90)]    // price, discount%, expected
[InlineData(100, 50, 50)]
[InlineData(100, 0, 100)]
public void ApplyDiscount_CalculatesCorrectly(decimal price, decimal percent, decimal expected)
{
    var result = _service.ApplyDiscount(price, percent);
    result.Should().Be(expected);
}
```

## 📈 Running Tests with Coverage

### Generate Code Coverage Report

```bash
# Run tests and collect coverage
dotnet test --collect:"XPlat Code Coverage"

# Install report generator
dotnet tool install -g dotnet-reportgenerator-globaltool

# Generate HTML report
reportgenerator -reports:"coverage.xml" -targetdir:"coveragereport" -reporttypes:Html

# Open report
start coveragereport/index.html
```

## 🔍 Test Organization

### By Service:

- **Pricing** - PricingCalculationServiceTests.cs
- **User** - UserServiceTests.cs

### By API Feature:

- **Users** - UserManagementIntegrationTests.cs
- **Rides** - RideManagementIntegrationTests.cs
- **Payments** - PaymentProcessingIntegrationTests.cs
- **Discounts** - DiscountCodeIntegrationTests.cs
- **Maintenance** - MaintenanceIntegrationTests.cs

## ⚡ Performance Tips

1. **Parallel Execution** - xUnit runs tests in parallel by default
2. **Shared Fixtures** - Use IAsyncLifetime for one-time setup
3. **Test Isolation** - Each test is independent
4. **Fast Assertions** - Fluent Assertions is optimized

## 🐛 Debugging Tests

### Run Single Test Class:

```bash
dotnet test --filter "ClassName=UserManagementIntegrationTests"
```

### Debug in VS Code:

Add breakpoint and press F5 to debug

### View Detailed Output:

```bash
dotnet test --verbosity detailed
```

## 📋 Naming Conventions

Tests follow the pattern: `MethodName_Condition_ExpectedResult`

Examples:

- ✅ `CreateRide_WithValidData_ReturnsCreatedResult`
- ✅ `ApplyDiscount_WithInvalidPercentage_ReturnsBadRequest`
- ✅ `GetUser_WithInvalidId_ReturnsNull`

## 🎯 Best Practices

1. **One Assertion Focus** - Each test verifies one behavior
2. **Descriptive Names** - Test name explains what's being tested
3. **No Test Dependencies** - Tests can run in any order
4. **Use Mocks** - For unit tests, mock external dependencies
5. **Use Real DB** - For integration tests, use Test Containers
6. **Arrange-Act-Assert** - Follow AAA pattern
7. **Don't Test Framework** - Test your code, not xUnit/EF Core

## 🚀 CI/CD Integration

### GitHub Actions Example:

```yaml
- name: Run Tests
  run: dotnet test --verbosity detailed

- name: Upload Coverage
  uses: codecov/codecov-action@v3
```

## 📚 References

- [xUnit Documentation](https://xunit.net/docs/getting-started)
- [Moq Documentation](https://github.com/moq/moq4)
- [Fluent Assertions](https://fluentassertions.com/)
- [Test Containers](https://testcontainers.com/)
- [Arrange-Act-Assert Pattern](https://automationpanda.com/2020/07/07/arrange-act-assert/)

## 🤝 Contributing

When adding new tests:

1. Follow the naming convention
2. Group related tests with `#region` comments
3. Use [Fact] for single scenario, [Theory] for multiple
4. Use Test Containers for integration tests
5. Mock external dependencies in unit tests

## ❓ FAQ

**Q: Why Test Containers instead of in-memory database?**
A: Test Containers use a real PostgreSQL database, providing realistic testing while maintaining isolation and speed.

**Q: Should all tests use Test Containers?**
A: No. Unit tests should use mocks for speed. Only integration tests that verify database interactions should use containers.

**Q: How long do tests take to run?**
A: First run: ~5-10 seconds (container startup). Subsequent runs: <1 second per test.

**Q: Can I run tests without Docker?**
A: Not with Test Containers. You'll need Docker Desktop installed and running.

---

**Happy Testing! 🎉**
