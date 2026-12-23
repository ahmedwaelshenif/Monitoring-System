using Application.Common.Exceptions;
using Application.Common.Options;
using Application.DTOs.RequestDtos;
using Application.Interfaces.Repositories;
using Application.Interfaces.Services;
using Application.Services;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Persistence;
using Infrastructure.Repositories;
using Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MonitoringSystemApp.Controllers;
using System.IdentityModel.Tokens.Jwt;
using System.Reflection;

namespace MonitoringSystemApp.Tests;

public class DashboardAccountSecurityTests
{
    private sealed class FakeEmailService : IEmailService
    {
        public List<(string To, string Subject, string Body)> Sent { get; } = [];

        public Task SendEmailAsync(string to, string subject, string body)
        {
            Sent.Add((to, subject, body));
            return Task.CompletedTask;
        }
    }

    private sealed class TestFixture : IAsyncDisposable
    {
        public ServiceProvider Provider { get; }
        public AppDbContext Db { get; }
        public UserManager<DashboardAccount> UserManager { get; }
        public RoleManager<IdentityRole<int>> RoleManager { get; }
        public IDashboardAccountService AccountService { get; }
        public IAuthService AuthService { get; }
        public FakeEmailService EmailService { get; }
        public Lab DefaultLab { get; private set; } = null!;

        public TestFixture()
        {
            var services = new ServiceCollection();
            var dbName = $"TestDb_{Guid.NewGuid():N}";

            services.AddLogging();
            services.AddDataProtection();
            services.AddHttpContextAccessor();
            services.AddAuthentication();
            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(dbName));

            services.Configure<JwtOptions>(options =>
            {
                options.Issuer = "TestIssuer";
                options.Audience = "TestAudience";
                options.SigningKey = "TestSigningKey-MustBeAtLeast32CharactersLong!!";
                options.ExpirationMinutes = 60;
            });

            services.AddIdentityCore<DashboardAccount>(options =>
                {
                    options.Password.RequiredLength = 12;
                    options.Password.RequireDigit = true;
                    options.Password.RequireLowercase = true;
                    options.Password.RequireUppercase = true;
                    options.Password.RequireNonAlphanumeric = true;
                    options.Password.RequiredUniqueChars = 4;
                    options.Lockout.AllowedForNewUsers = true;
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                    options.User.RequireUniqueEmail = true;
                })
                .AddRoles<IdentityRole<int>>()
                .AddSignInManager<SignInManager<DashboardAccount>>()
                .AddEntityFrameworkStores<AppDbContext>()
                .AddDefaultTokenProviders();

            services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddSingleton<FakeEmailService>();
            services.AddSingleton<IEmailService>(sp => sp.GetRequiredService<FakeEmailService>());
            services.AddScoped<ITokenService, JwtTokenService>();
            services.AddScoped<IDashboardAccountService, DashboardAccountService>();
            services.AddScoped<IAuthService, AuthService>();

            Provider = services.BuildServiceProvider();
            Db = Provider.GetRequiredService<AppDbContext>();
            UserManager = Provider.GetRequiredService<UserManager<DashboardAccount>>();
            RoleManager = Provider.GetRequiredService<RoleManager<IdentityRole<int>>>();
            AccountService = Provider.GetRequiredService<IDashboardAccountService>();
            AuthService = Provider.GetRequiredService<IAuthService>();
            EmailService = Provider.GetRequiredService<FakeEmailService>();
        }

        public async Task InitializeAsync()
        {
            DefaultLab = new Lab { Name = "Security Lab", Capacity = 20, Active = true };
            Db.Labs.Add(DefaultLab);
            await Db.SaveChangesAsync();

            foreach (var role in RoleNames.All)
            {
                if (!await RoleManager.RoleExistsAsync(role))
                    await RoleManager.CreateAsync(new IdentityRole<int>(role));
            }
        }

        public ValueTask DisposeAsync() => Provider.DisposeAsync();
    }

    private const string StrongPassword = "Strong!Password2026";

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsValidJwtWithSecurityStampAndRole()
    {
        await using var fixture = new TestFixture();
        await fixture.InitializeAsync();

        var created = await fixture.AccountService.CreateAsync(new DashboardAccountRequestDto
        {
            FullName = "Admin User",
            Email = "admin@test.local",
            Password = StrongPassword,
            Role = Role.Admin,
            LabIds = [fixture.DefaultLab.Id]
        });

        var auth = await fixture.AuthService.LoginAsync(new LoginRequestDto
        {
            Email = "ADMIN@TEST.LOCAL",
            Password = StrongPassword
        });

        Assert.NotNull(auth.AccessToken);
        Assert.Equal(created.Id, auth.Account.Id);
        Assert.Equal(Role.Admin, auth.Account.Role);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(auth.AccessToken);
        Assert.Contains(jwt.Claims, c => c.Type == JwtTokenService.SecurityStampClaimType && !string.IsNullOrEmpty(c.Value));
    }

    [Fact]
    public async Task Login_WrongPassword_LocksAccountAfterMaxAttempts()
    {
        await using var fixture = new TestFixture();
        await fixture.InitializeAsync();

        await fixture.AccountService.CreateAsync(new DashboardAccountRequestDto
        {
            FullName = "Regular User",
            Email = "user@test.local",
            Password = StrongPassword,
            Role = Role.User,
            LabIds = [fixture.DefaultLab.Id]
        });

        for (var i = 0; i < 4; i++)
        {
            var ex = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                fixture.AuthService.LoginAsync(new LoginRequestDto
                {
                    Email = "user@test.local",
                    Password = "Wrong!Password999"
                }));
            Assert.Equal("Invalid email or password.", ex.Message);
        }

        // 5th failed attempt triggers lockout
        var lockedEx = await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            fixture.AuthService.LoginAsync(new LoginRequestDto
            {
                Email = "user@test.local",
                Password = "Wrong!Password999"
            }));
        Assert.Contains("locked", lockedEx.Message, StringComparison.OrdinalIgnoreCase);

        // Even correct password is rejected while locked out
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            fixture.AuthService.LoginAsync(new LoginRequestDto
            {
                Email = "user@test.local",
                Password = StrongPassword
            }));
    }

    [Fact]
    public async Task CreateAccount_DuplicateEmailCaseInsensitive_ThrowsConflict()
    {
        await using var fixture = new TestFixture();
        await fixture.InitializeAsync();

        await fixture.AccountService.CreateAsync(new DashboardAccountRequestDto
        {
            FullName = "First User",
            Email = "duplicate@test.local",
            Password = StrongPassword,
            Role = Role.User,
            LabIds = [fixture.DefaultLab.Id]
        });

        await Assert.ThrowsAsync<ConflictException>(() =>
            fixture.AccountService.CreateAsync(new DashboardAccountRequestDto
            {
                FullName = "Second User",
                Email = "DUPLICATE@TEST.LOCAL",
                Password = StrongPassword,
                Role = Role.User,
                LabIds = [fixture.DefaultLab.Id]
            }));
    }

    [Fact]
    public async Task CreateAccount_WeakPassword_RejectedByIdentityPolicy()
    {
        await using var fixture = new TestFixture();
        await fixture.InitializeAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            fixture.AccountService.CreateAsync(new DashboardAccountRequestDto
            {
                FullName = "Weak User",
                Email = "weak@test.local",
                Password = "weakpassword",
                Role = Role.User,
                LabIds = [fixture.DefaultLab.Id]
            }));
    }

    [Fact]
    public async Task DeactivateAccount_BlocksLoginAndRotatesSecurityStamp()
    {
        await using var fixture = new TestFixture();
        await fixture.InitializeAsync();

        var admin = await fixture.AccountService.CreateAsync(new DashboardAccountRequestDto
        {
            FullName = "Admin",
            Email = "admin2@test.local",
            Password = StrongPassword,
            Role = Role.Admin,
            LabIds = [fixture.DefaultLab.Id]
        });

        var user = await fixture.AccountService.CreateAsync(new DashboardAccountRequestDto
        {
            FullName = "Staff User",
            Email = "staff@test.local",
            Password = StrongPassword,
            Role = Role.User,
            LabIds = [fixture.DefaultLab.Id]
        });

        var beforeEntity = await fixture.UserManager.FindByIdAsync(user.Id.ToString());
        var originalStamp = beforeEntity!.SecurityStamp;

        await fixture.AccountService.SetActiveStatusAsync(user.Id, false, admin.Id);

        var afterEntity = await fixture.UserManager.FindByIdAsync(user.Id.ToString());
        Assert.False(afterEntity!.IsActive);
        Assert.NotEqual(originalStamp, afterEntity.SecurityStamp);
        Assert.Equal(DateTimeOffset.MaxValue, afterEntity.LockoutEnd);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            fixture.AuthService.LoginAsync(new LoginRequestDto
            {
                Email = "staff@test.local",
                Password = StrongPassword
            }));
    }

    [Fact]
    public async Task SelfPrivilegeModification_AndAdminProtection_AreEnforced()
    {
        await using var fixture = new TestFixture();
        await fixture.InitializeAsync();

        var admin = await fixture.AccountService.CreateAsync(new DashboardAccountRequestDto
        {
            FullName = "Admin",
            Email = "admin3@test.local",
            Password = StrongPassword,
            Role = Role.Admin,
            LabIds = [fixture.DefaultLab.Id]
        });

        // Cannot modify own role
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            fixture.AccountService.UpdateAsync(admin.Id, new UpdateDashboardAccountDto { Role = Role.User }, admin.Id));

        // Cannot deactivate self
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            fixture.AccountService.SetActiveStatusAsync(admin.Id, false, admin.Id));

        // Cannot delete self
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            fixture.AccountService.DeleteAsync(admin.Id, admin.Id));

        // Another admin cannot deactivate or demote an admin
        var admin2 = await fixture.AccountService.CreateAsync(new DashboardAccountRequestDto
        {
            FullName = "Admin Two",
            Email = "admin4@test.local",
            Password = StrongPassword,
            Role = Role.Admin,
            LabIds = [fixture.DefaultLab.Id]
        });

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            fixture.AccountService.SetActiveStatusAsync(admin.Id, false, admin2.Id));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            fixture.AccountService.UpdateAsync(admin.Id, new UpdateDashboardAccountDto { Role = Role.User }, admin2.Id));
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            fixture.AccountService.DeleteAsync(admin.Id, admin2.Id));
    }

    [Fact]
    public async Task ConfirmEmailChange_UpdatesEmailUserNameAndRotatesSecurityStamp()
    {
        await using var fixture = new TestFixture();
        await fixture.InitializeAsync();

        var user = await fixture.AccountService.CreateAsync(new DashboardAccountRequestDto
        {
            FullName = "Email User",
            Email = "old@test.local",
            Password = StrongPassword,
            Role = Role.User,
            LabIds = [fixture.DefaultLab.Id]
        });

        var entity = await fixture.UserManager.FindByIdAsync(user.Id.ToString());
        var originalStamp = entity!.SecurityStamp;
        var token = await fixture.UserManager.GenerateChangeEmailTokenAsync(entity, "new@test.local");

        await fixture.AuthService.ConfirmEmailChangeAsync(new ConfirmEmailChangeRequestDto
        {
            UserId = user.Id,
            NewEmail = "new@test.local",
            Token = token
        });

        var updated = await fixture.UserManager.FindByIdAsync(user.Id.ToString());
        Assert.Equal("new@test.local", updated!.Email);
        Assert.Equal("new@test.local", updated.UserName);
        Assert.NotEqual(originalStamp, updated.SecurityStamp);
    }

    [Fact]
    public async Task ChangePassword_RotatesSecurityStamp_AndRequiresCorrectCurrentPassword()
    {
        await using var fixture = new TestFixture();
        await fixture.InitializeAsync();

        var user = await fixture.AccountService.CreateAsync(new DashboardAccountRequestDto
        {
            FullName = "Pwd User",
            Email = "pwd@test.local",
            Password = StrongPassword,
            Role = Role.User,
            LabIds = [fixture.DefaultLab.Id]
        });

        var before = await fixture.UserManager.FindByIdAsync(user.Id.ToString());
        var originalStamp = before!.SecurityStamp;

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            fixture.AuthService.ChangePasswordAsync(user.Id, new ChangePasswordRequestDto
            {
                CurrentPassword = "Wrong!Password999",
                NewPassword = "NewStrong!Password2026"
            }));

        await fixture.AuthService.ChangePasswordAsync(user.Id, new ChangePasswordRequestDto
        {
            CurrentPassword = StrongPassword,
            NewPassword = "NewStrong!Password2026"
        });

        var after = await fixture.UserManager.FindByIdAsync(user.Id.ToString());
        Assert.NotEqual(originalStamp, after!.SecurityStamp);

        // Old password no longer works; new password works.
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
            fixture.AuthService.LoginAsync(new LoginRequestDto { Email = "pwd@test.local", Password = StrongPassword }));

        var auth = await fixture.AuthService.LoginAsync(new LoginRequestDto { Email = "pwd@test.local", Password = "NewStrong!Password2026" });
        Assert.NotNull(auth.AccessToken);
    }

    [Fact]
    public void DashboardAccountController_RequiresAdminRole()
    {
        var authorizeAttr = typeof(DashboardAccountController).GetCustomAttribute<AuthorizeAttribute>();
        Assert.NotNull(authorizeAttr);
        Assert.Equal(RoleNames.Admin, authorizeAttr.Roles);
    }

    [Fact]
    public void AuthController_ProtectsAuthenticatedEndpoints()
    {
        var meMethod = typeof(AuthController).GetMethod(nameof(AuthController.Me));
        var changePwdMethod = typeof(AuthController).GetMethod(nameof(AuthController.ChangePassword));
        var loginMethod = typeof(AuthController).GetMethod(nameof(AuthController.Login));

        Assert.NotNull(meMethod?.GetCustomAttribute<AuthorizeAttribute>());
        Assert.NotNull(changePwdMethod?.GetCustomAttribute<AuthorizeAttribute>());
        Assert.NotNull(loginMethod?.GetCustomAttribute<AllowAnonymousAttribute>());
    }
}
