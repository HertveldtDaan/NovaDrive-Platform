#nullable enable

using System.Net;
using System.Net.Mail;
using System.Text;

namespace NovaDrive.Api.Services;

public interface IPdfReceiptService
{
    byte[] BuildRideReceiptPdf(Ride ride, Payment payment, Passenger passenger);
}

public interface IReceiptEmailService
{
    Task SendRideReceipt(string toEmail, byte[] pdfBytes, string fileName);
}

public sealed class PdfReceiptService : IPdfReceiptService
{
    public byte[] BuildRideReceiptPdf(Ride ride, Payment payment, Passenger passenger)
    {
        // Minimal PDF content for receipt generation without extra dependencies.
        var receiptText = $"Ride receipt\\nRideId: {ride.Id}\\nPassenger: {passenger.FullName}\\nFrom: {ride.PickupLocationLatitude}, {ride.PickupLocationLongitude}\\nTo: {ride.DestinationLocationLatitude}, {ride.DestinationLocationLongitude}\\nAmount: {payment.Amount} {payment.Currency}\\nStatus: {payment.Status}\\nRef: {payment.BankTransactionReference}\\nPaidAt: {payment.PaidAt:O}";
        var escaped = receiptText.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)").Replace("\r\n", "\\n").Replace("\n", "\\n");

        var pdf = "%PDF-1.1\n" +
                  "1 0 obj<< /Type /Catalog /Pages 2 0 R>>endobj\n" +
                  "2 0 obj<< /Type /Pages /Kids [3 0 R] /Count 1>>endobj\n" +
                  "3 0 obj<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>endobj\n" +
                  $"4 0 obj<< /Length {escaped.Length + 32}>>stream\nBT /F1 10 Tf 50 740 Td ({escaped}) Tj ET\nendstream\nendobj\n" +
                  "5 0 obj<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>endobj\n" +
                  "xref\n0 6\n0000000000 65535 f \n" +
                  "0000000010 00000 n \n0000000065 00000 n \n0000000122 00000 n \n0000000250 00000 n \n0000000000 00000 n \n" +
                  "trailer<< /Size 6 /Root 1 0 R>>\nstartxref\n0\n%%EOF";

        return Encoding.ASCII.GetBytes(pdf);
    }
}

public sealed class ReceiptEmailService(IOptions<SmtpSettings> _smtpOptions) : IReceiptEmailService
{
    public async Task SendRideReceipt(string toEmail, byte[] pdfBytes, string fileName)
    {
        var smtp = _smtpOptions.Value;

        if (string.IsNullOrWhiteSpace(smtp.Host) || string.IsNullOrWhiteSpace(smtp.FromEmail) || string.IsNullOrWhiteSpace(toEmail))
        {
            return;
        }

        using var client = new SmtpClient(smtp.Host, smtp.Port)
        {
            EnableSsl = smtp.EnableSsl,
            Credentials = string.IsNullOrWhiteSpace(smtp.Username)
                ? CredentialCache.DefaultNetworkCredentials
                : new NetworkCredential(smtp.Username, smtp.Password)
        };

        using var message = new MailMessage
        {
            From = new MailAddress(smtp.FromEmail, smtp.FromName),
            Subject = "NovaDrive - Ride receipt",
            Body = "Your ride was completed. The receipt is attached as PDF."
        };

        message.To.Add(toEmail);
        message.Attachments.Add(new Attachment(new MemoryStream(pdfBytes), fileName, "application/pdf"));

        await client.SendMailAsync(message);
    }
}
