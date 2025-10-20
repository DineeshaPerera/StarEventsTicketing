using QRCoder;
using StarEventsTicketing.Services;

namespace StarEventsTicketing.Utilities
{
    public class QRService : IQRService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<QRService> _logger;

        public QRService(IConfiguration configuration, ILogger<QRService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<string> GenerateQRCodeAsync(string data)
        {
            try
            {
                if (string.IsNullOrEmpty(data))
                    throw new ArgumentException("Data cannot be null or empty");

                var baseUrl = _configuration["QRCodeSettings:BaseUrl"] ?? "https://starevents.com/validate/";
                var qrData = $"{baseUrl}{data}";

                using var qrGenerator = new QRCodeGenerator();
                using var qrCodeData = qrGenerator.CreateQrCode(qrData, QRCodeGenerator.ECCLevel.Q);
                using var qrCode = new PngByteQRCode(qrCodeData);

                var qrCodeBytes = qrCode.GetGraphic(20);
                var base64String = Convert.ToBase64String(qrCodeBytes);

                return await Task.FromResult($"data:image/png;base64,{base64String}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating QR code for data: {Data}", data);
                throw;
            }
        }

        public async Task<byte[]> GenerateQRCodeImageAsync(string data, int pixelsPerModule = 20)
        {
            try
            {
                if (string.IsNullOrEmpty(data))
                    throw new ArgumentException("Data cannot be null or empty");

                var baseUrl = _configuration["QRCodeSettings:BaseUrl"] ?? "https://starevents.com/validate/";
                var qrData = $"{baseUrl}{data}";

                using var qrGenerator = new QRCodeGenerator();
                using var qrCodeData = qrGenerator.CreateQrCode(qrData, QRCodeGenerator.ECCLevel.Q);
                using var qrCode = new PngByteQRCode(qrCodeData);

                var qrCodeBytes = qrCode.GetGraphic(pixelsPerModule);
                return await Task.FromResult(qrCodeBytes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating QR code image for data: {Data}", data);
                throw;
            }
        }

        public async Task<bool> ValidateQRCodeAsync(string qrData)
        {
            try
            {
                if (string.IsNullOrEmpty(qrData))
                    return false;

                var baseUrl = _configuration["QRCodeSettings:BaseUrl"] ?? "https://starevents.com/validate/";

                if (!qrData.StartsWith(baseUrl))
                    return false;

                var bookingReference = qrData.Substring(baseUrl.Length);
                return await Task.FromResult(bookingReference.StartsWith("BK") && bookingReference.Length > 10);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error validating QR code data: {Data}", qrData);
                return false;
            }
        }

        public async Task<string> GenerateQRCodeAsBase64Async(string data, int pixelsPerModule = 20)
        {
            return await GenerateQRCodeAsync(data);
        }
    }
}