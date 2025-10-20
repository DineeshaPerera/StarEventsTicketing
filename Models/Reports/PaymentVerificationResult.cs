using System;
using System.Collections.Generic;

namespace StarEventsTicketing.Models.Reports
{
    public class PaymentVerificationResult : BasePaymentResult
    {
        private string _transactionId;
        private decimal _amount;

        public string TransactionId
        {
            get => _transactionId;
            set => _transactionId = !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;
        }

        public string PaymentReference { get; set; }
        public string BookingReference { get; set; }

        public decimal Amount
        {
            get => _amount;
            set => _amount = value >= 0 ? value : 0;
        }

        public string Currency { get; set; } = "LKR";
        public PaymentStatus PaymentStatus { get; set; }
        public DateTime? PaymentDate { get; set; }

        public string GatewayName { get; set; }
        public string GatewayTransactionId { get; set; }
        public string GatewayResponseCode { get; set; }
        public string GatewayResponseMessage { get; set; }

        public DateTime VerificationDate { get; set; } = DateTime.Now;
        public VerificationMethod VerificationMethod { get; set; }
        public VerificationStatus VerificationStatus { get; set; }

        public bool IsSignatureValid { get; set; }
        public bool IsAmountMatch { get; set; }
        public bool IsCurrencyMatch { get; set; }
        public string SecurityToken { get; set; }
        public DateTime? TokenExpiry { get; set; }

        public Dictionary<string, string> GatewayMetadata { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, object> VerificationData { get; set; } = new Dictionary<string, object>();
        public List<string> VerificationSteps { get; set; } = new List<string>();
        public List<string> Warnings { get; set; } = new List<string>();

        public string CustomerEmail { get; set; }
        public string CustomerName { get; set; }
        public string MaskedCardNumber { get; set; }
        public string PaymentMethod { get; set; }

        public PaymentVerificationResult()
        {
            ResponseTime = DateTime.Now;
        }

        public PaymentVerificationResult(string transactionId, string gatewayName) : this()
        {
            TransactionId = transactionId;
            GatewayName = gatewayName;
        }

        public bool IsVerified => Success && VerificationStatus == VerificationStatus.Verified;
        public bool IsPendingVerification => VerificationStatus == VerificationStatus.Pending;
        public bool IsFailedVerification => VerificationStatus == VerificationStatus.Failed;

        public bool IsPaymentSuccessful => PaymentStatus == PaymentStatus.Completed;
        public bool IsPaymentPending => PaymentStatus == PaymentStatus.Pending;
        public bool IsPaymentFailed => PaymentStatus == PaymentStatus.Failed;

        public bool IsTokenValid()
        {
            return !string.IsNullOrEmpty(SecurityToken) &&
                   (!TokenExpiry.HasValue || TokenExpiry.Value > DateTime.Now);
        }

        public bool IsCompleteMatch()
        {
            return IsSignatureValid && IsAmountMatch && IsCurrencyMatch;
        }

        public TimeSpan TimeSincePayment => PaymentDate.HasValue ?
            DateTime.Now - PaymentDate.Value : TimeSpan.Zero;

        public void MarkAsVerified(string method = "GatewayAPI")
        {
            VerificationStatus = VerificationStatus.Verified;
            VerificationMethod = (VerificationMethod)Enum.Parse(typeof(VerificationMethod), method);
            Success = true;
            Message = "Payment verified successfully";
        }

        public void MarkAsFailed(string reason, string method = "GatewayAPI")
        {
            VerificationStatus = VerificationStatus.Failed;
            VerificationMethod = (VerificationMethod)Enum.Parse(typeof(VerificationMethod), method);
            Success = false;
            Message = $"Payment verification failed: {reason}";
        }

        public void MarkAsPending(string method = "GatewayAPI")
        {
            VerificationStatus = VerificationStatus.Pending;
            VerificationMethod = (VerificationMethod)Enum.Parse(typeof(VerificationMethod), method);
            Success = false;
            Message = "Payment verification pending";
        }

        public void AddVerificationStep(string step, bool success = true, string details = null)
        {
            var stepInfo = $"[{DateTime.Now:HH:mm:ss}] {step}: {(success ? "PASS" : "FAIL")}";
            if (!string.IsNullOrEmpty(details))
                stepInfo += $" - {details}";

            VerificationSteps.Add(stepInfo);
        }

        public void AddWarning(string warning)
        {
            if (!string.IsNullOrWhiteSpace(warning))
                Warnings.Add(warning);
        }

        public bool ValidateAgainstExpected(decimal expectedAmount, string expectedCurrency = "LKR")
        {
            IsAmountMatch = Amount == expectedAmount;
            IsCurrencyMatch = Currency == expectedCurrency;

            return IsAmountMatch && IsCurrencyMatch;
        }

        public VerificationSummary GetVerificationSummary()
        {
            return new VerificationSummary
            {
                IsVerified = IsVerified,
                IsCompleteMatch = IsCompleteMatch(),
                VerificationMethod = VerificationMethod,
                VerificationStepsCount = VerificationSteps.Count,
                WarningsCount = Warnings.Count,
                TimeToVerify = ResponseTime - (PaymentDate ?? DateTime.Now)
            };
        }

        public override string GetResultSummary()
        {
            if (IsVerified)
            {
                return $"Payment verified successfully. Status: {PaymentStatus}, Amount: {Amount} {Currency}";
            }
            else
            {
                return $"Payment verification {VerificationStatus.ToString().ToLower()}: {Message}";
            }
        }

        public string GetDetailedSummary()
        {
            return $@"
            Payment Verification Result
            Transaction: {TransactionId}
            Status: {VerificationStatus}
            Payment Status: {PaymentStatus}
            Amount: {Amount} {Currency}
            Method: {VerificationMethod}
            Verified: {IsVerified}
            Complete Match: {IsCompleteMatch()}
            Steps Completed: {VerificationSteps.Count}
            Warnings: {Warnings.Count}
            Time: {ResponseTime:yyyy-MM-dd HH:mm:ss}
            ";
        }

        public Dictionary<string, object> ToVerificationDictionary()
        {
            return new Dictionary<string, object>
            {
                ["TransactionId"] = TransactionId,
                ["PaymentReference"] = PaymentReference,
                ["BookingReference"] = BookingReference,
                ["Amount"] = Amount,
                ["Currency"] = Currency,
                ["PaymentStatus"] = PaymentStatus.ToString(),
                ["PaymentDate"] = PaymentDate,
                ["VerificationStatus"] = VerificationStatus.ToString(),
                ["VerificationMethod"] = VerificationMethod.ToString(),
                ["IsVerified"] = IsVerified,
                ["IsCompleteMatch"] = IsCompleteMatch(),
                ["GatewayName"] = GatewayName,
                ["GatewayResponseCode"] = GatewayResponseCode,
                ["CustomerEmail"] = CustomerEmail,
                ["VerificationSteps"] = VerificationSteps,
                ["Warnings"] = Warnings,
                ["ResponseTime"] = ResponseTime
            };
        }
    }

    public class VerificationSummary
    {
        public bool IsVerified { get; set; }
        public bool IsCompleteMatch { get; set; }
        public VerificationMethod VerificationMethod { get; set; }
        public int VerificationStepsCount { get; set; }
        public int WarningsCount { get; set; }
        public TimeSpan TimeToVerify { get; set; }

        public string GetSummary()
        {
            return $"Verified: {IsVerified}, Method: {VerificationMethod}, Steps: {VerificationStepsCount}, Time: {TimeToVerify.TotalSeconds:F2}s";
        }
    }

    public enum VerificationStatus
    {
        Pending = 0,
        Verified = 1,
        Failed = 2,
        Inconclusive = 3,
        Expired = 4
    }

    public enum VerificationMethod
    {
        GatewayAPI = 0,
        Database = 1,
        Webhook = 2,
        Manual = 3,
        Batch = 4,
        System = 5
    }
}