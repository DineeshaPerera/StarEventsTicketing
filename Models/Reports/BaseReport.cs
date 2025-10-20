using System;
using System.Collections.Generic;

namespace StarEventsTicketing.Models.Reports
{
    public abstract class BaseReport
    {
        public string ReportId { get; protected set; } = Guid.NewGuid().ToString();
        public string ReportTitle { get; set; } = "Report";
        public ReportType ReportType { get; protected set; }
        public DateTime GeneratedDate { get; protected set; } = DateTime.Now;
        public string GeneratedBy { get; set; } = "System";
        public ReportStatus Status { get; set; } = ReportStatus.Completed;
        public abstract string GetReportSummary();
        public abstract bool ValidateData();

        public virtual string GetReportHeader()
        {
            return $"{ReportTitle} - Generated on {GeneratedDate:yyyy-MM-dd HH:mm:ss} by {GeneratedBy}";
        }

        public virtual Dictionary<string, object> GetReportMetadata()
        {
            return new Dictionary<string, object>
            {
                ["ReportId"] = ReportId,
                ["ReportType"] = ReportType.ToString(),
                ["GeneratedDate"] = GeneratedDate,
                ["GeneratedBy"] = GeneratedBy,
                ["Status"] = Status.ToString()
            };
        }

        public virtual bool IsValidReport()
        {
            return !string.IsNullOrEmpty(ReportTitle) &&
                   GeneratedDate <= DateTime.Now &&
                   Status != ReportStatus.Failed;
        }

        public virtual string GetFormattedDate(DateTime date)
        {
            return date.ToString("yyyy-MM-dd HH:mm:ss");
        }

        public virtual string FormatCurrency(decimal amount)
        {
            return amount.ToString("C2");
        }

        public virtual string FormatPercentage(decimal percentage)
        {
            return $"{percentage:F2}%";
        }
    }

    public enum ReportType
    {
        Sales = 0,
        Financial = 1,
        Attendance = 2,
        Customer = 3,
        Event = 4,
        Comprehensive = 5,
        System = 6
    }

    public enum ReportStatus
    {
        Processing = 0,
        Completed = 1,
        Failed = 2,
        Partial = 3
    }
}