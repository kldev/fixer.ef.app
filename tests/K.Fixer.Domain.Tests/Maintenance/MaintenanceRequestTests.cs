using K.Fixer.Domain.Maintenance;

namespace K.Fixer.Domain.Tests.Maintenance;

public sealed class MaintenanceRequestTests
{
    private const long Building = 1;
    private const long Resident = 10;
    private const long Admin = 20;
    private const long Technician = 30;
    private const long OtherTechnician = 31;

    private static readonly DateTimeOffset Now = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    private static MaintenanceRequest Reported() =>
        MaintenanceRequest.Report(Building, Resident, "  Leak ", " Under the sink ", Now);

    private static MaintenanceRequest InStatus(MaintenanceStatus status)
    {
        var request = Reported();
        switch (status)
        {
            case MaintenanceStatus.New:
                break;
            case MaintenanceStatus.Assigned:
                request.AssignTo(Technician, Admin, Now);
                break;
            case MaintenanceStatus.InProgress:
                request.AssignTo(Technician, Admin, Now);
                request.Start(Technician, Now);
                break;
            case MaintenanceStatus.Completed:
                request.AssignTo(Technician, Admin, Now);
                request.Start(Technician, Now);
                request.Complete(Technician, "Fixed", Now);
                break;
            case MaintenanceStatus.Closed:
                request = InStatus(MaintenanceStatus.Completed);
                request.Close(Admin, Now);
                break;
            case MaintenanceStatus.Reopened:
                request = InStatus(MaintenanceStatus.Completed);
                request.Reopen(Admin, Now);
                break;
            case MaintenanceStatus.Cancelled:
                request.Cancel(Admin, Now);
                break;
        }

        Assert.Equal(status, request.Status);
        return request;
    }

    [Fact]
    public void ShouldStartAsNewLowPriorityWithTrimmedText()
    {
        // Act
        var request = Reported();

        // Assert
        Assert.Equal(
            (MaintenanceStatus.New, MaintenancePriority.Low),
            (request.Status, request.Priority)
        );
        Assert.Equal(("Leak", "Under the sink"), (request.Title, request.Description));
        Assert.Equal(
            (Resident, Now, (long?)Resident),
            (request.ReportedById, request.CreatedAt, request.CreatedByUserId)
        );
        Assert.Empty(request.StatusChanges);
    }

    [Fact]
    public void ShouldRecordEveryStatusMoveWithItsActor()
    {
        // Act
        var request = InStatus(MaintenanceStatus.Closed);

        // Assert
        Assert.Equal(
            [
                (MaintenanceStatus.New, MaintenanceStatus.Assigned, (long?)Admin),
                (MaintenanceStatus.Assigned, MaintenanceStatus.InProgress, Technician),
                (MaintenanceStatus.InProgress, MaintenanceStatus.Completed, Technician),
                (MaintenanceStatus.Completed, MaintenanceStatus.Closed, Admin),
            ],
            request.StatusChanges.Select(c => (c.OldStatus, c.NewStatus, c.CreatedByUserId))
        );
    }

    // Every action against every status: the table of allowed moves from MaintenanceStatus, checked whole.
    private static readonly Dictionary<
        string,
        (Action<MaintenanceRequest> Act, MaintenanceStatus[] AllowedFrom)
    > Actions = new()
    {
        ["edit"] = (r => r.Edit(Resident, "t", "d", Now), [MaintenanceStatus.New]),
        ["withdraw"] = (r => r.Withdraw(Resident, Now), [MaintenanceStatus.New]),
        ["assign"] = (r => r.AssignTo(Technician, Admin, Now), [MaintenanceStatus.New]),
        ["start"] = (
            r => r.Start(Technician, Now),
            [MaintenanceStatus.Assigned, MaintenanceStatus.Reopened]
        ),
        ["complete"] = (r => r.Complete(Technician, "done", Now), [MaintenanceStatus.InProgress]),
        ["close"] = (r => r.Close(Admin, Now), [MaintenanceStatus.Completed]),
        ["reopen"] = (r => r.Reopen(Admin, Now), [MaintenanceStatus.Completed]),
        ["cancel"] = (
            r => r.Cancel(Admin, Now),
            [
                MaintenanceStatus.New,
                MaintenanceStatus.Assigned,
                MaintenanceStatus.InProgress,
                MaintenanceStatus.Completed,
                MaintenanceStatus.Reopened,
            ]
        ),
    };

    public static TheoryData<string, MaintenanceStatus> ActionsByStatus
    {
        get
        {
            var data = new TheoryData<string, MaintenanceStatus>();
            foreach (var action in Actions.Keys)
            foreach (var status in Enum.GetValues<MaintenanceStatus>())
                data.Add(action, status);
            return data;
        }
    }

    [Theory]
    [MemberData(nameof(ActionsByStatus))]
    public void ShouldAllowOnlyTheDocumentedMoves(string action, MaintenanceStatus status)
    {
        // Arrange
        var request = InStatus(status);
        var (act, allowedFrom) = Actions[action];

        // Act
        var error = Record.Exception(() => act(request));

        // Assert
        if (allowedFrom.Contains(status))
            Assert.Null(error);
        else
            Assert.IsType<DomainException>(error);
    }

    [Fact]
    public void ShouldLetOnlyTheReporterEditOrWithdraw()
    {
        // Arrange
        var request = Reported();

        // Act
        var edit = Assert.Throws<DomainException>(() => request.Edit(Resident + 1, "t", "d", Now));
        var withdraw = Assert.Throws<DomainException>(() => request.Withdraw(Resident + 1, Now));

        // Assert
        Assert.Equal("maintenance-request.not-reporter", edit.Code);
        Assert.Equal("maintenance-request.not-reporter", withdraw.Code);
    }

    [Fact]
    public void ShouldLetOnlyTheAssignedTechnicianWork()
    {
        // Arrange
        var request = InStatus(MaintenanceStatus.Assigned);

        // Act
        var error = Assert.Throws<DomainException>(() => request.Start(OtherTechnician, Now));

        // Assert
        Assert.Equal("maintenance-request.not-assignee", error.Code);
        Assert.Equal(MaintenanceStatus.Assigned, request.Status);
    }

    [Fact]
    public void ShouldClearCompletionWhenReopened()
    {
        // Arrange
        var request = InStatus(MaintenanceStatus.Completed);
        Assert.NotNull(request.CompletedAt);

        // Act
        request.Reopen(Admin, Now.AddHours(1));

        // Assert
        Assert.Null(request.CompletedAt);
        Assert.Equal("Fixed", request.ResolutionNote);
    }

    [Theory]
    [InlineData(MaintenanceStatus.Closed)]
    [InlineData(MaintenanceStatus.Cancelled)]
    public void ShouldFreezePriorityOfFinishedRequest(MaintenanceStatus finished)
    {
        // Arrange
        var request = InStatus(finished);

        // Act
        var error = Assert.Throws<DomainException>(() =>
            request.ChangePriority(MaintenancePriority.Urgent, Admin, Now)
        );

        // Assert
        Assert.Equal("maintenance-request.finished", error.Code);
    }

    [Fact]
    public void ShouldNotTouchTheRequestWhenPriorityIsTheSame()
    {
        // Arrange
        var request = Reported();

        // Act
        request.ChangePriority(MaintenancePriority.Low, Admin, Now.AddDays(1));

        // Assert
        Assert.Null(request.ModifiedAt);
    }
}
