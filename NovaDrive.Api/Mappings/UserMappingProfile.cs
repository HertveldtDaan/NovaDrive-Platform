namespace NovaDrive.Api.Mappings;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<User, UserResponse>();
        CreateMap<Passenger, PassengerProfileResponse>();
        CreateMap<Vehicle, VehicleProfileResponse>();
        CreateMap<Vehicle, VehicleSummaryResponse>();
        CreateMap<MaintenanceInputRequest, Maintenance>();
        CreateMap<Maintenance, MaintenanceResponse>();
        CreateMap<SupportTicketInputRequest, SupportTicket>();
        CreateMap<Passenger, SupportTicketPassengerResponse>();
        CreateMap<SupportTicket, SupportTicketResponse>();
        CreateMap<Payment, PaymentResponse>();
        CreateMap<Ride, RideResponse>();
    }
}
