using System.Security.Claims;
using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Controllers;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Tests;

[TestClass]
public sealed class RoleBasedAuthorizationTests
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

    private static ClaimsPrincipal Principal(Guid userId, params string[] permissions)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId.ToString()) };
        claims.AddRange(permissions.Select(p => new Claim(PermissionCatalog.ClaimType, p)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }

    private static ClaimsPrincipal PrincipalWithRoles(Guid userId, params string[] roles)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId.ToString()) };
        claims.AddRange(roles.Select(r => new Claim("role", r)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }

    private static RoleManager<IdentityRole<Guid>> BuildRoleManager(ApplicationDbContext db)
    {
        var store = new RoleStore<IdentityRole<Guid>, ApplicationDbContext, Guid>(db);
        return new RoleManager<IdentityRole<Guid>>(store, null!, null!, null!, null!);
    }

    private static UserManager<ApplicationUser> BuildUserManager(ApplicationDbContext db)
    {
        var store = new UserStore<ApplicationUser, IdentityRole<Guid>, ApplicationDbContext, Guid>(db);
        return new UserManager<ApplicationUser>(store, null!, new PasswordHasher<ApplicationUser>(), null!, null!, null!, null!, null!, null!);
    }

    private static IAuditService BuildAuditService() => new TestAuditService();

    private static GradebookController BuildController(ApplicationDbContext db, ClaimsPrincipal user)
    {
        var controller = new GradebookController(db, new GradeCalculationService(db))
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            }
        };
        return controller;
    }

    private static async Task<Guid> AddCourseAsync(ApplicationDbContext db, Guid instructorUserId)
    {
        var id = Guid.NewGuid();
        db.Courses.Add(new Course { Id = id, Title = "Test Course", InstructorUserId = instructorUserId });
        await db.SaveChangesAsync();
        return id;
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole<Guid>> roleManager)
    {
        foreach (var roleName in RoleSeeder.BuiltInRoleNames)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
            }
        }
    }

    [TestMethod]
    public async Task Student_CannotAccessGradebook()
    {
        using var db = NewContext();
        var instructorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var courseId = await AddCourseAsync(db, instructorId);

        var controller = BuildController(db, Principal(studentId));
        var result = await controller.GetGradebook(courseId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(ForbidResult));
    }

    [TestMethod]
    public async Task User_WithFinancePermissions_CannotAccessGradebook()
    {
        using var db = NewContext();
        var instructorId = Guid.NewGuid();
        var financeUserId = Guid.NewGuid();
        var courseId = await AddCourseAsync(db, instructorId);

        var controller = BuildController(db, Principal(financeUserId, "payments.view", "payments.manage", "reports.view", "reports.export"));
        var result = await controller.GetGradebook(courseId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(ForbidResult));
    }

    [TestMethod]
    public async Task NonOwnerInstructor_CannotAccessCourseGradebook()
    {
        using var db = NewContext();
        var ownerId = Guid.NewGuid();
        var otherInstructorId = Guid.NewGuid();
        var courseId = await AddCourseAsync(db, ownerId);

        var controller = BuildController(db, Principal(otherInstructorId, PermissionCatalog.CoursesManage));
        var result = await controller.GetGradebook(courseId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(ForbidResult));
    }

    [TestMethod]
    public async Task OwnerInstructor_CanAccessGradebook()
    {
        using var db = NewContext();
        var instructorId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var courseId = await AddCourseAsync(db, instructorId);

        var controller = BuildController(db, Principal(instructorId, PermissionCatalog.CoursesManage));
        var result = await controller.GetGradebook(courseId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(OkObjectResult));
    }

    [TestMethod]
    public async Task ReviewerWithPermission_CanAccessAnyCourseGradebook()
    {
        using var db = NewContext();
        var instructorId = Guid.NewGuid();
        var reviewerId = Guid.NewGuid();
        var studentId = Guid.NewGuid();
        var courseId = await AddCourseAsync(db, instructorId);

        var controller = BuildController(db, Principal(reviewerId, PermissionCatalog.CoursesReview));
        var result = await controller.GetGradebook(courseId, CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(OkObjectResult));
    }

    [TestMethod]
public async Task NonSuperAdmin_CannotPromoteSelfToSuperAdmin()
        {
            using var db = NewContext();
            var roleManager = BuildRoleManager(db);
            await SeedRolesAsync(roleManager);
            
            var userManager = BuildUserManager(db);
            var adminId = Guid.NewGuid();
            var admin = new ApplicationUser 
            { 
                Id = adminId, 
                UserName = "admin@test.com", 
                Email = "admin@test.com",
                EmailConfirmed = true,
                FirstName = "Admin",
                LastName = "User"
            };
            await userManager.CreateAsync(admin);
            await userManager.AddToRoleAsync(admin, "Instructor");
        
        var controller = new AdminRolesController(roleManager, userManager, db, BuildAuditService());
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = PrincipalWithRoles(adminId, "Instructor") }
        };

        var result = await controller.UpdateUserRoles(adminId, 
            new AdminRolesController.UpdateUserRolesRequest(["SuperAdministrator"]), 
            CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(ConflictObjectResult));
    }

    [TestMethod]
    public async Task SuperAdmin_CannotRemoveLastSuperAdmin()
    {
        using var db = NewContext();
        var roleManager = BuildRoleManager(db);
        await SeedRolesAsync(roleManager);
        
        var userManager = BuildUserManager(db);
        var superAdminId = Guid.NewGuid();
        var superAdmin = new ApplicationUser 
        { 
            Id = superAdminId, 
            UserName = "super@test.com", 
            Email = "super@test.com",
            EmailConfirmed = true,
            FirstName = "Super",
            LastName = "Admin"
        };
        await userManager.CreateAsync(superAdmin);
        await userManager.AddToRoleAsync(superAdmin, "SuperAdministrator");
        
        var controller = new AdminRolesController(roleManager, userManager, db, BuildAuditService());
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = PrincipalWithRoles(superAdminId, "SuperAdministrator") }
        };

        var result = await controller.UpdateUserRoles(superAdminId, 
            new AdminRolesController.UpdateUserRolesRequest([]), 
            CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(ConflictObjectResult));
    }

    [TestMethod]
    public async Task RolePermissionsUpdate_CreatesAuditLog()
    {
        using var db = NewContext();
        var roleManager = BuildRoleManager(db);
        await SeedRolesAsync(roleManager);
        
        var role = await roleManager.FindByNameAsync("Instructor");
        Assert.IsNotNull(role);
        await roleManager.AddClaimAsync(role!, new Claim(PermissionCatalog.ClaimType, "courses.view"));
        
        var auditService = new TestAuditService();
        var controller = new AdminRolesController(roleManager, BuildUserManager(db), db, auditService);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = PrincipalWithRoles(Guid.NewGuid(), "SuperAdministrator") }
        };

        await controller.UpdatePermissions(role!.Id, 
            new AdminRolesController.UpdatePermissionsRequest(["courses.view", "courses.create"]), 
            CancellationToken.None);

        Assert.IsTrue(auditService.Logs.Any(l => l.Action == "RolePermissionsUpdated"));
        var log = auditService.Logs.First(l => l.Action == "RolePermissionsUpdated");
        Assert.AreEqual("Role", log.EntityType);
        Assert.AreEqual(role.Id.ToString(), log.EntityId);
    }

    [TestMethod]
    public async Task UserRolesUpdate_CreatesAuditLog()
    {
        using var db = NewContext();
        var roleManager = BuildRoleManager(db);
        await SeedRolesAsync(roleManager);
        
        var userManager = BuildUserManager(db);
        
        var user = new ApplicationUser 
        { 
            Id = Guid.NewGuid(), 
            UserName = "user@test.com", 
            Email = "user@test.com",
            EmailConfirmed = true,
            FirstName = "Test",
            LastName = "User"
        };
        await userManager.CreateAsync(user);
        await userManager.AddToRoleAsync(user, "Student");
        
        var auditService = new TestAuditService();
        var controller = new AdminRolesController(roleManager, userManager, db, auditService);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = PrincipalWithRoles(Guid.NewGuid(), "SuperAdministrator") }
        };

        await controller.UpdateUserRoles(user.Id, 
            new AdminRolesController.UpdateUserRolesRequest(["Instructor"]), 
            CancellationToken.None);

        Assert.IsTrue(auditService.Logs.Any(l => l.Action == "UserRolesUpdated"));
        var log = auditService.Logs.First(l => l.Action == "UserRolesUpdated");
        Assert.AreEqual("User", log.EntityType);
        Assert.AreEqual(user.Id.ToString(), log.EntityId);
    }

    [TestMethod]
    public async Task SuperAdministratorPermissions_CannotBeUpdated()
    {
        using var db = NewContext();
        var roleManager = BuildRoleManager(db);
        await SeedRolesAsync(roleManager);
        
        var controller = new AdminRolesController(roleManager, BuildUserManager(db), db, BuildAuditService());
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = PrincipalWithRoles(Guid.NewGuid(), "SuperAdministrator") }
        };

        var role = await roleManager.FindByNameAsync("SuperAdministrator");
        var result = await controller.UpdatePermissions(role!.Id,
            new AdminRolesController.UpdatePermissionsRequest(["courses.view"]),
            CancellationToken.None);

        Assert.IsInstanceOfType(result, typeof(ConflictObjectResult));
    }

    private sealed class TestAuditService : IAuditService
    {
        public List<AuditLogEntry> Logs { get; } = new();

        public Task RecordAsync(string action, string? entityType = null, string? entityId = null,
            string? detail = null, CancellationToken cancellationToken = default)
        {
            Logs.Add(new AuditLogEntry(action, entityType, entityId, detail));
            return Task.CompletedTask;
        }
    }

    private sealed record AuditLogEntry(string Action, string? EntityType, string? EntityId, string? Detail);
}