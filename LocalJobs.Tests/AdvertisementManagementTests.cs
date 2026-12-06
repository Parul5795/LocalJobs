using LocalJobs.Application.Services;
using LocalJobs.Contracts.Requests;
using LocalJobs.Domain.Entities;
using LocalJobs.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace LocalJobs.Tests;

public class AdvertisementManagementTests
{
    [Fact]
    public async Task MyAdsIncludesActiveAndInactiveOwnedAdsOnly()
    {
        await using var db = CreateDatabase();
        var users = await SeedAsync(db);
        await AddAdAsync(db, users.OwnerId, users.AdCategoryId, users.CityId, "Active", true);
        await AddAdAsync(db, users.OwnerId, users.AdCategoryId, users.CityId, "Inactive", false);
        await AddAdAsync(db, users.OtherUserId, users.AdCategoryId, users.CityId, "Other owner", true);

        var result = await new AdService(db).GetMyAdsAsync(users.OwnerId, 1, 20);

        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.Contains(result.Items, ad => ad.Title == "Active" && ad.IsActive);
        Assert.Contains(result.Items, ad => ad.Title == "Inactive" && !ad.IsActive);
        Assert.DoesNotContain(result.Items, ad => ad.Title == "Other owner");
    }

    [Fact]
    public async Task OnlyOwnerCanEditAdAndEditPreservesOwnershipAndCreatedAt()
    {
        await using var db = CreateDatabase();
        var users = await SeedAsync(db);
        var ad = await AddAdAsync(db, users.OwnerId, users.AdCategoryId, users.CityId, "Original", true);
        var service = new AdService(db);
        var request = UpdateRequest(ad, users.AdCategoryId, users.CityId, title: "Changed");

        var unauthorizedUpdate = await service.UpdateAdAsync(ad.Id, request, users.OtherUserId);

        Assert.Null(unauthorizedUpdate);
        Assert.Equal("Original", (await db.Ads.SingleAsync(item => item.Id == ad.Id)).Title);

        var updated = await service.UpdateAdAsync(ad.Id, request, users.OwnerId);

        Assert.NotNull(updated);
        Assert.Equal("Changed", updated.Title);
        Assert.Equal(users.OwnerId, updated.UserId);
        Assert.Equal(ad.CreatedAt, updated.CreatedAt);
    }

    [Fact]
    public async Task OwnerCanDeactivateAdAndItDisappearsFromPublicResults()
    {
        await using var db = CreateDatabase();
        var users = await SeedAsync(db);
        var ad = await AddAdAsync(db, users.OwnerId, users.AdCategoryId, users.CityId, "For sale", true);
        var service = new AdService(db);

        Assert.False(await service.DeactivateAdAsync(ad.Id, users.OtherUserId));
        Assert.True(await service.DeactivateAdAsync(ad.Id, users.OwnerId));

        var publicAds = await service.GetAdsAsync(1, 20);
        var searchResults = await service.SearchAdsAsync(null, null, null, "For sale", 1, 20);
        var ownerAds = await service.GetMyAdsAsync(users.OwnerId, 1, 20);
        Assert.Empty(publicAds.Items);
        Assert.Empty(searchResults.Items);
        Assert.False(Assert.Single(ownerAds.Items).IsActive);
    }

    [Fact]
    public async Task OwnerCanReactivateAdThroughUpdateAndItReturnsToPublicResults()
    {
        await using var db = CreateDatabase();
        var users = await SeedAsync(db);
        var ad = await AddAdAsync(db, users.OwnerId, users.AdCategoryId, users.CityId, "For sale", false);
        var service = new AdService(db);

        var updated = await service.UpdateAdAsync(
            ad.Id,
            UpdateRequest(ad, users.AdCategoryId, users.CityId, isActive: true),
            users.OwnerId);

        Assert.NotNull(updated);
        Assert.True(updated.IsActive);
        Assert.Single((await service.GetAdsAsync(1, 20)).Items);
        Assert.Single((await service.SearchAdsAsync(null, null, null, "For sale", 1, 20)).Items);
    }

    private static ApplicationDbContext CreateDatabase()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private static async Task<(Guid OwnerId, Guid OtherUserId, int AdCategoryId, int CityId)> SeedAsync(ApplicationDbContext db)
    {
        var owner = NewUser("Ad owner");
        var otherUser = NewUser("Other owner");
        var adCategory = new AdCategory { Name = "Products for Sale" };
        var city = new City { Name = "Pune", State = "Maharashtra" };
        db.Users.AddRange(owner, otherUser);
        db.AdCategories.Add(adCategory);
        db.Cities.Add(city);
        await db.SaveChangesAsync();
        return (owner.Id, otherUser.Id, adCategory.Id, city.Id);
    }

    private static User NewUser(string name) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Email = $"{Guid.NewGuid():N}@example.test",
        Phone = "9000000000",
        PasswordHash = "hash"
    };

    private static async Task<Ad> AddAdAsync(
        ApplicationDbContext db,
        Guid ownerId,
        int categoryId,
        int cityId,
        string title,
        bool isActive)
    {
        var ad = new Ad
        {
            Id = Guid.NewGuid(),
            UserId = ownerId,
            AdCategoryId = categoryId,
            CityId = cityId,
            Title = title,
            Description = "Advertisement details",
            ContactPersonName = "Contact person",
            ContactMobileNumber = "9876543210",
            AllowPhoneCall = true,
            IsActive = isActive
        };
        db.Ads.Add(ad);
        await db.SaveChangesAsync();
        return ad;
    }

    private static UpdateAdRequest UpdateRequest(
        Ad ad,
        int categoryId,
        int cityId,
        string? title = null,
        bool? isActive = null) => new(
        title ?? ad.Title,
        ad.Description,
        categoryId,
        cityId,
        ad.Price,
        isActive ?? ad.IsActive,
        ad.Area,
        ad.ImageUrls,
        ad.ContactPersonName,
        ad.ContactMobileNumber,
        ad.AllowPhoneCall,
        ad.AllowWhatsApp);
}
