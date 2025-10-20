using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StarEventsTicketing.Services;
using System.Security.Claims;

namespace StarEventsTicketing.Controllers
{
    [Authorize]
    public class PaymentsController : Controller
    {
        private readonly IPaymentService _paymentService;
        private readonly ILogger<PaymentsController> _logger;

        public PaymentsController(IPaymentService paymentService, ILogger<PaymentsController> logger)
        {
            _paymentService = paymentService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> History()
        {
            try
            {
                var userId = GetCurrentUserId();
                var payments = await _paymentService.GetPaymentsByUserAsync(userId);
                return View(payments);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading payment history for user {UserId}", GetCurrentUserId());
                TempData["Error"] = "An error occurred while loading your payment history.";
                return View(new List<Models.Entities.Payment>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(string reference)
        {
            try
            {
                var payment = await _paymentService.VerifyPaymentStatusAsync(reference);
                if (!payment.Success)
                {
                    TempData["Error"] = payment.Message;
                    return RedirectToAction("History");
                }

                return View(payment);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading payment details for {Reference}", reference);
                TempData["Error"] = "An error occurred while loading payment details.";
                return RedirectToAction("History");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestRefund(string transactionId, decimal amount, string reason)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(reason))
                {
                    TempData["Error"] = "Please provide a reason for the refund.";
                    return RedirectToAction("History");
                }

                var result = await _paymentService.ProcessRefundAsync(transactionId, amount, reason);

                if (result.Success)
                {
                    TempData["Success"] = "Refund request submitted successfully!";
                }
                else
                {
                    TempData["Error"] = result.Message;
                }

                return RedirectToAction("History");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error requesting refund for transaction {TransactionId}", transactionId);
                TempData["Error"] = "An error occurred while processing your refund request.";
                return RedirectToAction("History");
            }
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Webhook()
        {
            try
            {
                var form = await Request.ReadFormAsync();
                var transactionId = form["transaction_id"];
                var status = form["status"];

                if (!string.IsNullOrEmpty(transactionId))
                {
                    await _paymentService.VerifyPaymentAsync(transactionId);
                }

                return Ok("Webhook processed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing payment webhook");
                return StatusCode(500, "Webhook processing failed");
            }
        }

        private int GetCurrentUserId()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
        }
    }
}