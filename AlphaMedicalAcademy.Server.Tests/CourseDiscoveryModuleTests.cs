using AlphaMedicalAcademy.Server.Controllers;
using AlphaMedicalAcademy.Server.Data;
using AlphaMedicalAcademy.Server.Services.Caching;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace AlphaMedicalAcademy.Server.Tests;

[TestClass]
public sealed class CourseDiscoveryModuleTests
{
    private static ApplicationDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .EnableSensitiveDataLogging()
            .Options;
        return new ApplicationDbContext(options);
    }

    private static ICacheInvalidationService NewCacheInvalidation()
    {
        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        return new CacheInvalidationService(memoryCache);
    }

    private static CatalogController CreateCatalogController(ApplicationDbContext db)
    {
        var controller = new CatalogController(db);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
        return controller;
    }

    private static void SeedBasicData(ApplicationDbContext db, out Guid deptId, out Guid catId, out Guid courseTypeId)
    {
        var dept = new Department { Id = Guid.NewGuid(), Name = "Medicine", Slug = "medicine", IsActive = true, DisplayOrder = 1 };
        var cat = new CourseCategory { Id = Guid.NewGuid(), Name = "Anatomy", Slug = "anatomy", IsActive = true, DisplayOrder = 1 };
        var courseType = new CourseTypeEntity { Id = Guid.NewGuid(), Name = "Standard", Slug = "standard", IsActive = true, DisplayOrder = 1 };

        db.Departments.Add(dept);
        db.CourseCategories.Add(cat);
        db.CourseTypes.Add(courseType);

        deptId = dept.Id;
        catId = cat.Id;
        courseTypeId = courseType.Id;
    }

    private static Course CreateCourse(Guid deptId, Guid catId, Guid courseTypeId, string title, string slug, decimal price = 100m, CourseDifficulty difficulty = CourseDifficulty.Beginner, int durationMinutes = 60)
    {
        return new Course
        {
            Id = Guid.NewGuid(),
            Title = title,
            Slug = slug,
            ShortDescription = $"{title} description",
            FullDescription = $"Full description for {title}",
            Status = CourseStatus.Published,
            DepartmentId = deptId,
            CategoryId = catId,
            CourseTypeEntityId = courseTypeId,
            Difficulty = difficulty,
            Language = "en",
            DurationMinutes = durationMinutes,
            Price = price,
            CertificateAvailable = true,
            PublishedAtUtc = DateTimeOffset.UtcNow.AddDays(-1)
        };
    }

    [TestMethod]
    public async Task CatalogController_GetCourses_ReturnsPagedResults_WithDefaultFilters()
    {
        using var db = NewContext();
        var controller = CreateCatalogController(db);

        SeedBasicData(db, out var deptId, out var catId, out var courseTypeId);

        for (int i = 1; i <= 15; i++)
        {
            var course = CreateCourse(deptId, catId, courseTypeId, $"Course {i}", $"course-{i}", i * 10m);
            db.Courses.Add(course);
        }
        await db.SaveChangesAsync();

        var result = await controller.GetCourses(search: null, departmentId: null, categoryId: null, subcategoryId: null, courseTypeId: null, academicProgramId: null, tagId: null, instructorId: null, difficulty: null, language: null, minimumPrice: null, maximumPrice: null, certificateAvailable: null, minimumRating: null, publishedFrom: null, publishedTo: null, minimumDurationMinutes: null, maximumDurationMinutes: null, freeOnly: null, sort: "newest", page: 1, pageSize: 10, cancellationToken: CancellationToken.None) as OkObjectResult;
        
        Assert.IsNotNull(result);
        var pagedResponse = result.Value;
        Assert.IsNotNull(pagedResponse);
        
        var itemsProp = pagedResponse.GetType().GetProperty("Items");
        var items = itemsProp?.GetValue(pagedResponse) as System.Collections.IEnumerable;
        Assert.IsNotNull(items);
        
        var itemList = items.Cast<object>().ToList();
        Assert.AreEqual(10, itemList.Count);
    }

    [TestMethod]
    public async Task CatalogController_GetCourses_FiltersByDepartmentId()
    {
        using var db = NewContext();
        var controller = CreateCatalogController(db);

        var dept1 = new Department { Id = Guid.NewGuid(), Name = "Medicine", Slug = "medicine", IsActive = true, DisplayOrder = 1 };
        var dept2 = new Department { Id = Guid.NewGuid(), Name = "Engineering", Slug = "engineering", IsActive = true, DisplayOrder = 2 };
        var cat = new CourseCategory { Id = Guid.NewGuid(), Name = "General", Slug = "general", IsActive = true, DisplayOrder = 1 };
        var courseType = new CourseTypeEntity { Id = Guid.NewGuid(), Name = "Standard", Slug = "standard", IsActive = true, DisplayOrder = 1 };

        db.Departments.AddRange(dept1, dept2);
        db.CourseCategories.Add(cat);
        db.CourseTypes.Add(courseType);

        var course1 = CreateCourse(dept1.Id, cat.Id, courseType.Id, "Medicine Course", "medicine-course", 100m);
        var course2 = CreateCourse(dept2.Id, cat.Id, courseType.Id, "Engineering Course", "engineering-course", 100m);
        db.Courses.AddRange(course1, course2);
        await db.SaveChangesAsync();

        var result = await controller.GetCourses(search: null, departmentId: dept1.Id, categoryId: null, subcategoryId: null, courseTypeId: null, academicProgramId: null, tagId: null, instructorId: null, difficulty: null, language: null, minimumPrice: null, maximumPrice: null, certificateAvailable: null, minimumRating: null, publishedFrom: null, publishedTo: null, minimumDurationMinutes: null, maximumDurationMinutes: null, freeOnly: null, sort: "newest", page: 1, pageSize: 10, cancellationToken: CancellationToken.None) as OkObjectResult;
        
        Assert.IsNotNull(result);
        var pagedResponse = result.Value;
        var itemsProp = pagedResponse!.GetType().GetProperty("Items");
        var items = itemsProp!.GetValue(pagedResponse) as System.Collections.IEnumerable;
        var itemList = items!.Cast<object>().ToList();
        
        Assert.AreEqual(1, itemList.Count);
        var titleProp = itemList[0].GetType().GetProperty("Title");
        Assert.AreEqual("Medicine Course", titleProp!.GetValue(itemList[0]));
    }

    [TestMethod]
    public async Task CatalogController_GetCourses_FiltersByDifficulty()
    {
        using var db = NewContext();
        var controller = CreateCatalogController(db);

        SeedBasicData(db, out var deptId, out var catId, out var courseTypeId);

        var beginnerCourse = CreateCourse(deptId, catId, courseTypeId, "Beginner Course", "beginner-course", 100m, CourseDifficulty.Beginner);
        var advancedCourse = CreateCourse(deptId, catId, courseTypeId, "Advanced Course", "advanced-course", 100m, CourseDifficulty.Advanced);
        db.Courses.AddRange(beginnerCourse, advancedCourse);
        await db.SaveChangesAsync();

        var result = await controller.GetCourses(search: null, departmentId: null, categoryId: null, subcategoryId: null, courseTypeId: null, academicProgramId: null, tagId: null, instructorId: null, difficulty: CourseDifficulty.Beginner, language: null, minimumPrice: null, maximumPrice: null, certificateAvailable: null, minimumRating: null, publishedFrom: null, publishedTo: null, minimumDurationMinutes: null, maximumDurationMinutes: null, freeOnly: null, sort: "newest", page: 1, pageSize: 10, cancellationToken: CancellationToken.None) as OkObjectResult;
        
        Assert.IsNotNull(result);
        var pagedResponse = result.Value;
        var itemsProp = pagedResponse!.GetType().GetProperty("Items");
        var items = itemsProp!.GetValue(pagedResponse) as System.Collections.IEnumerable;
        var itemList = items!.Cast<object>().ToList();
        
        Assert.AreEqual(1, itemList.Count);
        var titleProp = itemList[0].GetType().GetProperty("Title");
        Assert.AreEqual("Beginner Course", titleProp!.GetValue(itemList[0]));
    }

    [TestMethod]
    public async Task CatalogController_GetCourses_SortsByPriceAsc()
    {
        using var db = NewContext();
        var controller = CreateCatalogController(db);

        SeedBasicData(db, out var deptId, out var catId, out var courseTypeId);

        var course1 = CreateCourse(deptId, catId, courseTypeId, "Expensive Course", "expensive-course", 200m);
        var course2 = CreateCourse(deptId, catId, courseTypeId, "Cheap Course", "cheap-course", 50m);
        db.Courses.AddRange(course1, course2);
        await db.SaveChangesAsync();

        var result = await controller.GetCourses(search: null, departmentId: null, categoryId: null, subcategoryId: null, courseTypeId: null, academicProgramId: null, tagId: null, instructorId: null, difficulty: null, language: null, minimumPrice: null, maximumPrice: null, certificateAvailable: null, minimumRating: null, publishedFrom: null, publishedTo: null, minimumDurationMinutes: null, maximumDurationMinutes: null, freeOnly: null, sort: "price-low", page: 1, pageSize: 10, cancellationToken: CancellationToken.None) as OkObjectResult;
        
        Assert.IsNotNull(result);
        var pagedResponse = result.Value;
        var itemsProp = pagedResponse!.GetType().GetProperty("Items");
        var items = itemsProp!.GetValue(pagedResponse) as System.Collections.IEnumerable;
        var itemList = items!.Cast<object>().ToList();
        
        Assert.AreEqual(2, itemList.Count);
        var priceProp = itemList[0].GetType().GetProperty("Price");
        Assert.AreEqual(50m, priceProp!.GetValue(itemList[0]));
    }

    [TestMethod]
    public async Task CacheInvalidation_InvalidatesByPrefix()
    {
        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var cacheInvalidation = new CacheInvalidationService(memoryCache);

        memoryCache.Set("/api/v1/discovery/courses?page=1", "test data 1");
        memoryCache.Set("/api/v1/discovery/courses?page=2", "test data 2");
        memoryCache.Set("/api/v1/catalog/courses?page=1", "test data 3");

        cacheInvalidation.RegisterCacheKey("/api/v1/discovery/courses?page=1", "/api/v1/discovery/courses");
        cacheInvalidation.RegisterCacheKey("/api/v1/discovery/courses?page=2", "/api/v1/discovery/courses");
        cacheInvalidation.RegisterCacheKey("/api/v1/catalog/courses?page=1", "/api/v1/catalog/courses");

        await cacheInvalidation.InvalidateByPrefixAsync("/api/v1/discovery/courses");

        Assert.IsNull(memoryCache.Get("/api/v1/discovery/courses?page=1"));
        Assert.IsNull(memoryCache.Get("/api/v1/discovery/courses?page=2"));
        Assert.AreEqual("test data 3", memoryCache.Get("/api/v1/catalog/courses?page=1"));
    }

    [TestMethod]
    public async Task CatalogController_GetCourse_ReturnsFaqsAndTargetAudience()
    {
        using var db = NewContext();
        var controller = CreateCatalogController(db);

        SeedBasicData(db, out var deptId, out var catId, out var courseTypeId);

        var course = CreateCourse(deptId, catId, courseTypeId, "Test Course", "test-course", 100m);
        course.TargetAudience = "Medical students and professionals";
        db.Courses.Add(course);

        var faq1 = new CourseFaq
        {
            Id = Guid.NewGuid(),
            CourseId = course.Id,
            Question = "What are the prerequisites?",
            Answer = "Basic biology knowledge",
            SortOrder = 1
        };
        var faq2 = new CourseFaq
        {
            Id = Guid.NewGuid(),
            CourseId = course.Id,
            Question = "Is there a certificate?",
            Answer = "Yes, upon completion",
            SortOrder = 2
        };
        db.CourseFaqs.AddRange(faq1, faq2);
        await db.SaveChangesAsync();

        var result = await controller.GetCourse("test-course", CancellationToken.None) as OkObjectResult;
        
        Assert.IsNotNull(result);
        var courseDetail = result.Value;
        Assert.IsNotNull(courseDetail);
        
        var targetAudienceProp = courseDetail!.GetType().GetProperty("TargetAudience");
        var targetAudience = targetAudienceProp!.GetValue(courseDetail);
        Assert.AreEqual("Medical students and professionals", targetAudience);
        
        var faqsProp = courseDetail.GetType().GetProperty("Faqs");
        var faqs = faqsProp!.GetValue(courseDetail) as System.Collections.IEnumerable;
        Assert.IsNotNull(faqs);
        
        var faqList = faqs!.Cast<object>().ToList();
        Assert.AreEqual(2, faqList.Count);
        
        var questionProp = faqList[0].GetType().GetProperty("Question");
        Assert.AreEqual("What are the prerequisites?", questionProp!.GetValue(faqList[0]));
    }
}