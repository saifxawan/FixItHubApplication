namespace FixItHub.Contracts.Reports;

public record ReportOverviewResponse(
    int TotalRequests,
    int SubmittedCount,
    int AssignedCount,
    int InProgressCount,
    int CompletedCount,
    int CancelledCount,
    int TotalMinutesRecorded
);

public record CategoryReportItem(
    int CategoryId,
    string CategoryName,
    int TotalRequests,
    int CompletedRequests
);

public record TechnicianReportItem(
    int TechnicianProfileId,
    string DisplayName,
    int CompletedRequests,
    int TotalMinutesRecorded
);
