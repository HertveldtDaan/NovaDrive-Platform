#nullable enable

using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace NovaDrive.Api.Services;

public interface IPdfReceiptService
{
    byte[] BuildRideReceiptPdf(Ride ride, Payment payment, Passenger passenger);
}

public sealed class PdfReceiptService : IPdfReceiptService
{
    private static readonly CultureInfo BelgianCulture = CultureInfo.GetCultureInfo("nl-BE");

    public byte[] BuildRideReceiptPdf(Ride ride, Payment payment, Passenger passenger)
    {
        var rideDate = payment.PaidAt ?? DateTime.UtcNow.AddHours(2);
        var passengerEmail = passenger.User?.Email;
        var vehicleDescription = GetVehicleDescription(ride);
        var routeDescription = $"{FormatCoordinate(ride.PickupLocationLatitude)}, {FormatCoordinate(ride.PickupLocationLongitude)} -> {FormatCoordinate(ride.DestinationLocationLatitude)}, {FormatCoordinate(ride.DestinationLocationLongitude)}";

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(32);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(textStyle => textStyle.FontFamily("Helvetica").FontSize(10).FontColor(Colors.Grey.Darken4));

                page.Header().Element(header =>
                {
                    header.PaddingBottom(12).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Element(container =>
                    {
                        container.Row(row =>
                        {
                            row.RelativeItem().Column(column =>
                            {
                                column.Item().Text("NovaDrive").FontSize(22).SemiBold().FontColor(Colors.Blue.Darken2);
                                column.Item().Text("Ride receipt").FontSize(12).FontColor(Colors.Grey.Darken2);
                            });

                            row.ConstantItem(160).AlignRight().Column(column =>
                            {
                                column.Item().Text($"Receipt #{ride.Id}").SemiBold().FontSize(14);
                                column.Item().Text(FormatDateTime(rideDate)).FontColor(Colors.Grey.Darken2);
                            });
                        });
                    });
                });

                page.Content().PaddingVertical(20).Column(column =>
                {
                    column.Spacing(16);

                    column.Item().Element(container => CreateSummaryBanner(container, payment));

                    column.Item().Row(row =>
                    {
                        row.RelativeItem().Element(container => CreateDetailCard(container, "Passenger", new[]
                        {
                            ("Name", passenger.FullName),
                            ("Email", passengerEmail ?? "N/A"),
                            ("Passenger ID", passenger.Id.ToString())
                        }));

                        row.ConstantItem(12);

                        row.RelativeItem().Element(container => CreateDetailCard(container, "Ride & Vehicle", new[]
                        {
                            ("Vehicle", vehicleDescription),
                            ("Ride status", ride.Status.ToString()),
                            ("Payment status", payment.Status.ToString())
                        }));
                    });

                    column.Item().Element(container => CreateDetailCard(container, "Trip route", new[]
                    {
                        ("Pickup", FormatCoordinate(ride.PickupLocationLatitude) + ", " + FormatCoordinate(ride.PickupLocationLongitude)),
                        ("Destination", FormatCoordinate(ride.DestinationLocationLatitude) + ", " + FormatCoordinate(ride.DestinationLocationLongitude)),
                        ("Route", routeDescription)
                    }));

                    column.Item().Element(container => CreateDetailCard(container, "Payment", new[]
                    {
                        ("Amount", FormatMoney(payment.Amount)),
                        ("Currency", payment.Currency.ToString()),
                        ("Reference", string.IsNullOrWhiteSpace(payment.BankTransactionReference) ? "N/A" : payment.BankTransactionReference!),
                        ("Applied discount", string.IsNullOrWhiteSpace(payment.AppliedDiscountCode) ? "None" : payment.AppliedDiscountCode!),
                        ("Paid at", FormatDateTime(rideDate))
                    }));

                    column.Item().PaddingTop(6).Text("Thank you for riding with NovaDrive.").FontSize(10).FontColor(Colors.Grey.Darken1);
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Generated on ").FontColor(Colors.Grey.Darken2);
                    text.Span(FormatDateTime(DateTime.UtcNow.AddHours(2))).SemiBold();
                });
            });
        }).GeneratePdf();
    }

    private static void CreateSummaryBanner(IContainer container, Payment payment)
    {
        container
            .Background(Colors.Blue.Darken2)
            .Padding(16)
            .Row(row =>
            {
                row.RelativeItem().Column(column =>
                {
                    column.Item().Text("Payment summary").FontSize(13).SemiBold().FontColor(Colors.White);
                    column.Item().Text($"Status: {payment.Status}").FontColor(Colors.White);
                });

                row.ConstantItem(140).AlignRight().Column(column =>
                {
                    column.Item().Text(FormatMoney(payment.Amount)).FontSize(18).SemiBold().FontColor(Colors.White);
                    column.Item().Text(payment.Currency.ToString()).FontColor(Colors.White);
                });
            });
    }

    private static void CreateDetailCard(IContainer container, string title, IEnumerable<(string Label, string Value)> rows)
    {
        container
            .Background(Colors.Grey.Lighten5)
            .Border(1)
            .BorderColor(Colors.Grey.Lighten2)
            .Padding(14)
            .Column(column =>
            {
                column.Spacing(8);
                column.Item().Text(title).FontSize(12).SemiBold().FontColor(Colors.Blue.Darken2);

                foreach (var (label, value) in rows)
                {
                    column.Item().Row(row =>
                    {
                        row.ConstantItem(110).Text(label).FontColor(Colors.Grey.Darken2);
                        row.RelativeItem().Text(value).SemiBold();
                    });
                }
            });
    }

    private static string GetVehicleDescription(Ride ride)
    {
        if (ride.Vehicle == null)
        {
            return "N/A";
        }

        return $"{ride.Vehicle.VehicleType} - {ride.Vehicle.Model} ({ride.Vehicle.LicensePlate})";
    }

    private static string FormatCoordinate(double coordinate)
    {
        return coordinate.ToString("0.000000", BelgianCulture);
    }

    private static string FormatDateTime(DateTime dateTime)
    {
        return dateTime.ToString("dd/MM/yyyy HH:mm", BelgianCulture);
    }

    private static string FormatMoney(decimal amount)
    {
        return amount.ToString("C2", BelgianCulture);
    }
}
