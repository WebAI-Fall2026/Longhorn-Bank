namespace LonghornBank.Services
{
    public interface IBankEmailSender
    {
        Task SendAsync(string? recipient, string subject, string body);
    }
}
