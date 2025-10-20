namespace StarEventsTicketing.Services
{
    public interface IQRService
    {
        Task<string> GenerateQRCodeAsync(string data);
        Task<byte[]> GenerateQRCodeImageAsync(string data, int pixelsPerModule = 20);
        Task<bool> ValidateQRCodeAsync(string qrData);
    }
}