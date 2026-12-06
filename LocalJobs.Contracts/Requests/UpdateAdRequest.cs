namespace LocalJobs.Contracts.Requests;

public record UpdateAdRequest(
    string Title,
    string Description,
    int AdCategoryId,
    int CityId,
    decimal? Price,
    bool IsActive,
    string? Area = null,
    string[]? ImageUrls = null,
    string ContactPersonName = "",
    string ContactMobileNumber = "",
    bool AllowPhoneCall = false,
    bool AllowWhatsApp = false);
