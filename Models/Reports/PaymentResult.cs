using System;
using System.Collections.Generic;

namespace StarEventsTicketing.Models.Reports
{
    public class PaymentResult
    {
        private bool _success;
        private string _transactionId;
        private decimal _amount;
        private string _currency;

        public bool Success
        {
            get => _success;
            private set => _success = value;
        }

        public string TransactionId
        {
            get => _transactionId;
            private set => _transactionId = !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;
        }

        public string PaymentReference { get; private set; }
        public string GatewayReference { get; private set; }

        public decimal Amount
        {
            get => _amount;
            private set => _amount = value >= 0 ? value : 0;
        }

        public string Currency
        {
            get => _currency;
            private set => _currency = !string.IsNullOrWhiteSpace(value) ? value.ToUpper() : "LKR";
        }

        public PaymentStatus Status { get; private set; }
        public DateTime TransactionDate { get; private set; } = DateTime.Now;
        public DateTime? SettlementDate { get; private set; }

        public string GatewayResponseCode { get; private set; }
        public string GatewayResponseMessage { get; private set; }
        public string GatewayName { get; private set; }
        public Dictionary<string, string> GatewayMetadata { get; private set; } = new Dictionary<string, string>();

        public string ErrorCode { get; private set; }
        public string ErrorMessage { get; private set; }
        public Exception Exception { get; private set; }
        public bool IsSystemError => !Success && Exception != null;

        public string CustomerEmail { get; private set; }
        public string CustomerPhone { get; private set; }
        public string MaskedCardNumber { get; private set; }
        public string PaymentMethod { get; private set; } = "CreditCard";

        public bool IsSecure { get; private set; } = true;
        public string SecurityToken { get; private set; }
        public DateTime? TokenExpiry { get; private set; }

        public List<string> Warnings { get; private set; } = new List<string>();
        public List<string> Notifications { get; private set; } = new List<string>();
        public Dictionary<string, object> AdditionalData { get; private set; } = new Dictionary<string, object>();

        public string InitiatedBy { get; private set; }
        public string IpAddress { get; private set; }
        public string UserAgent { get; private set; }

        private PaymentResult() { }

        public static PaymentResult SuccessResult(
            string transactionId,
            string paymentReference,
            decimal amount,
            string currency = "LKR",
            string gatewayName = "DefaultGateway")
        {
            return new PaymentResult
            {
                Success = true,
                TransactionId = transactionId,
                PaymentReference = paymentReference,
                Amount = amount,
                Currency = currency,
                Status = PaymentStatus.Completed,
                GatewayName = gatewayName
            };
        }

        public static PaymentResult Failure(string errorMessage, string errorCode = null)
        {
            return new PaymentResult
            {
                Success = false,
                ErrorMessage = errorMessage,
                ErrorCode = errorCode,
                Status = PaymentStatus.Failed
            };
        }

        public static PaymentResult Failure(string errorMessage, string errorCode, Exception exception)
        {
            return new PaymentResult
            {
                Success = false,
                ErrorMessage = errorMessage,
                ErrorCode = errorCode,
                Exception = exception,
                Status = PaymentStatus.Failed
            };
        }

        public PaymentResult WithGatewayMetadata(string key, string value)
        {
            if (!string.IsNullOrWhiteSpace(key))
                GatewayMetadata[key] = value;
            return this;
        }

        public PaymentResult WithCustomerInfo(string email, string phone = null)
        {
            CustomerEmail = email;
            CustomerPhone = phone;
            return this;
        }

        public PaymentResult WithCardInfo(string maskedCardNumber, string paymentMethod = "CreditCard")
        {
            MaskedCardNumber = maskedCardNumber;
            PaymentMethod = paymentMethod;
            return this;
        }

        public PaymentResult WithSettlementDate(DateTime settlementDate)
        {
            SettlementDate = settlementDate;
            return this;
        }

        public PaymentResult WithWarning(string warning)
        {
            if (!string.IsNullOrWhiteSpace(warning))
                Warnings.Add(warning);
            return this;
        }

        public PaymentResult WithNotification(string notification)
        {
            if (!string.IsNullOrWhiteSpace(notification))
                Notifications.Add(notification);
            return this;
        }

        public PaymentResult WithAdditionalData(string key, object value)
        {
            if (!string.IsNullOrWhiteSpace(key))
                AdditionalData[key] = value;
            return this;
        }

        public PaymentResult WithAuditInfo(string initiatedBy, string ipAddress, string userAgent)
        {
            InitiatedBy = initiatedBy;
            IpAddress = ipAddress;
            UserAgent = userAgent;
            return this;
        }

        public bool HasWarnings => Warnings.Count > 0;
        public bool HasNotifications => Notifications.Count > 0;
        public bool IsPending => Status == PaymentStatus.Pending;
        public bool IsCompleted => Status == PaymentStatus.Completed;
        public bool IsFailed => Status == PaymentStatus.Failed;
        public bool IsRefunded => Status == PaymentStatus.Refunded;
        public bool RequiresRetry => Status == PaymentStatus.Pending || Status == PaymentStatus.GatewayError;

        public string GetSummary()
        {
            if (Success)
            {
                return $"Payment {TransactionId} completed successfully. Amount: {Amount} {Currency}";
            }
            else
            {
                return $"Payment failed: {ErrorMessage}";
            }
        }

        public bool IsAmountValid(decimal expectedAmount, string expectedCurrency = "LKR")
        {
            return Success &&
                   Amount == expectedAmount &&
                   Currency == expectedCurrency;
        }

        public void ValidateResult()
        {
            if (Success && string.IsNullOrWhiteSpace(TransactionId))
                throw new InvalidOperationException("Successful payment must have a transaction ID");

            if (Success && Amount <= 0)
                throw new InvalidOperationException("Payment amount must be positive for successful payment");

            if (Success && string.IsNullOrWhiteSpace(GatewayName))
                throw new InvalidOperationException("Gateway name must be specified for successful payment");
        }
    }

    public enum PaymentStatus
    {
        Pending = 0,
        Completed = 1,
        Failed = 2,
        Cancelled = 3,
        Refunded = 4,
        PartiallyRefunded = 5,
        GatewayError = 6,
        Processing = 7
    }
}