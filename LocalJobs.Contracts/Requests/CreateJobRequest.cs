namespace LocalJobs.Contracts.Requests;

public record CreateJobRequest(
    string Title,
    string Description,
    decimal? Salary,
    int CategoryId,
    int CityId,
    string WorkType = "",
    string ExperienceRequirement = "",
    string PaymentPeriod = "Monthly",
    DateTime? StartDate = null,
    string? Area = null,
    string ContactPersonName = "",
    string ContactMobileNumber = "",
    bool AllowPhoneCall = false,
    bool AllowWhatsApp = false);
