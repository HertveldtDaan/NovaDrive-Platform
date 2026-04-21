#nullable enable

using HotChocolate.Data;
using HotChocolate.Types;

namespace NovaDrive.Api.GraphQL;

public sealed class VehicleQueries
{
    [UseProjection]
    [UseFiltering]
    [UseSorting]
    public IQueryable<Vehicle> GetVehicles([Service] NovaDriveDbContext dbContext)
    {
        return dbContext.Vehicles.AsNoTracking();
    }
}

public sealed class VehicleGraphQLType : ObjectType<Vehicle>
{
    protected override void Configure(IObjectTypeDescriptor<Vehicle> descriptor)
    {
        descriptor.Field(vehicle => vehicle.Rides).Ignore();
        descriptor.Field(vehicle => vehicle.Maintenances).Ignore();
    }
}

public sealed class VehicleTypeGraphQLType : EnumType<VehicleType>
{
    protected override void Configure(IEnumTypeDescriptor<VehicleType> descriptor)
    {
        descriptor.BindValuesExplicitly();

        descriptor.Value(VehicleType.Standard).Name("Standard");
        descriptor.Value(VehicleType.Van).Name("Van");
        descriptor.Value(VehicleType.Luxury).Name("Luxury");
    }
}
