using K.Fixer.Domain.Users;

namespace K.Fixer.Domain.Tests.Users;

public sealed class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 1, 8, 0, 0, TimeSpan.Zero);

    private static User Resident() =>
        User.Create(1, " Daniel@Example.COM ", "Daniel", "hash", UserRole.Resident, Now);

    [Fact]
    public void ShouldNormaliseTheEmail()
    {
        Assert.Equal("daniel@example.com", Resident().Email);
    }

    [Fact]
    public void ShouldNotCreatePlatformAdminAsCompanyUser()
    {
        Assert.Throws<DomainException>(() =>
            User.Create(1, "a@b.c", "A", "hash", UserRole.Admin, Now)
        );
    }

    [Fact]
    public void ShouldFindTheBuildingTheResidentLivesInAtAGivenMoment()
    {
        // Arrange
        var resident = Resident();
        resident.MoveInto(10, Now.AddDays(-100), Now.AddDays(-50), Now);
        resident.MoveInto(11, Now.AddDays(-50), to: null, Now);

        // Assert
        Assert.Equal(10, resident.CurrentBuildingId(Now.AddDays(-60)));
        Assert.Equal(11, resident.CurrentBuildingId(Now));
        Assert.Null(resident.CurrentBuildingId(Now.AddDays(-200)));
    }

    [Fact]
    public void ShouldEndTheOpenAssignmentWhenTheResidentMoves()
    {
        // Arrange
        var resident = Resident();
        resident.MoveInto(10, Now.AddDays(-100), to: null, Now);

        // Act
        resident.MoveInto(11, Now.AddDays(-5), to: null, Now);

        // Assert
        Assert.Equal(Now.AddDays(-5), resident.BuildingAssignments[0].ToDate);
        Assert.Equal(11, resident.CurrentBuildingId(Now));
    }

    [Fact]
    public void ShouldAssignOnlyResidentsToBuildings()
    {
        // Arrange
        var technician = User.Create(1, "t@x.io", "T", "hash", UserRole.Technician, Now);

        // Act
        var error = Assert.Throws<DomainException>(() => technician.MoveInto(10, Now, null, Now));

        // Assert
        Assert.Equal("user.not-resident", error.Code);
    }

    [Fact]
    public void ShouldNotLetALockedUserSignIn()
    {
        // Arrange
        var user = Resident();

        // Act
        user.Lock(Now);

        // Assert
        Assert.False(user.CanSignIn);
    }
}
