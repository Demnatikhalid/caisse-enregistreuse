using MercaPOS.Domain.Enums;
using MercaPOS.Tests.TestHarness;
using Microsoft.EntityFrameworkCore;

namespace MercaPOS.Tests.Security;

public class AuthServiceTests
{
    [Fact]
    public async Task Login_WithValidCredentials_OpensSessionAndAudits()
    {
        await using var ctx = await MercaPosTestContext.CreateAsync();

        var result = await ctx.Auth.LoginAsync("caissier", "Caissier@2026!");

        Assert.True(result.Success);
        Assert.NotNull(result.User);
        Assert.NotNull(result.Session);
        Assert.True(ctx.Session.IsAuthenticated);
        Assert.Equal(UserRole.User, ctx.Session.CurrentUser!.Role);

        var audit = await ctx.Db.AuditLogs.OrderByDescending(a => a.OccurredAtUtc).FirstAsync();
        Assert.Equal("Auth.Login", audit.Action);
        Assert.Equal(AuditOutcome.Success, audit.Outcome);
        Assert.Equal("caissier", audit.Username);
    }

    [Fact]
    public async Task Login_LocksAccountAfterMaxFailedAttempts_AndUnlocksAfterCooldown()
    {
        await using var ctx = await MercaPosTestContext.CreateAsync();

        for (var i = 0; i < 4; i++)
        {
            var fail = await ctx.Auth.LoginAsync("caissier", "WrongPassword");
            Assert.False(fail.Success);
            Assert.False(fail.IsLockedOut);
        }

        // 5e tentative échouée => verrouillage 10 minutes
        var lockoutResult = await ctx.Auth.LoginAsync("caissier", "WrongPassword");
        Assert.False(lockoutResult.Success);
        Assert.True(lockoutResult.IsLockedOut);
        Assert.NotNull(lockoutResult.LockoutEndUtc);

        // Même avec le bon mot de passe pendant le verrouillage, accès refusé
        var blockedValid = await ctx.Auth.LoginAsync("caissier", "Caissier@2026!");
        Assert.False(blockedValid.Success);
        Assert.True(blockedValid.IsLockedOut);

        // Après expiration du délai de verrouillage (10 min + 1s)
        ctx.Clock.Advance(TimeSpan.FromMinutes(10).Add(TimeSpan.FromSeconds(1)));
        var recovered = await ctx.Auth.LoginAsync("caissier", "Caissier@2026!");
        Assert.True(recovered.Success);
    }

    [Fact]
    public async Task Session_LocksOnInactivityTimeout_AndRequiresPasswordToUnlock()
    {
        await using var ctx = await MercaPosTestContext.CreateAsync();

        var login = await ctx.Auth.LoginAsync("admin", "Admin@2026!");
        Assert.True(login.Success);

        // Avant le timeout (14 min < 15 min par défaut)
        ctx.Clock.Advance(TimeSpan.FromMinutes(14));
        Assert.False(await ctx.Auth.CheckAndEnforceInactivityTimeoutAsync());
        Assert.False(ctx.Session.IsLocked);
        Assert.True(ctx.Permissions.HasPermission(PermissionCode.EmployeesManage));

        // Dépassement du timeout (15 min)
        ctx.Clock.Advance(TimeSpan.FromMinutes(2));
        Assert.True(await ctx.Auth.CheckAndEnforceInactivityTimeoutAsync());
        Assert.True(ctx.Session.IsLocked);
        Assert.False(ctx.Permissions.HasPermission(PermissionCode.EmployeesManage));

        // Déverrouillage refusé avec mauvais mot de passe
        Assert.False(await ctx.Auth.UnlockSessionAsync("Wrong"));
        Assert.True(ctx.Session.IsLocked);

        // Déverrouillage réussi avec bon mot de passe
        Assert.True(await ctx.Auth.UnlockSessionAsync("Admin@2026!"));
        Assert.False(ctx.Session.IsLocked);
        Assert.True(ctx.Permissions.HasPermission(PermissionCode.EmployeesManage));
    }

    [Fact]
    public async Task Logout_ClosesActiveSessionAndClearsContext()
    {
        await using var ctx = await MercaPosTestContext.CreateAsync();

        var login = await ctx.Auth.LoginAsync("technicien", "Tech@2026!");
        Assert.True(login.Success);
        var sessionId = login.Session!.Id;

        await ctx.Auth.LogoutAsync();

        Assert.False(ctx.Session.IsAuthenticated);
        Assert.Null(ctx.Session.CurrentUser);

        var persisted = await ctx.Db.UserSessions.FirstAsync(s => s.Id == sessionId);
        Assert.NotNull(persisted.EndedAtUtc);
        Assert.Equal(SessionEndReason.Logout, persisted.EndReason);
    }
}
