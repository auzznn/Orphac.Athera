using Orphac.Athera.Api.Security;
using Xunit;

namespace Orphac.Athera.UnitTests;

public sealed class OperatorRolesTests
{
    [Fact]
    public void MatrixMatchesTheApprovedRoleTable()
    {
        // OD-36/OD-37: partner create/profile/subscription + suspend/resume = SALES + SUPER_ADMIN;
        // recovery admin + customer user actions = SUPPORT + SUPER_ADMIN; team management = SUPER_ADMIN only.
        Assert.Equal(new[] { OperatorRoles.Sales, OperatorRoles.SuperAdmin }, OperatorRoles.PartnerManagement);
        Assert.Equal(new[] { OperatorRoles.Sales, OperatorRoles.SuperAdmin }, OperatorRoles.WorkspaceLifecycle);
        Assert.Equal(new[] { OperatorRoles.Support, OperatorRoles.SuperAdmin }, OperatorRoles.RecoveryAdmin);
        Assert.Equal(new[] { OperatorRoles.Support, OperatorRoles.SuperAdmin }, OperatorRoles.CustomerUserActions);
        Assert.Equal(new[] { OperatorRoles.SuperAdmin }, OperatorRoles.TeamManagement);
    }

    [Fact]
    public void RoleNamesMatchTheDatabaseCheckConstraint()
    {
        Assert.Equal("SALES", OperatorRoles.Sales);
        Assert.Equal("SUPPORT", OperatorRoles.Support);
        Assert.Equal("SUPER_ADMIN", OperatorRoles.SuperAdmin);
    }
}
