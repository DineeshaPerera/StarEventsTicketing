using System;
using System.Collections.Generic;

namespace StarEventsTicketing.Models.Reports
{
    public class BookingResult
    {
        private bool _success;
        private string _message;
        private Entities.Booking _booking;
        private decimal _finalAmount;

        public bool Success
        {
            get => _success;
            private set => _success = value;
        }

        public string Message
        {
            get => _message;
            private set => _message = string.IsNullOrWhiteSpace(value) ? "Unknown result" : value;
        }

        public Entities.Booking Booking
        {
            get => _booking;
            private set => _booking = value;
        }

        public string BookingReference => Booking?.BookingReference;
        public int? BookingId => Booking?.Id;

        public decimal FinalAmount
        {
            get => _finalAmount;
            private set => _finalAmount = value >= 0 ? value : 0;
        }

        public decimal DiscountApplied { get; private set; }
        public int LoyaltyPointsEarned { get; private set; }
        public int LoyaltyPointsRedeemed { get; private set; }

        public DateTime ResultTime { get; private set; } = DateTime.Now;
        public string PaymentReference { get; private set; }
        public Entities.BookingStatus BookingStatus => Booking?.Status ?? Entities.BookingStatus.Pending;

        public List<string> Warnings { get; private set; } = new List<string>();
        public List<string> Notifications { get; private set; } = new List<string>();
        public Dictionary<string, object> AdditionalData { get; private set; } = new Dictionary<string, object>();

        public string ErrorCode { get; private set; }
        public Exception Exception { get; private set; }

        private BookingResult() { }

        public static BookingResult SuccessResult(Entities.Booking booking, string message = "Booking created successfully")
        {
            return new BookingResult
            {
                Success = true,
                Message = message,
                Booking = booking ?? throw new ArgumentNullException(nameof(booking)),
                FinalAmount = booking.FinalAmount,
                DiscountApplied = booking.DiscountAmount
            };
        }

        public static BookingResult SuccessResult(Entities.Booking booking, decimal finalAmount, decimal discountApplied,
            string message = "Booking created successfully")
        {
            return new BookingResult
            {
                Success = true,
                Message = message,
                Booking = booking ?? throw new ArgumentNullException(nameof(booking)),
                FinalAmount = finalAmount,
                DiscountApplied = discountApplied
            };
        }

        public static BookingResult Failure(string message, string errorCode = null, Exception exception = null)
        {
            return new BookingResult
            {
                Success = false,
                Message = message,
                ErrorCode = errorCode,
                Exception = exception
            };
        }

        public BookingResult WithLoyaltyPointsEarned(int points)
        {
            if (points < 0)
                throw new ArgumentException("Loyalty points earned cannot be negative");

            LoyaltyPointsEarned = points;
            return this;
        }

        public BookingResult WithLoyaltyPointsRedeemed(int points)
        {
            if (points < 0)
                throw new ArgumentException("Loyalty points redeemed cannot be negative");

            LoyaltyPointsRedeemed = points;
            return this;
        }

        public BookingResult WithPaymentReference(string paymentReference)
        {
            PaymentReference = paymentReference;
            return this;
        }

        public BookingResult WithWarning(string warning)
        {
            if (!string.IsNullOrWhiteSpace(warning))
                Warnings.Add(warning);

            return this;
        }

        public BookingResult WithNotification(string notification)
        {
            if (!string.IsNullOrWhiteSpace(notification))
                Notifications.Add(notification);

            return this;
        }

        public BookingResult WithAdditionalData(string key, object value)
        {
            if (!string.IsNullOrWhiteSpace(key))
                AdditionalData[key] = value;

            return this;
        }

        public bool HasWarnings => Warnings.Count > 0;
        public bool HasNotifications => Notifications.Count > 0;
        public bool RequiresPayment => Success && BookingStatus == Entities.BookingStatus.Pending;
        public bool IsConfirmed => Success && BookingStatus == Entities.BookingStatus.Confirmed;

        public string GetSummary()
        {
            if (Success)
            {
                return $"Booking {BookingReference} created successfully. Amount: {FinalAmount:C2}";
            }
            else
            {
                return $"Booking failed: {Message}";
            }
        }

        public void ValidateResult()
        {
            if (Success && Booking == null)
                throw new InvalidOperationException("Successful booking result must have a booking");

            if (Success && FinalAmount < 0)
                throw new InvalidOperationException("Final amount cannot be negative for successful booking");
        }
    }
}