using AlphaMedicalAcademy.Server.Auth;
using AlphaMedicalAcademy.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Controllers;

[ApiController]
[Route("api/v1/admin/certificate-templates")]
[Authorize(Policy = PermissionCatalog.CertificatesManage)]
public sealed class CertificateTemplatesController(ApplicationDbContext dbContext) : ControllerBase
{
    [HttpGet("statistics")]
    public async Task<IActionResult> Statistics(CancellationToken cancellationToken)
    {
        var total = await dbContext.CertificateTemplates.AsNoTracking().CountAsync(cancellationToken);
        var defaults = await dbContext.CertificateTemplates.AsNoTracking().CountAsync(t => t.IsDefault, cancellationToken);
        return Ok(new { total, defaults, active = total });
    }

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var templates = await dbContext.CertificateTemplates.AsNoTracking()
            .OrderByDescending(t => t.IsDefault).ThenBy(t => t.Name)
            .ToListAsync(cancellationToken);
        return Ok(templates.Select(ToResponse));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var template = await dbContext.CertificateTemplates.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        return template is null ? NotFound() : Ok(ToResponse(template));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] TemplateRequest request, CancellationToken cancellationToken)
    {
        var template = new CertificateTemplate { Id = Guid.NewGuid() };
        Apply(template, request);
        if (request.IsDefault) await ClearDefaultAsync(cancellationToken);
        template.IsDefault = request.IsDefault || !await dbContext.CertificateTemplates.AnyAsync(cancellationToken);
        template.Version = 1;
        dbContext.CertificateTemplates.Add(template);
        await dbContext.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = template.Id }, ToResponse(template));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] TemplateRequest request, CancellationToken cancellationToken)
    {
        var template = await dbContext.CertificateTemplates.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (template is null) return NotFound();
        
        // Create new version if significant changes
        var isSignificantChange = template.Heading != (request.Heading ?? template.Heading) ||
            template.Subheading != request.Subheading ||
            template.TemplateDesignJson != (request.TemplateDesignJson ?? template.TemplateDesignJson) ||
            template.BackgroundColor != (request.BackgroundColor ?? template.BackgroundColor) ||
            template.BorderColor != (request.BorderColor ?? template.BorderColor) ||
            template.BorderWidth != (request.BorderWidth is > 0 and <= 20 ? request.BorderWidth : template.BorderWidth);

        if (isSignificantChange)
        {
            // Create new version
            var newTemplate = new CertificateTemplate { Id = Guid.NewGuid() };
            Apply(newTemplate, request);
            newTemplate.Version = template.Version + 1;
            newTemplate.PreviousVersionId = template.Id;
            newTemplate.IsDefault = request.IsDefault;
            
            if (request.IsDefault) await ClearDefaultAsync(cancellationToken);
            
            dbContext.CertificateTemplates.Add(newTemplate);
            await dbContext.SaveChangesAsync(cancellationToken);
            return CreatedAtAction(nameof(Get), new { id = newTemplate.Id }, ToResponse(newTemplate));
        }
        
        Apply(template, request);
        if (request.IsDefault) await ClearDefaultAsync(cancellationToken);
        template.IsDefault = request.IsDefault;
        template.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(template));
    }

    [HttpGet("{id:guid}/history")]
    public async Task<IActionResult> GetHistory(Guid id, CancellationToken cancellationToken)
    {
        var template = await dbContext.CertificateTemplates.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (template is null) return NotFound();

        var history = new List<dynamic>();
        var current = template;
        while (current != null)
        {
            history.Add(new
            {
                current.Id,
                current.Name,
                current.Version,
                current.Language,
                current.IsRtl,
                current.CreatedAtUtc,
                current.UpdatedAtUtc,
                current.IsDefault
            });
            if (current.PreviousVersionId is Guid prevId)
            {
                current = await dbContext.CertificateTemplates.AsNoTracking()
                    .FirstOrDefaultAsync(t => t.Id == prevId, cancellationToken);
            }
            else
            {
                current = null;
            }
        }
        return Ok(history.OrderByDescending(h => h.Version).ToList());
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var template = await dbContext.CertificateTemplates.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (template is null) return NotFound();
        var inUse = await dbContext.CourseCertificates.AnyAsync(c => c.TemplateId == id, cancellationToken);
        if (inUse) return Conflict(new ProblemDetails { Status = 409, Title = "Template is in use by issued certificates and cannot be deleted." });
        dbContext.CertificateTemplates.Remove(template);
        await dbContext.SaveChangesAsync(cancellationToken);
        if (template.IsDefault)
        {
            var fallback = await dbContext.CertificateTemplates.FirstOrDefaultAsync(cancellationToken);
            if (fallback is not null) { fallback.IsDefault = true; await dbContext.SaveChangesAsync(cancellationToken); }
        }
        return NoContent();
    }

    [HttpPost("{id:guid}/default")]
    public async Task<IActionResult> SetDefault(Guid id, CancellationToken cancellationToken)
    {
        var template = await dbContext.CertificateTemplates.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (template is null) return NotFound();
        await ClearDefaultAsync(cancellationToken);
        template.IsDefault = true;
        template.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return Ok(ToResponse(template));
    }

    private async Task ClearDefaultAsync(CancellationToken cancellationToken)
    {
        var defaults = await dbContext.CertificateTemplates.Where(t => t.IsDefault).ToListAsync(cancellationToken);
        foreach (var item in defaults) item.IsDefault = false;
    }

    private static void Apply(CertificateTemplate template, TemplateRequest request)
    {
        template.Name = request.Name.Trim();
        template.AcademyLogo = request.AcademyLogo;
        template.Heading = string.IsNullOrWhiteSpace(request.Heading) ? "Certificate of Completion" : request.Heading.Trim();
        template.HeadingFa = request.HeadingFa;
        template.HeadingPs = request.HeadingPs;
        template.Subheading = request.Subheading;
        template.SubheadingFa = request.SubheadingFa;
        template.SubheadingPs = request.SubheadingPs;
        template.InstructorDetails = request.InstructorDetails;
        template.InstructorDetailsFa = request.InstructorDetailsFa;
        template.InstructorDetailsPs = request.InstructorDetailsPs;
        template.Language = request.Language ?? "en";
        template.IsRtl = request.IsRtl ?? (request.Language is "fa" or "ps");
        template.TemplateDesignJson = request.TemplateDesignJson ?? "{}";
        template.StudentNamePlacement = request.StudentNamePlacement ?? "center";
        template.CourseTitlePlacement = request.CourseTitlePlacement ?? "center";
        template.CompletionDatePlacement = request.CompletionDatePlacement ?? "bottom";
        template.CertificateNumberPlacement = request.CertificateNumberPlacement ?? "bottom-right";
        template.SignatureFieldsJson = request.SignatureFieldsJson ?? "[]";
        template.QrPlacement = request.QrPlacement ?? "bottom-right";
        template.BackgroundColor = request.BackgroundColor ?? "#ffffff";
        template.BorderColor = request.BorderColor ?? "#0b3d91";
        template.BorderWidth = request.BorderWidth is > 0 and <= 20 ? request.BorderWidth : 2;
    }

    private static object ToResponse(CertificateTemplate t) => new
    {
        t.Id,
        t.Name,
        t.AcademyLogo,
        t.Heading,
        t.HeadingFa,
        t.HeadingPs,
        t.Subheading,
        t.SubheadingFa,
        t.SubheadingPs,
        t.InstructorDetails,
        t.InstructorDetailsFa,
        t.InstructorDetailsPs,
        t.Language,
        t.IsRtl,
        t.TemplateDesignJson,
        t.StudentNamePlacement,
        t.CourseTitlePlacement,
        t.CompletionDatePlacement,
        t.CertificateNumberPlacement,
        t.SignatureFieldsJson,
        t.QrPlacement,
        t.BackgroundColor,
        t.BorderColor,
        t.BorderWidth,
        t.IsDefault,
        t.Version,
        t.PreviousVersionId,
        t.CreatedAtUtc,
        t.UpdatedAtUtc
    };

    public sealed record TemplateRequest(
        string Name,
        string? AcademyLogo,
        string? Heading,
        string? HeadingFa,
        string? HeadingPs,
        string? Subheading,
        string? SubheadingFa,
        string? SubheadingPs,
        string? InstructorDetails,
        string? InstructorDetailsFa,
        string? InstructorDetailsPs,
        string? Language,
        bool? IsRtl,
        string? TemplateDesignJson,
        string? StudentNamePlacement,
        string? CourseTitlePlacement,
        string? CompletionDatePlacement,
        string? CertificateNumberPlacement,
        string? SignatureFieldsJson,
        string? QrPlacement,
        string? BackgroundColor,
        string? BorderColor,
        int BorderWidth,
        bool IsDefault);
}