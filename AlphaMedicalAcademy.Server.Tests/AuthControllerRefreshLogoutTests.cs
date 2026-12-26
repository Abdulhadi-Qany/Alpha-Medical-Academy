using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Controllers;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Notifications;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;

namespace AlphaMedicalAcademy.Server.Tests;

[TestClass]
public sealed class AuthControllerRefreshLogoutTests
{
    private static ApplicationDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new ApplicationDbContext(options);
    }

    private static UserManager<ApplicationUser> BuildUserManager(ApplicationDbContext db)
    {
        var store = new UserStore<ApplicationUser, IdentityRole<Guid>, ApplicationDbContext, Guid>(db);
        return new UserManager<ApplicationUser>(store, null!, new PasswordHasher<ApplicationUser>(), null!, null!, null!, null!, null!, null!);
    }

    private static RoleManager<IdentityRole<Guid>> BuildRoleManager(ApplicationDbContext db)
    {
        var store = new RoleStore<IdentityRole<Guid>, ApplicationDbContext, Guid>(db);
        return new RoleManager<IdentityRole<Guid>>(store, null!, null!, null!, null!);
    }

    private static IWebHostEnvironment BuildEnv()
    {
        var mock = new Mock<IWebHostEnvironment>();
        mock.Setup(e => e.EnvironmentName).Returns("Development");
        return mock.Object;
    }

    private static JwtSettings BuildJwtSettings()
    {
        return new JwtSettings
        {
            Issuer = "AlphaMedicalAcademy",
            Audience = "AlphaMedicalAcademy.Client",
            SigningKey = "0123456789abcdef0123456789abcdef",
            AccessTokenMinutes = 10,
            RefreshTokenDays = 14,
            RememberMeRefreshDays = 30
        };
    }

    private static AuthController BuildController(ApplicationDbContext db, IWebHostEnvironment env, bool antiforgeryValid = true, string? cookieHeader = null)
    {
        var userManager = BuildUserManager(db);
        var roleManager = BuildRoleManager(db);
        var jwtOptions = Options.Create(BuildJwtSettings());
        var signingKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
            System.Text.Encoding.UTF8.GetBytes(BuildJwtSettings().SigningKey));
        var tokenService = new TokenService(userManager, roleManager, jwtOptions, signingKey);
        var emailOptions = Options.Create(new EmailDeliveryOptions());
        var logger = new Mock<ILogger<AuthController>>().Object;

        var antiforgeryMock = new Mock<Microsoft.AspNetCore.Antiforgery.IAntiforgery>();
        antiforgeryMock.Setup(a => a.ValidateRequestAsync(It.IsAny<HttpContext>()))
            .Returns(antiforgeryValid ? Task.CompletedTask : Task.FromException(new Microsoft.AspNetCore.Antiforgery.AntiforgeryValidationException("Invalid")));

        var serviceProvider = new Mock<IServiceProvider>();
        serviceProvider.Setup(sp => sp.GetService(typeof(Microsoft.AspNetCore.Antiforgery.IAntiforgery)))
            .Returns(antiforgeryMock.Object);

        var context = new DefaultHttpContext();
        context.RequestServices = serviceProvider.Object;
        if (cookieHeader != null)
        {
            context.Request.Headers.Cookie = cookieHeader;
        }

        var controller = new AuthController(
            userManager,
            roleManager,
            null!,
            db,
            tokenService,
            new Mock<IEmailSender>().Object,
            jwtOptions,
            emailOptions,
            new Mock<INotificationService>().Object,
            null!,
            null!,
            logger,
            new Mock<ICurrentUserService>().Object,
            env)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = context
            }
        };
        return controller;
    }

    [TestMethod]
    public async Task Refresh_WithNoCookie_ReturnsNoContent()
    {
        using var db = NewContext();
        var controller = BuildController(db, BuildEnv());

        var result = await controller.Refresh(CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(NoContentResult));
    }

    [TestMethod]
    public async Task Refresh_WithGarbageToken_ReturnsNoContent_NotServerError()
    {
        using var db = NewContext();
        var controller = BuildController(db, BuildEnv(), true, "alpha_refresh=garbage_token_value");

        var result = await controller.Refresh(CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(NoContentResult));
    }

    [TestMethod]
    public async Task Logout_WithNoCookie_ReturnsNoContent()
    {
        using var db = NewContext();
        var controller = BuildController(db, BuildEnv());

        var result = await controller.Logout();

        Assert.IsInstanceOfType(result, typeof(NoContentResult));
    }

    [TestMethod]
    public async Task Logout_WithRefreshCookieButNoCsrf_ReturnsForbidden()
    {
        using var db = NewContext();
        var controller = BuildController(db, BuildEnv(), false, "alpha_refresh=some_token_value");

        var result = await controller.Logout();

        Assert.IsInstanceOfType(result, typeof(ObjectResult));
        var objectResult = (ObjectResult)result;
        Assert.AreEqual(403, objectResult.StatusCode);
    }
}
