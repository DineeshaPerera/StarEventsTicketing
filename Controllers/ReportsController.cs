using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StarEventsTicketing.Services;

namespace StarEventsTicketing.Controllers
{
    [Authorize(Roles = "Organizer,Admin")]
    public class ReportsController : Controller
    {
        private readonly IReportService _reportService;
        private readonly ILogger<ReportsController> _logger;

        public ReportsController(IReportService reportService, ILogger<ReportsController> logger)
        {
            _reportService = reportService;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Sales()
        {
            var model = new SalesReportRequest
            {
                StartDate = DateTime.Now.AddDays(-30),
                EndDate = DateTime.Now
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sales(SalesReportRequest request)
        {
            if (!ModelState.IsValid)
            {
                return View(request);
            }

            try
            {
                var report = await _reportService.GenerateSalesReportAsync(request.StartDate, request.EndDate);
                return View("SalesReport", report);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating sales report for period {StartDate} to {EndDate}",
                    request.StartDate, request.EndDate);
                TempData["Error"] = "An error occurred while generating the sales report.";
                return View(request);
            }
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> System()
        {
            try
            {
                var report = await _reportService.GenerateSystemReportAsync();
                return View(report);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating system report");
                TempData["Error"] = "An error occurred while generating the system report.";
                return View();
            }
        }

        [HttpGet]
        public async Task<IActionResult> Event(int eventId)
        {
            try
            {
                var report = await _reportService.GenerateEventReportAsync(eventId);
                return View(report);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating @event report for {EventId}", eventId);
                TempData["Error"] = "An error occurred while generating the @event report.";
                return RedirectToAction("Details", "Events", new { id = eventId });
            }
        }

        public class SalesReportRequest
        {
            public DateTime StartDate { get; set; }
            public DateTime EndDate { get; set; }
            public string ReportType { get; set; } = "Sales";
        }
    }
}