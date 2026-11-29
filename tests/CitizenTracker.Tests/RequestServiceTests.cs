using CitizenTracker.Web.Data;
using CitizenTracker.Web.Models;
using CitizenTracker.Web.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CitizenTracker.Tests;

// xUnit creates a new instance of this class for EVERY test, so each test gets its own empty database.
// Dispose runs after each test and throws the database away.
public class RequestServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;
    private readonly RequestService _service;

    public RequestServiceTests()
    {
        // A real SQLite database that lives in memory. It only exists while this connection is open,
        // so we open it here and keep it open until Dispose. Using real SQLite (not a fake) means
        // the unique index, foreign keys and transactions behave exactly like the real app.
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();

        _service = new RequestService(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private static NewRequestInput ValidInput() => new()
    {
        CitizenName = "Test Citizen",
        CitizenPhone = "0820000001",
        Category = RequestCategory.Pothole,
        Description = "A large pothole in the left lane.",
        Location = "1 Test Street, Midrand",
    };

    private async Task<ServiceRequest> CreateRequestAsync()
    {
        var result = await _service.CreateAsync(ValidInput(), citizenUserId: null);
        return result.Value!;
    }

    // Forget everything EF has in memory and read the row again from the database,
    // so the test checks what was really SAVED, not just what is in memory.
    private async Task<ServiceRequest> ReloadAsync(int id)
    {
        _db.ChangeTracker.Clear();
        return await _db.ServiceRequests.Include(r => r.History).SingleAsync(r => r.Id == id);
    }

    [Fact]
    public async Task Create_GivesSubmittedStatus_ReferenceInRightFormat_AndOneHistoryRow()
    {
        // Arrange
        var input = ValidInput();

        // Act
        var result = await _service.CreateAsync(input, citizenUserId: null);

        // Assert
        Assert.True(result.Success);
        var saved = await ReloadAsync(result.Value!.Id);
        Assert.Equal(RequestStatus.Submitted, saved.Status);
        Assert.Matches(@"^SR-\d{4}-\d{5}$", saved.ReferenceNumber);
        Assert.EndsWith($"-{saved.Id:D5}", saved.ReferenceNumber);

        var history = Assert.Single(saved.History);
        Assert.Null(history.FromStatus);
        Assert.Equal(RequestStatus.Submitted, history.ToStatus);
        Assert.Equal("Citizen", history.ChangedBy);
    }

    [Fact]
    public async Task Create_WithInvalidPhone_Fails_AndSavesNothing()
    {
        // Arrange: the service must re-check the rules even if a page forgot to.
        var input = ValidInput();
        input.CitizenPhone = "12345";

        // Act
        var result = await _service.CreateAsync(input, citizenUserId: null);

        // Assert
        Assert.False(result.Success);
        Assert.Equal(0, await _db.ServiceRequests.CountAsync());
    }

    [Fact]
    public async Task UpdateStatus_SubmittedToAssigned_WithAssignedTo_Succeeds_AndAddsHistoryRow()
    {
        // Arrange
        var request = await CreateRequestAsync();

        // Act
        var result = await _service.UpdateStatusAsync(request.Id, RequestStatus.Assigned, "Test Staff", "Roads Team A", null);

        // Assert
        Assert.True(result.Success);
        var saved = await ReloadAsync(request.Id);
        Assert.Equal(RequestStatus.Assigned, saved.Status);
        Assert.Equal("Roads Team A", saved.AssignedTo);
        Assert.Equal(2, saved.History.Count);

        var newest = saved.History.OrderBy(h => h.Id).Last();
        Assert.Equal(RequestStatus.Submitted, newest.FromStatus);
        Assert.Equal(RequestStatus.Assigned, newest.ToStatus);
        Assert.Equal("Test Staff", newest.ChangedBy);
    }

    [Fact]
    public async Task UpdateStatus_SkippingAStep_Fails_AndNothingIsSaved()
    {
        // Arrange
        var request = await CreateRequestAsync();

        // Act: Submitted -> Resolved skips Assigned and In progress.
        var result = await _service.UpdateStatusAsync(request.Id, RequestStatus.Resolved, "Test Staff", null, "Fixed it.");

        // Assert
        Assert.False(result.Success);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));

        var saved = await ReloadAsync(request.Id);
        Assert.Equal(RequestStatus.Submitted, saved.Status);
        Assert.Single(saved.History);
    }

    [Fact]
    public async Task UpdateStatus_ToAssigned_WithoutAssignedTo_Fails()
    {
        // Arrange
        var request = await CreateRequestAsync();

        // Act
        var result = await _service.UpdateStatusAsync(request.Id, RequestStatus.Assigned, "Test Staff", "   ", null);

        // Assert
        Assert.False(result.Success);
        var saved = await ReloadAsync(request.Id);
        Assert.Equal(RequestStatus.Submitted, saved.Status);
        Assert.Single(saved.History);
    }

    [Fact]
    public async Task UpdateStatus_ToResolved_WithoutNote_Fails()
    {
        // Arrange: move the request to In progress first.
        var request = await CreateRequestAsync();
        await _service.UpdateStatusAsync(request.Id, RequestStatus.Assigned, "Test Staff", "Roads Team A", null);
        await _service.UpdateStatusAsync(request.Id, RequestStatus.InProgress, "Test Staff", null, null);

        // Act
        var result = await _service.UpdateStatusAsync(request.Id, RequestStatus.Resolved, "Test Staff", null, null);

        // Assert
        Assert.False(result.Success);
        var saved = await ReloadAsync(request.Id);
        Assert.Equal(RequestStatus.InProgress, saved.Status);
        Assert.Equal(3, saved.History.Count);
    }

    [Fact]
    public async Task UpdateStatus_ResolvedRequest_CannotBeChanged()
    {
        // Arrange: take a request all the way to Resolved.
        var request = await CreateRequestAsync();
        await _service.UpdateStatusAsync(request.Id, RequestStatus.Assigned, "Test Staff", "Roads Team A", null);
        await _service.UpdateStatusAsync(request.Id, RequestStatus.InProgress, "Test Staff", null, null);
        await _service.UpdateStatusAsync(request.Id, RequestStatus.Resolved, "Test Staff", null, "Pothole filled.");

        // Act: try to reopen it.
        var result = await _service.UpdateStatusAsync(request.Id, RequestStatus.InProgress, "Test Staff", null, null);

        // Assert
        Assert.False(result.Success);
        var saved = await ReloadAsync(request.Id);
        Assert.Equal(RequestStatus.Resolved, saved.Status);
        Assert.Equal(4, saved.History.Count);
    }

    [Fact]
    public async Task UpdateStatus_WithoutChangedBy_Fails()
    {
        // Arrange
        var request = await CreateRequestAsync();

        // Act
        var result = await _service.UpdateStatusAsync(request.Id, RequestStatus.Assigned, "", "Roads Team A", null);

        // Assert
        Assert.False(result.Success);
        Assert.Single((await ReloadAsync(request.Id)).History);
    }

    [Fact]
    public async Task GetByReference_IgnoresSpacesAndCase()
    {
        // Arrange
        var request = await CreateRequestAsync();
        var messyInput = "  " + request.ReferenceNumber.ToLowerInvariant() + " ";

        // Act
        var found = await _service.GetByReferenceAsync(messyInput);

        // Assert
        Assert.NotNull(found);
        Assert.Equal(request.Id, found.Id);
    }

    // Every pair of statuses (4 x 4 = 16). Only the three "next step" moves are allowed.
    [Theory]
    [InlineData(RequestStatus.Submitted, RequestStatus.Submitted, false)]
    [InlineData(RequestStatus.Submitted, RequestStatus.Assigned, true)]
    [InlineData(RequestStatus.Submitted, RequestStatus.InProgress, false)]
    [InlineData(RequestStatus.Submitted, RequestStatus.Resolved, false)]
    [InlineData(RequestStatus.Assigned, RequestStatus.Submitted, false)]
    [InlineData(RequestStatus.Assigned, RequestStatus.Assigned, false)]
    [InlineData(RequestStatus.Assigned, RequestStatus.InProgress, true)]
    [InlineData(RequestStatus.Assigned, RequestStatus.Resolved, false)]
    [InlineData(RequestStatus.InProgress, RequestStatus.Submitted, false)]
    [InlineData(RequestStatus.InProgress, RequestStatus.Assigned, false)]
    [InlineData(RequestStatus.InProgress, RequestStatus.InProgress, false)]
    [InlineData(RequestStatus.InProgress, RequestStatus.Resolved, true)]
    [InlineData(RequestStatus.Resolved, RequestStatus.Submitted, false)]
    [InlineData(RequestStatus.Resolved, RequestStatus.Assigned, false)]
    [InlineData(RequestStatus.Resolved, RequestStatus.InProgress, false)]
    [InlineData(RequestStatus.Resolved, RequestStatus.Resolved, false)]
    public void CanMove_OnlyAllowsTheNextStep(RequestStatus from, RequestStatus to, bool expected)
    {
        Assert.Equal(expected, StatusRules.CanMove(from, to));
    }
}
