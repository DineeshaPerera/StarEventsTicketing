using System;
using System.Collections.Generic;

namespace StarEventsTicketing.Models.Reports
{
    public abstract class BasePaymentResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public DateTime ResponseTime { get; set; } = DateTime.Now;
        public string RequestId { get; set; }
        public string ErrorCode { get; set; }
        public string ErrorMessage { get; set; }
        public Exception Exception { get; set; }
        public List<string> ErrorDetails { get; set; } = new List<string>();
        public Dictionary<string, object> AdditionalData { get; set; } = new Dictionary<string, object>();
        public abstract string GetResultSummary();

        public virtual string GetResponseHeader()
        {
            return $"[{ResponseTime:yyyy-MM-dd HH:mm:ss}] {GetType().Name} - Success: {Success}";
        }

        public virtual Dictionary<string, object> GetResponseMetadata()
        {
            return new Dictionary<string, object>
            {
                ["Success"] = Success,
                ["Message"] = Message,
                ["ResponseTime"] = ResponseTime,
                ["RequestId"] = RequestId,
                ["ErrorCode"] = ErrorCode,
                ["HasException"] = Exception != null
            };
        }

        public virtual bool IsValidResponse()
        {
            return !string.IsNullOrEmpty(Message) && ResponseTime <= DateTime.Now;
        }

        public virtual bool HasErrors()
        {
            return !Success || !string.IsNullOrEmpty(ErrorCode) || Exception != null;
        }

        public virtual void AddErrorDetail(string detail)
        {
            if (!string.IsNullOrWhiteSpace(detail))
                ErrorDetails.Add(detail);
        }

        public virtual void AddAdditionalData(string key, object value)
        {
            if (!string.IsNullOrWhiteSpace(key))
                AdditionalData[key] = value;
        }

        public virtual string GetErrorSummary()
        {
            if (!HasErrors())
                return "No errors";

            var errors = new List<string>();

            if (!string.IsNullOrEmpty(ErrorCode))
                errors.Add($"Code: {ErrorCode}");

            if (!string.IsNullOrEmpty(ErrorMessage))
                errors.Add($"Message: {ErrorMessage}");

            if (Exception != null)
                errors.Add($"Exception: {Exception.Message}");

            errors.AddRange(ErrorDetails);

            return string.Join(" | ", errors);
        }

        public static T CreateSuccessResult<T>(string message = "Operation completed successfully") where T : BasePaymentResult, new()
        {
            return new T
            {
                Success = true,
                Message = message,
                ResponseTime = DateTime.Now
            };
        }

        public static T CreateFailureResult<T>(string message, string errorCode = null, Exception exception = null) where T : BasePaymentResult, new()
        {
            return new T
            {
                Success = false,
                Message = message,
                ErrorCode = errorCode,
                Exception = exception,
                ResponseTime = DateTime.Now
            };
        }
    }
}