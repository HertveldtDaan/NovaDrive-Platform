# 🚀 Quick Start Guide - NovaDrive Tests

## Running the Tests

### Option 1: Run All Tests

```bash
cd NovaDrive.Test
dotnet test
```

### Option 2: Run Specific Test Class

```bash
# Unit Tests
dotnet test --filter "ClassName=PricingCalculationServiceTests"
dotnet test --filter "ClassName=UserServiceTests"

# Integration Tests
dotnet test --filter "ClassName=UserManagementIntegrationTests"
dotnet test --filter "ClassName=RideManagementIntegrationTests"
dotnet test --filter "ClassName=PaymentProcessingIntegrationTests"
dotnet test --filter "ClassName=DiscountCodeIntegrationTests"
dotnet test --filter "ClassName=MaintenanceIntegrationTests"
```

### Option 3: Run with Visual Studio

- Open NovaDrive.Test.csproj
- Go to Test > Run All Tests (Ctrl+R, A)
- Or use Test Explorer (Ctrl+E, T)

## What Each Test File Tests

### 📊 Unit Tests (UnitTests/)

- **PricingCalculationServiceTests.cs** - Pricing logic
  - Price calculations based on distance
  - Discount application
  - Peak hour multipliers

- **UserServiceTests.cs** - User management (with mocks)
  - Getting users
  - Creating users
  - Updating users
  - Deleting users

### 🌐 Integration Tests (IntegrationTests/)

- **UserManagementIntegrationTests.cs** - Full user API
  - Create, read, update, delete users
  - Email validation
  - Duplicate prevention

- **RideManagementIntegrationTests.cs** - Full ride API
  - Create rides
  - Update ride status
  - Complete rides
  - Cancel rides

- **PaymentProcessingIntegrationTests.cs** - Full payment API
  - Create payments
  - Process payments
  - Refund payments
  - Status updates

- **DiscountCodeIntegrationTests.cs** - Full discount API
  - Create discount codes
  - Validate codes
  - Apply discounts
  - Update/delete codes

- **MaintenanceIntegrationTests.cs** - Full maintenance API
  - Schedule maintenance
  - Update maintenance status
  - Cancel maintenance
  - Get statistics

## Key Testing Concepts

### Test Containers ✅

- Automatically starts PostgreSQL in Docker
- Each test gets isolated database
- Clean up happens automatically

### Mocking ✅

- Unit tests use Moq to mock repositories
- Isolates business logic from data layer
- Enables fast test execution

### Fluent Assertions ✅

- Readable: `result.Should().Be(45.99m)`
- Clear error messages
- IntelliSense support

## Common Issues & Solutions

**Issue: "Docker daemon not running"**

```bash
# Start Docker Desktop
# Or run Docker from command line
docker daemon
```

**Issue: "Port already in use"**

- Test Containers picks random ports
- Make sure no other services use those ports

**Issue: "Test timeout"**

- First run takes longer (container startup)
- Subsequent runs are faster
- Increase timeout in test settings if needed

## Adding New Tests

1. **Create new test file** in appropriate folder (UnitTests/ or IntegrationTests/)
2. **Name it**: `FeatureName{Type}Tests.cs` (e.g., `PaymentServiceTests.cs`)
3. **Follow pattern**:
   ```csharp
   public class MyFeatureTests : IAsyncLifetime
   {
       // For integration tests, inherit from IAsyncLifetime
       // For unit tests, no inheritance needed

       [Fact]
       public async Task MethodName_Condition_ExpectedResult()
       {
           // Arrange
           // Act
           // Assert
       }
   }
   ```

## Running Tests from Command Line

```bash
# Run all tests
dotnet test

# Run with verbose output
dotnet test --verbosity detailed

# Run specific namespace
dotnet test --filter "FullyQualifiedName~UserManagement"

# Run tests matching pattern
dotnet test --filter "MethodName~CreateRide"

# Stop on first failure
dotnet test --no-build --stop-on-failure

# Parallel execution (default)
dotnet test --parallel

# Sequential execution
dotnet test -p:MaxParallelThreads=1
```

## Viewing Results in Visual Studio

1. Open **Test Explorer** (View > Test Explorer)
2. See all tests organized by class
3. Green ✅ = Passed
4. Red ❌ = Failed
5. Blue ◐ = Not run yet
6. Right-click test > Run Selected Tests

## Next Steps

1. ✅ Run the tests: `dotnet test`
2. ✅ Verify all tests pass (they're examples, adjust assertions as needed)
3. ✅ Add tests for your API endpoints
4. ✅ Use Test Containers for integration tests
5. ✅ Use Mocks for unit tests
6. ✅ Follow the AAA pattern in all tests

## Integration with CI/CD

These tests can run in your GitHub Actions, Azure DevOps, or GitLab CI pipeline:

```yaml
# GitHub Actions example
- name: Run Tests
  run: dotnet test --verbosity detailed
```

## Need Help?

Refer to README.md for:

- Detailed documentation
- Best practices
- Common patterns
- FAQ section

---

**Start testing! 🧪**
