namespace NovaDrive.Api.Mappings;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<User, UserResponse>();
        CreateMap<Passenger, PassengerProfileResponse>();
        CreateMap<Vehicle, VehicleProfileResponse>();
    }
}
