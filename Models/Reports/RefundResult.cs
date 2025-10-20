using System;
using System.Collections.Generic;

namespace StarEventsTicketing.Models.Reports
{
    public class RefundResult : BasePaymentResult
    {
        private decimal _refundAmount;
        private decimal _originalAmount;

        public string OriginalTransactionId { get; set; }
        public string RefundTransactionId { get; set; }
        public string RefundReference { get; set; }

        public decimal RefundAmount
        {
            get => _refundAmount;
            set => _refundAmount = value >= 0 ? value : 0;
        }

        public decimal OriginalAmount
        {
            get => _originalAmount;
            set => _originalAmount = value >= 0 ? value : 0;
        }

        public string Currency { get; set; } = "LKR";

        public RefundStatus Status { get; set; }
        public DateTime? RefundDate { get; set; }
        public DateTime? SettlementDate { get; set; }
        public string GatewayName { get; set; }
        public string GatewayResponseCode { get; set; }
        public string GatewayResponseMessage { get; set; }
        public string Reason { get; set; }
        public string InitiatedBy { get; set; }
        public string CustomerEmail { get; set; }

        public bool IsPartialRefund => RefundAmount < OriginalAmount;
        public decimal RemainingBalance => OriginalAmount - RefundAmount;
        public decimal RefundPercentage => OriginalAmount > 0 ? (decimal)(RefundAmount / OriginalAmount) * 100 : 0;
        public List<string> RefundSteps { get; set; } = new List<string>();
        public Dictionary<string, string> GatewayMetadata { get; set; } = new Dictionary<string, string>();

        public RefundResult()
        {
            ResponseTime = DateTime.Now;
        }

        public RefundResult(string originalTransactionId, decimal refundAmount, decimal originalAmount) : this()
        {
            OriginalTransactionId = originalTransactionId;
            RefundAmount = refundAmount;
            OriginalAmount = originalAmount;
        }

        public bool IsCompleted => Status == RefundStatus.Completed;
        public bool IsPending => Status == RefundStatus.Pending;
        public bool IsFailed => Status == RefundStatus.Failed;
        public bool IsPartial => Status == RefundStatus.Partial;

        public decimal GetRemainingAmount()
        {
            return OriginalAmount - RefundAmount;
        }

        public bool CanProcessAdditionalRefund(decimal additionalAmount)
        {
            return IsPartial && additionalAmount > 0 && additionalAmount <= RemainingBalance;
        }

        public void MarkAsCompleted(string refundTransactionId, DateTime? settlementDate = null)
        {
            Status = RefundStatus.Completed;
            RefundTransactionId = refundTransactionId;
            RefundDate = DateTime.Now;
            SettlementDate = settlementDate;
            Success = true;
            Message = "Refund processed successfully";
        }

        public void MarkAsFailed(string reason)
        {
            Status = RefundStatus.Failed;
            Success = false;
            Message = $"Refund failed: {reason}";
            ResponseTime = DateTime.Now;
        }

        public void MarkAsPending()
        {
            Status = RefundStatus.Pending;
            Success = false;
            Message = "Refund is pending processing";
            ResponseTime = DateTime.Now;
        }

        public void AddRefundStep(string step, bool success = true, string details = null)
        {
            var stepInfo = $"[{DateTime.Now:HH:mm:ss}] {step}: {(success ? "SUCCESS" : "FAILED")}";
            if (!string.IsNullOrEmpty(details))
                stepInfo += $" - {details}";

            RefundSteps.Add(stepInfo);
        }

        public bool ValidateAmounts()
        {
            if (RefundAmount > OriginalAmount)
            {
                AddErrorDetail($"Refund amount ({RefundAmount}) cannot exceed original amount ({OriginalAmount})");
                return false;
            }

            if (RefundAmount <= 0)
            {
                AddErrorDetail("Refund amount must be positive");
                return false;
            }

            return true;
        }

        public override string GetResultSummary()
        {
            if (Success)
            {
                var type = IsPartialRefund ? "Partial" : "Full";
                return $"{type} refund of {RefundAmount:C2} processed successfully. Reference: {RefundReference}";
            }
            else
            {
                return $"Refund failed: {Message}";
            }
        }

        public string GetDetailedSummary()
        {
                        return $@"
            Refund Processing Result
            Original Transaction: {OriginalTransactionId}
            Refund Transaction: {RefundTransactionId}
            Status: {Status}
            Amount: {RefundAmount:C2} of {OriginalAmount:C2} ({RefundPercentage:F1}%)
            Type: {(IsPartialRefund ? "Partial" : "Full")} Refund
            Reason: {Reason}
            Processed by: {InitiatedBy}
            Date: {RefundDate:yyyy-MM-dd HH:mm:ss}
            Steps: {RefundSteps.Count}
            ";
        }

        public static RefundResult SuccessResult(string originalTransactionId, string refundTransactionId,
            decimal refundAmount, decimal originalAmount)
        {
            return new RefundResult
            {
                Success = true,
                OriginalTransactionId = originalTransactionId,
                RefundTransactionId = refundTransactionId,
                RefundAmount = refundAmount,
                OriginalAmount = originalAmount,
                Status = RefundStatus.Completed,
                RefundDate = DateTime.Now,
                Message = "Refund processed successfully"
            };
        }

        public static RefundResult PartialRefundResult(string originalTransactionId, string refundTransactionId,
            decimal refundAmount, decimal originalAmount)
        {
            return new RefundResult
            {
                Success = true,
                OriginalTransactionId = originalTransactionId,
                RefundTransactionId = refundTransactionId,
                RefundAmount = refundAmount,
                OriginalAmount = originalAmount,
                Status = RefundStatus.Partial,
                RefundDate = DateTime.Now,
                Message = "Partial refund processed successfully"
            };
        }

        public static RefundResult FailureResult(string originalTransactionId, string message, string errorCode = null)
        {
            return new RefundResult
            {
                Success = false,
                OriginalTransactionId = originalTransactionId,
                Status = RefundStatus.Failed,
                Message = message,
                ErrorCode = errorCode,
                ResponseTime = DateTime.Now
            };
        }

        public Dictionary<string, object> ToRefundDictionary()
        {
            return new Dictionary<string, object>
            {
                ["OriginalTransactionId"] = OriginalTransactionId,
                ["RefundTransactionId"] = RefundTransactionId,
                ["RefundReference"] = RefundReference,
                ["RefundAmount"] = RefundAmount,
                ["OriginalAmount"] = OriginalAmount,
                ["Currency"] = Currency,
                ["Status"] = Status.ToString(),
                ["IsPartialRefund"] = IsPartialRefund,
                ["RefundPercentage"] = RefundPercentage,
                ["RemainingBalance"] = RemainingBalance,
                ["Reason"] = Reason,
                ["InitiatedBy"] = InitiatedBy,
                ["CustomerEmail"] = CustomerEmail,
                ["RefundDate"] = RefundDate,
                ["SettlementDate"] = SettlementDate,
                ["GatewayName"] = GatewayName,
                ["GatewayResponseCode"] = GatewayResponseCode,
                ["RefundSteps"] = RefundSteps,
                ["Success"] = Success,
                ["Message"] = Message
            };
        }
    }

    public enum RefundStatus
    {
        Pending = 0,
        Completed = 1,
        Failed = 2,
        Partial = 3,
        Cancelled = 4,
        Processing = 5
    }
}