using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketing.Models.ViewModels
{
    public class PaymentRequest
    {
        [Required]
        [Display(Name = "Booking Reference")]
        public string BookingReference { get; set; }

        [Required]
        [Range(0.01, 1000000, ErrorMessage = "Amount must be between 0.01 and 1,000,000.")]
        public decimal Amount { get; set; }

        [Required]
        [Display(Name = "Currency")]
        public string Currency { get; set; } = "LKR";

        [Required]
        [EmailAddress]
        [Display(Name = "Customer Email")]
        public string CustomerEmail { get; set; }

        [Display(Name = "Customer Phone")]
        public string CustomerPhone { get; set; }

        [Display(Name = "Customer Name")]
        public string CustomerName { get; set; }

        [Required]
        [Display(Name = "Payment Method")]
        public string PaymentMethod { get; set; } = "CreditCard";

        [Display(Name = "Card Number")]
        [CreditCard(ErrorMessage = "Invalid credit card number.")]
        public string CardNumber { get; set; }

        [Display(Name = "Card Holder Name")]
        public string CardHolderName { get; set; }

        [Display(Name = "Expiry Month")]
        [Range(1, 12, ErrorMessage = "Invalid expiry month.")]
        public int? ExpiryMonth { get; set; }

        [Display(Name = "Expiry Year")]
        [Range(2024, 2030, ErrorMessage = "Invalid expiry year.")]
        public int? ExpiryYear { get; set; }

        [Display(Name = "CVV")]
        [RegularExpression(@"^\d{3,4}$", ErrorMessage = "Invalid CVV.")]
        public string CVV { get; set; }

        [Display(Name = "Bank Name")]
        public string BankName { get; set; }

        [Display(Name = "Account Number")]
        public string AccountNumber { get; set; }

        [Display(Name = "Wallet Type")]
        public string WalletType { get; set; }

        [Display(Name = "Wallet Token")]
        public string WalletToken { get; set; }

        [Display(Name = "Save Payment Method")]
        public bool SavePaymentMethod { get; set; }

        [Display(Name = "Billing Address")]
        public string BillingAddress { get; set; }

        public string IpAddress { get; set; }
        public string UserAgent { get; set; }
        public string ReturnUrl { get; set; }
        public string CancelUrl { get; set; }

        public ValidationResult Validate()
        {
            if (string.IsNullOrWhiteSpace(BookingReference))
                return new ValidationResult("Booking reference is required.");

            if (Amount <= 0)
                return new ValidationResult("Amount must be positive.");

            if (string.IsNullOrWhiteSpace(CustomerEmail))
                return new ValidationResult("Customer email is required.");

            var paymentMethodValidation = ValidatePaymentMethod();
            if (!paymentMethodValidation.IsValid)
                return new ValidationResult(paymentMethodValidation.ErrorMessage);

            return ValidationResult.Success;
        }

        private PaymentMethodValidationResult ValidatePaymentMethod()
        {
            return PaymentMethod?.ToLower() switch
            {
                "creditcard" => ValidateCreditCard(),
                "banktransfer" => ValidateBankTransfer(),
                "digitalwallet" => ValidateDigitalWallet(),
                _ => PaymentMethodValidationResult.Failure($"Unsupported payment method: {PaymentMethod}")
            };
        }

        private PaymentMethodValidationResult ValidateCreditCard()
        {
            if (string.IsNullOrWhiteSpace(CardNumber))
                return PaymentMethodValidationResult.Failure("Card number is required for credit card payments.");

            if (string.IsNullOrWhiteSpace(CardHolderName))
                return PaymentMethodValidationResult.Failure("Card holder name is required.");

            if (!ExpiryMonth.HasValue || !ExpiryYear.HasValue)
                return PaymentMethodValidationResult.Failure("Card expiry date is required.");

            if (string.IsNullOrWhiteSpace(CVV))
                return PaymentMethodValidationResult.Failure("CVV is required.");

            var expiryDate = new DateTime(ExpiryYear.Value, ExpiryMonth.Value, 1).AddMonths(1).AddDays(-1);
            if (expiryDate < DateTime.Now)
                return PaymentMethodValidationResult.Failure("Card has expired.");

            return PaymentMethodValidationResult.Success();
        }

        private PaymentMethodValidationResult ValidateBankTransfer()
        {
            if (string.IsNullOrWhiteSpace(BankName))
                return PaymentMethodValidationResult.Failure("Bank name is required for bank transfers.");

            if (string.IsNullOrWhiteSpace(AccountNumber))
                return PaymentMethodValidationResult.Failure("Account number is required.");

            return PaymentMethodValidationResult.Success();
        }

        private PaymentMethodValidationResult ValidateDigitalWallet()
        {
            if (string.IsNullOrWhiteSpace(WalletType))
                return PaymentMethodValidationResult.Failure("Wallet type is required for digital wallet payments.");

            if (string.IsNullOrWhiteSpace(WalletToken))
                return PaymentMethodValidationResult.Failure("Wallet token is required.");

            return PaymentMethodValidationResult.Success();
        }

        public string GetMaskedCardNumber()
        {
            if (string.IsNullOrWhiteSpace(CardNumber) || CardNumber.Length < 4)
                return "****";

            return $"****-****-****-{CardNumber.Substring(CardNumber.Length - 4)}";
        }
    }

    public class PaymentConfirmationViewModel
    {
        public string TransactionId { get; set; }
        public string PaymentReference { get; set; }
        public string BookingReference { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; }
        public string PaymentMethod { get; set; }
        public DateTime PaymentDate { get; set; }
        public string Status { get; set; }
        public string CustomerEmail { get; set; }
        public string EventTitle { get; set; }
        public DateTime EventDate { get; set; }
        public string GatewayResponse { get; set; }
    }

    public class PaymentHistoryViewModel
    {
        public IEnumerable<Entities.Payment> Payments { get; set; } = new List<Entities.Payment>();
        public string FilterStatus { get; set; } = "All";
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string SearchTerm { get; set; }
    }

    public class RefundRequestViewModel
    {
        [Required]
        public string TransactionId { get; set; }

        [Required]
        [Range(0.01, 1000000, ErrorMessage = "Amount must be between 0.01 and 1,000,000.")]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(500, ErrorMessage = "Reason cannot be longer than 500 characters.")]
        public string Reason { get; set; }

        [Display(Name = "Full Refund")]
        public bool FullRefund { get; set; } = true;

        public decimal OriginalAmount { get; set; }
        public DateTime PaymentDate { get; set; }
        public string CustomerEmail { get; set; }
        public string EventTitle { get; set; }
    }

    public class PaymentMethodValidationResult
    {
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; }

        public static PaymentMethodValidationResult Success() => new() { IsValid = true };
        public static PaymentMethodValidationResult Failure(string message) => new() { IsValid = false, ErrorMessage = message };
    }
}