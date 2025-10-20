using StarEventsTicketing.Models.Entities;
using StarEventsTicketing.Models.Reports;
using StarEventsTicketing.Models.ViewModels;
using StarEventsTicketing.Repositories;
using System.ComponentModel.DataAnnotations;

namespace StarEventsTicketing.Services
{
    public class PaymentService : IPaymentService
    {
        private readonly IPaymentRepository _paymentRepository;
        private readonly IBookingRepository _bookingRepository;
        private readonly IPaymentGateway _paymentGateway;
        private readonly ILogger<PaymentService> _logger;

        public PaymentService(
            IPaymentRepository paymentRepository,
            IBookingRepository bookingRepository,
            IPaymentGateway paymentGateway,
            ILogger<PaymentService> logger)
        {
            _paymentRepository = paymentRepository;
            _bookingRepository = bookingRepository;
            _paymentGateway = paymentGateway;
            _logger = logger;
        }

        public async Task<PaymentResult> ProcessPaymentAsync(PaymentRequest request)
        {
            try
            {
                var validationResult = request.Validate();
                if (validationResult != ValidationResult.Success)
                {
                    return PaymentResult.Failure(validationResult.ErrorMessage, "VALIDATION_ERROR");
                }

                var booking = await _bookingRepository.GetByReferenceAsync(request.BookingReference);
                if (booking == null)
                {
                    return PaymentResult.Failure("Booking not found", "BOOKING_NOT_FOUND");
                }

                if (booking.Status != BookingStatus.Pending)
                {
                    return PaymentResult.Failure("Booking is not in pending state", "INVALID_BOOKING_STATUS");
                }

                if (booking.FinalAmount != request.Amount)
                {
                    return PaymentResult.Failure(
                        $"Payment amount {request.Amount} does not match booking amount {booking.FinalAmount}",
                        "AMOUNT_MISMATCH");
                }

                var gatewayResult = await _paymentGateway.ProcessPaymentAsync(request);

                var payment = new Payment
                {
                    BookingId = booking.Id,
                    Amount = request.Amount,
                    Currency = request.Currency,
                    PaymentMethod = request.PaymentMethod,
                    CustomerEmail = request.CustomerEmail,
                    CreatedDate = DateTime.Now
                };

                if (gatewayResult.Success)
                {
                    payment.MarkAsCompleted(gatewayResult.TransactionId, gatewayResult.GatewayResponseMessage);

                    booking.Status = BookingStatus.Confirmed;
                    booking.PaymentReference = payment.PaymentReference;
                    booking.ModifiedDate = DateTime.Now;
                }
                else
                {
                    payment.MarkAsFailed(gatewayResult.ErrorMessage);
                }

                await _paymentRepository.AddAsync(payment);
                await _paymentRepository.SaveChangesAsync();

                var result = gatewayResult.Success ?
                    PaymentResult.SuccessResult(
                        gatewayResult.TransactionId,
                        payment.PaymentReference,
                        request.Amount,
                        request.Currency,
                        _paymentGateway.GatewayName
                    ) :
                    PaymentResult.Failure(gatewayResult.ErrorMessage, gatewayResult.ErrorCode);

                return result
                    .WithCustomerInfo(request.CustomerEmail, request.CustomerPhone)
                    .WithAdditionalData("BookingReference", request.BookingReference)
                    .WithAdditionalData("EventTitle", booking.Event?.Title);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing payment for booking {BookingReference}", request.BookingReference);
                return PaymentResult.Failure("An error occurred while processing payment", "SYSTEM_ERROR", ex);
            }
        }

        public async Task<PaymentResult> VerifyPaymentAsync(string transactionId)
        {
            try
            {
                var payment = await _paymentRepository.GetByGatewayTransactionIdAsync(transactionId);
                if (payment == null)
                {
                    return PaymentResult.Failure("Payment not found", "PAYMENT_NOT_FOUND");
                }

                var verificationResult = await _paymentGateway.VerifyPaymentAsync(transactionId);

                if (verificationResult.Success && payment.PaymentStatus != Models.Entities.PaymentStatus.Completed)
                {
                    payment.MarkAsCompleted(verificationResult.TransactionId, verificationResult.GatewayResponseMessage);

                    var booking = await _bookingRepository.GetByIdAsync(payment.BookingId);
                    if (booking != null)
                    {
                        booking.Status = BookingStatus.Confirmed;
                        booking.PaymentReference = payment.PaymentReference;
                        booking.ModifiedDate = DateTime.Now;
                    }

                    await _paymentRepository.SaveChangesAsync();
                }

                return verificationResult.Success ?
                    PaymentResult.SuccessResult(
                        transactionId,
                        payment.PaymentReference,
                        payment.Amount,
                        payment.Currency,
                        _paymentGateway.GatewayName
                    ) :
                    PaymentResult.Failure(verificationResult.TransactionId, "VERIFICATION_FAILED");

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying payment {TransactionId}", transactionId);
                return PaymentResult.Failure("Error verifying payment", "VERIFICATION_ERROR", ex);
            }
        }

        public async Task<RefundResult> ProcessRefundAsync(string originalTransactionId, decimal amount, string reason)
        {
            try
            {
                var payment = await _paymentRepository.GetByGatewayTransactionIdAsync(originalTransactionId);
                if (payment == null)
                {
                    return new RefundResult
                    {
                        Success = false,
                        Message = "Original payment not found",
                        Status = RefundStatus.Failed
                    };
                }

                if (!payment.CanBeRefunded())
                {
                    return new RefundResult
                    {
                        Success = false,
                        Message = "Payment cannot be refunded",
                        Status = RefundStatus.Failed
                    };
                }

                if (amount > payment.Amount)
                {
                    return new RefundResult
                    {
                        Success = false,
                        Message = "Refund amount cannot exceed original payment amount",
                        Status = RefundStatus.Failed
                    };
                }

                var refundResult = await _paymentGateway.ProcessRefundAsync(originalTransactionId, amount, reason);

                if (refundResult.Success)
                {
                    payment.PaymentStatus = amount == payment.Amount ?
                        Models.Entities.PaymentStatus.Refunded : Models.Entities.PaymentStatus.PartiallyRefunded;
                    payment.ModifiedDate = DateTime.Now;

                    await _paymentRepository.SaveChangesAsync();

                    return RefundResult.SuccessResult(
                        originalTransactionId,
                        refundResult.RefundTransactionId,
                        amount,
                        payment.Amount
                    );
                }
                else
                {
                    return new RefundResult
                    {
                        Success = false,
                        Message = refundResult.Message,
                        Status = RefundStatus.Failed
                    };
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing refund for transaction {TransactionId}", originalTransactionId);
                return new RefundResult
                {
                    Success = false,
                    Message = "Error processing refund",
                    Status = RefundStatus.Failed
                };
            }
        }

        public async Task<PaymentVerificationResult> VerifyPaymentStatusAsync(string bookingReference)
        {
            try
            {
                var booking = await _bookingRepository.GetByReferenceAsync(bookingReference);
                if (booking == null)
                {
                    return new PaymentVerificationResult
                    {
                        Success = false,
                        Message = "Booking not found"
                    };
                }

                var payments = await _paymentRepository.GetPaymentsByBookingAsync(booking.Id);
                var latestPayment = payments.OrderByDescending(p => p.CreatedDate).FirstOrDefault();

                if (latestPayment == null)
                {
                    return new PaymentVerificationResult
                    {
                        Success = false,
                        Message = "No payment found for this booking"
                    };
                }

                return new PaymentVerificationResult
                {
                    Success = true,
                    TransactionId = latestPayment.GatewayTransactionId,
                    PaymentDate = latestPayment.PaidDate,
                    GatewayName = "Database",
                    Message = $"Payment status: {latestPayment.PaymentStatus}"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error verifying payment status for booking {BookingReference}", bookingReference);
                return new PaymentVerificationResult
                {
                    Success = false,
                    Message = "Error verifying payment status"
                };
            }
        }

        public async Task<IEnumerable<Payment>> GetPaymentsByUserAsync(int userId)
        {
            var bookings = await _bookingRepository.GetBookingsByUserAsync(userId);
            var paymentTasks = bookings.Select(async b =>
                await _paymentRepository.GetPaymentsByBookingAsync(b.Id));

            var paymentLists = await Task.WhenAll(paymentTasks);
            return paymentLists.SelectMany(p => p).OrderByDescending(p => p.CreatedDate);
        }
    }
}