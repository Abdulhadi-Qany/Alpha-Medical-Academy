using AlphaMedicalAcademy.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using AlphaMedicalAcademy.Server.Services.Notifications;
using System.Text.Json;

namespace AlphaMedicalAcademy.Server.Services.Instructor;

public sealed class InstructorApplicationService(
    ApplicationDbContext dbContext,
    UserManager<ApplicationUser> userManager,
    INotificationService notifications)
{
    public async Task<InstructorApplication> SaveDraftAsync(Guid userId, InstructorApplicationDraftInput input, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(userId.ToString())
            ?? throw new InvalidOperationException("Applicant account not found.");

        var application = await dbContext.InstructorApplications
            .FirstOrDefaultAsync(a => a.UserId == userId &&
                a.Status != InstructorApplicationStatus.Approved &&
                a.Status != InstructorApplicationStatus.Rejected &&
                a.Status != InstructorApplicationStatus.Withdrawn, cancellationToken);

        if (application is null)
        {
            application = new InstructorApplication
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                ApplicationReference = $"IMA-{Guid.NewGuid():N}".ToUpperInvariant()[..16],
                FirstName = input.FirstName?.Trim() ?? user.FirstName,
                LastName = input.LastName?.Trim() ?? user.LastName,
                Email = input.Email?.Trim() ?? user.Email ?? string.Empty,
                PhoneNumber = input.PhoneNumber?.Trim() ?? user.PhoneNumber ?? string.Empty,
                CredentialsSummary = input.CredentialsSummary?.Trim() ?? string.Empty,
                EducationJson = input.EducationJson,
                ExperienceJson = input.ExperienceJson,
                CertificationsJson = input.CertificationsJson,
                SpecializationsJson = input.SpecializationsJson,
                TeachingPhilosophy = input.TeachingPhilosophy?.Trim(),
                PortfolioUrl = input.PortfolioUrl?.Trim(),
                LinkedInUrl = input.LinkedInUrl?.Trim(),
                ResearchGateUrl = input.ResearchGateUrl?.Trim(),
                GoogleScholarUrl = input.GoogleScholarUrl?.Trim(),
                DraftDataJson = JsonSerializer.Serialize(input),
                Status = InstructorApplicationStatus.Draft,
                RevisionNumber = 1,
                ConcurrencyStamp = Guid.NewGuid().ToString("N")
            };
            dbContext.InstructorApplications.Add(application);
        }
        else
        {
            if (application.Status is InstructorApplicationStatus.Submitted or
                InstructorApplicationStatus.UnderInitialReview or
                InstructorApplicationStatus.UnderCredentialVerification or
                InstructorApplicationStatus.UnderReview)
                throw new InvalidOperationException("Submitted applications cannot be edited directly.");

            application.FirstName = input.FirstName?.Trim() ?? application.FirstName;
            application.LastName = input.LastName?.Trim() ?? application.LastName;
            application.Email = input.Email?.Trim() ?? application.Email;
            application.PhoneNumber = input.PhoneNumber?.Trim() ?? application.PhoneNumber;
            application.CredentialsSummary = input.CredentialsSummary?.Trim() ?? application.CredentialsSummary;
            application.EducationJson = input.EducationJson;
            application.ExperienceJson = input.ExperienceJson;
            application.CertificationsJson = input.CertificationsJson;
            application.SpecializationsJson = input.SpecializationsJson;
            application.TeachingPhilosophy = input.TeachingPhilosophy?.Trim();
            application.PortfolioUrl = input.PortfolioUrl?.Trim();
            application.LinkedInUrl = input.LinkedInUrl?.Trim();
            application.ResearchGateUrl = input.ResearchGateUrl?.Trim();
            application.GoogleScholarUrl = input.GoogleScholarUrl?.Trim();
            application.DraftDataJson = JsonSerializer.Serialize(input);
            application.Status = application.Status == InstructorApplicationStatus.Draft
                ? InstructorApplicationStatus.Draft
                : application.Status;
            application.UpdatedAtUtc = DateTimeOffset.UtcNow;
            application.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        return application;
    }

    public async Task<InstructorApplication> SubmitAsync(Guid userId, InstructorApplicationSubmitInput input, CancellationToken cancellationToken)
    {
        var application = await dbContext.InstructorApplications
            .Include(a => a.Documents)
            .Include(a => a.ConsentRecords)
            .FirstOrDefaultAsync(a => a.UserId == userId &&
                a.Status != InstructorApplicationStatus.Approved &&
                a.Status != InstructorApplicationStatus.Rejected &&
                a.Status != InstructorApplicationStatus.Withdrawn, cancellationToken)
            ?? throw new InvalidOperationException("No active application draft was found.");

        if (application.Status is InstructorApplicationStatus.Submitted or
            InstructorApplicationStatus.UnderInitialReview or
            InstructorApplicationStatus.UnderCredentialVerification or
            InstructorApplicationStatus.UnderReview)
            throw new InvalidOperationException("This application has already been submitted.");

        if (application.CredentialsSummary.Length < 20)
            throw new InvalidOperationException("Credentials and teaching experience are required.");
        if (!input.AccuracyAccepted || !input.CredentialsBelongToApplicant || !input.VerificationAccepted ||
            !input.InstructorPolicyAccepted || !input.PrivacyAccepted)
            throw new InvalidOperationException("All required declarations must be accepted.");
        if (!application.Documents.Any(document => document.DocumentType == "Curriculum Vitae"))
            throw new InvalidOperationException("A Curriculum Vitae / Resume is required.");

        application.Status = InstructorApplicationStatus.Submitted;
        application.SubmittedAtUtc = DateTimeOffset.UtcNow;
        application.ResubmittedAtUtc =
            application.RevisionNumber > 1 ? application.SubmittedAtUtc : null;
        application.ReviewStage = "Submitted for initial review";
        application.UpdatedAtUtc = DateTimeOffset.UtcNow;
        application.ConcurrencyStamp = Guid.NewGuid().ToString("N");

        application.Revisions.Add(new InstructorApplicationRevision
        {
            Id = Guid.NewGuid(),
            ApplicationId = application.Id,
            RevisionNumber = application.RevisionNumber,
            SnapshotJson = application.DraftDataJson ?? "{}",
            CreatedByUserId = userId,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });

        foreach (var consent in input.Consents)
        {
            application.ConsentRecords.Add(new ApplicationConsentRecord
            {
                Id = Guid.NewGuid(),
                ApplicationId = application.Id,
                PolicyType = consent.PolicyType,
                PolicyVersion = consent.PolicyVersion,
                Accepted = consent.Accepted,
                AcceptedAtUtc = DateTimeOffset.UtcNow,
                IpAddress = null
            });
        }

        application.ReviewActions.Add(new InstructorApplicationReviewAction
        {
            Id = Guid.NewGuid(),
            ApplicationId = application.Id,
            ActorUserId = userId,
            ActionType = application.RevisionNumber > 1
                ? InstructorApplicationReviewActionType.Resubmitted
                : InstructorApplicationReviewActionType.Submitted,
            Message = "Instructor application submitted.",
            VisibleToApplicant = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });

        await dbContext.SaveChangesAsync(cancellationToken);
        await notifications.NotifyAsync(userId, NotificationCategory.Other,
            "Instructor application submitted",
            $"Your application {application.ApplicationReference} was submitted successfully.",
            link: "/instructor/application/status",
            type: "InstructorApplicationSubmitted",
            channels: [NotificationChannel.InApp], cancellationToken: cancellationToken);
        return application;
    }

    public async Task<InstructorApplication?> GetMineAsync(Guid userId, CancellationToken cancellationToken)
        => await dbContext.InstructorApplications
            .Include(a => a.Documents)
            .Include(a => a.ConsentRecords)
            .Include(a => a.ReviewActions.Where(action => action.VisibleToApplicant))
            .Include(a => a.Revisions)
            .Include(a => a.Credentials)
            .FirstOrDefaultAsync(a => a.UserId == userId, cancellationToken);

    public async Task<InstructorApplication> RequestResubmissionAsync(Guid applicationId, Guid actorUserId, string message,
        string? requestedChangesJson, CancellationToken cancellationToken)
    {
        var application = await dbContext.InstructorApplications.FirstOrDefaultAsync(a => a.Id == applicationId, cancellationToken)
            ?? throw new InvalidOperationException("Application not found.");
        if (application.Status == InstructorApplicationStatus.Withdrawn ||
            application.Status == InstructorApplicationStatus.Approved ||
            application.Status == InstructorApplicationStatus.Rejected)
            throw new InvalidOperationException("This application cannot receive a correction request.");

        application.Status = InstructorApplicationStatus.AdditionalInformationRequired;
        application.ReviewStage = "Additional information required";
        application.AssignedReviewerUserId = actorUserId;
        application.UpdatedAtUtc = DateTimeOffset.UtcNow;
        application.RevisionNumber = Math.Max(1, application.RevisionNumber);
        application.ReviewActions.Add(new InstructorApplicationReviewAction
        {
            Id = Guid.NewGuid(),
            ApplicationId = application.Id,
            ActorUserId = actorUserId,
            ActionType = InstructorApplicationReviewActionType.AdditionalInformationRequested,
            Message = message,
            RequestedChangesJson = requestedChangesJson,
            VisibleToApplicant = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        if (application.UserId.HasValue)
        {
            await notifications.NotifyAsync(application.UserId.Value, NotificationCategory.Other,
                "Additional information requested",
                $"Additional information is required for application {application.ApplicationReference}.",
                link: "/instructor/application/status",
                type: "InstructorApplicationInformationRequired",
                channels: [NotificationChannel.InApp], cancellationToken: cancellationToken);
        }
        return application;
    }

    public async Task<InstructorApplication> ResubmitAsync(Guid userId, Guid applicationId, CancellationToken cancellationToken)
    {
        var application = await dbContext.InstructorApplications
            .Include(a => a.Documents)
            .FirstOrDefaultAsync(a => a.Id == applicationId && a.UserId == userId, cancellationToken)
            ?? throw new InvalidOperationException("Application not found or access denied.");
        if (application.Status != InstructorApplicationStatus.AdditionalInformationRequired &&
            application.Status != InstructorApplicationStatus.ResubmissionRequired)
            throw new InvalidOperationException("This application is not awaiting resubmission.");

        application.RevisionNumber++;
        application.Status = InstructorApplicationStatus.Submitted;
        application.ResubmittedAtUtc = DateTimeOffset.UtcNow;
        application.ReviewStage = "Resubmitted for review";
        application.UpdatedAtUtc = DateTimeOffset.UtcNow;
        application.ConcurrencyStamp = Guid.NewGuid().ToString("N");
        application.Revisions.Add(new InstructorApplicationRevision
        {
            Id = Guid.NewGuid(),
            ApplicationId = application.Id,
            RevisionNumber = application.RevisionNumber,
            SnapshotJson = application.DraftDataJson ?? "{}",
            CreatedByUserId = userId,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        application.ReviewActions.Add(new InstructorApplicationReviewAction
        {
            Id = Guid.NewGuid(),
            ApplicationId = application.Id,
            ActorUserId = userId,
            ActionType = InstructorApplicationReviewActionType.Resubmitted,
            Message = "Applicant resubmitted corrected application information.",
            VisibleToApplicant = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return application;
    }

    public async Task<InstructorApplication> WithdrawAsync(Guid userId, Guid applicationId, CancellationToken cancellationToken)
    {
        var application = await dbContext.InstructorApplications
            .FirstOrDefaultAsync(a => a.Id == applicationId && a.UserId == userId, cancellationToken)
            ?? throw new InvalidOperationException("Application not found or access denied.");
        if (application.Status == InstructorApplicationStatus.Approved)
            throw new InvalidOperationException("An approved application cannot be withdrawn.");
        if (application.Status == InstructorApplicationStatus.Withdrawn)
            return application;

        application.Status = InstructorApplicationStatus.Withdrawn;
        application.WithdrawnAtUtc = DateTimeOffset.UtcNow;
        application.ReviewStage = "Withdrawn by applicant";
        application.UpdatedAtUtc = DateTimeOffset.UtcNow;
        application.ReviewActions.Add(new InstructorApplicationReviewAction
        {
            Id = Guid.NewGuid(),
            ApplicationId = application.Id,
            ActorUserId = userId,
            ActionType = InstructorApplicationReviewActionType.Withdrawn,
            Message = "Applicant withdrew the application.",
            VisibleToApplicant = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return application;
    }

    public async Task<InstructorApplication> SubmitAsync(Guid userId, InstructorApplicationInput input, CancellationToken cancellationToken)
    {
        var existing = await dbContext.InstructorApplications
            .FirstOrDefaultAsync(a => a.UserId == userId, cancellationToken);
        if (existing is not null)
            throw new InvalidOperationException("You have already submitted an instructor application.");

        var application = new InstructorApplication
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            FirstName = input.FirstName.Trim(),
            LastName = input.LastName.Trim(),
            Email = input.Email.Trim(),
            PhoneNumber = input.PhoneNumber?.Trim() ?? string.Empty,
            CredentialsSummary = input.CredentialsSummary.Trim(),
            EducationJson = input.EducationJson,
            ExperienceJson = input.ExperienceJson,
            CertificationsJson = input.CertificationsJson,
            SpecializationsJson = input.SpecializationsJson,
            TeachingPhilosophy = input.TeachingPhilosophy?.Trim(),
            PortfolioUrl = input.PortfolioUrl?.Trim(),
            LinkedInUrl = input.LinkedInUrl?.Trim(),
            ResearchGateUrl = input.ResearchGateUrl?.Trim(),
            GoogleScholarUrl = input.GoogleScholarUrl?.Trim(),
            Status = InstructorApplicationStatus.Pending,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        dbContext.InstructorApplications.Add(application);
        await dbContext.SaveChangesAsync(cancellationToken);
        return application;
    }

    public async Task<InstructorApplication?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken)
        => await dbContext.InstructorApplications
            .Include(a => a.User)
            .Include(a => a.ReviewedBy)
            .FirstOrDefaultAsync(a => a.UserId == userId, cancellationToken);

    public async Task<InstructorApplication?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
        => await dbContext.InstructorApplications
            .Include(a => a.User)
            .Include(a => a.ReviewedBy)
            .Include(a => a.AssignedReviewer)
            .Include(a => a.Documents)
            .Include(a => a.Credentials)
            .Include(a => a.ReviewActions)
            .Include(a => a.Revisions)
            .Include(a => a.ConsentRecords)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public async Task<List<InstructorApplication>> ListAsync(InstructorApplicationListFilter filter, CancellationToken cancellationToken)
    {
        var query = dbContext.InstructorApplications
            .Include(a => a.User)
            .Include(a => a.ReviewedBy)
            .AsQueryable();

        if (filter.Status.HasValue) query = query.Where(a => a.Status == filter.Status.Value);
        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(a => a.FirstName.Contains(filter.Search!) || a.LastName.Contains(filter.Search!) || a.Email.Contains(filter.Search!));

        return await query
            .OrderByDescending(a => a.CreatedAtUtc)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountAsync(InstructorApplicationListFilter filter, CancellationToken cancellationToken)
    {
        var query = dbContext.InstructorApplications.AsQueryable();

        if (filter.Status.HasValue) query = query.Where(a => a.Status == filter.Status.Value);
        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(a => a.FirstName.Contains(filter.Search!) || a.LastName.Contains(filter.Search!) || a.Email.Contains(filter.Search!));

        return await query.CountAsync(cancellationToken);
    }

    public async Task<InstructorApplication> ReviewAsync(Guid applicationId, Guid reviewerId, InstructorApplicationReviewInput input, CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var application = await dbContext.InstructorApplications
            .Include(a => a.Credentials)
            .FirstOrDefaultAsync(a => a.Id == applicationId, cancellationToken)
            ?? throw new InvalidOperationException("Application not found.");

        if (application.Status is InstructorApplicationStatus.Approved or InstructorApplicationStatus.Rejected)
            throw new InvalidOperationException("This application has already been reviewed.");
        if (input.Approve && application.Credentials.Any(c =>
            c.Status != InstructorCredentialVerificationStatus.Verified &&
            c.Status != InstructorCredentialVerificationStatus.Expired))
            throw new InvalidOperationException("All submitted credentials must be verified or explicitly exempted before approval.");

        application.Status = input.Approve ? InstructorApplicationStatus.Approved : InstructorApplicationStatus.Rejected;
        application.ReviewNotes = input.Notes?.Trim();
        application.ReviewedByUserId = reviewerId;
        application.ReviewedAtUtc = DateTimeOffset.UtcNow;
        application.UpdatedAtUtc = DateTimeOffset.UtcNow;

        if (input.Approve)
        {
            if (!application.UserId.HasValue)
                throw new InvalidOperationException("The applicant account is required before approval.");
            var user = await userManager.FindByIdAsync(application.UserId.Value.ToString())
                ?? throw new InvalidOperationException("The applicant account was not found.");
            if (!await userManager.IsInRoleAsync(user, "Instructor"))
            {
                var roleResult = await userManager.AddToRoleAsync(user, "Instructor");
                if (!roleResult.Succeeded)
                    throw new InvalidOperationException(string.Join(" ", roleResult.Errors.Select(error => error.Description)));
            }
            user.IsSuspended = false;
            var updateResult = await userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
                throw new InvalidOperationException(string.Join(" ", updateResult.Errors.Select(error => error.Description)));

            var profile = await dbContext.InstructorProfiles
                .FirstOrDefaultAsync(p => p.UserId == application.UserId, cancellationToken);
            if (profile is null)
            {
                profile = new InstructorProfile
                {
                    Id = Guid.NewGuid(),
                    UserId = application.UserId!.Value,
                    Name = $"{application.FirstName} {application.LastName}",
                    Slug = GenerateSlug($"{application.FirstName} {application.LastName}", dbContext),
                    Headline = input.Headline?.Trim() ?? "Instructor",
                    Bio = input.Bio?.Trim() ?? string.Empty,
                    Department = input.Department?.Trim() ?? string.Empty,
                    SpecialtiesJson = input.SpecialtiesJson,
                    Status = InstructorStatus.Active,
                    IsPublished = true,
                    AcceptsStudents = true,
                    RevenueShareType = RevenueShareType.Percentage,
                    RevenueShareValue = 30m,
                    RevenueShareCurrency = "USD",
                    CreatedAtUtc = DateTimeOffset.UtcNow,
                    UpdatedAtUtc = DateTimeOffset.UtcNow
                };
                dbContext.InstructorProfiles.Add(profile);
            }
            else
            {
                profile.Status = InstructorStatus.Active;
                profile.UpdatedAtUtc = DateTimeOffset.UtcNow;
            }

            if (!await dbContext.InstructorOnboardings.AnyAsync(o => o.ApplicationId == application.Id, cancellationToken))
            {
                var onboarding = CreateOnboarding(application.Id, profile.Id);
                dbContext.InstructorOnboardings.Add(onboarding);
            }

            application.ReviewActions.Add(new InstructorApplicationReviewAction
            {
                Id = Guid.NewGuid(),
                ApplicationId = application.Id,
                ActorUserId = reviewerId,
                ActionType = InstructorApplicationReviewActionType.Approved,
                Message = "Application approved and instructor account activated.",
                VisibleToApplicant = true,
                CreatedAtUtc = DateTimeOffset.UtcNow
            });

            await notifications.NotifyAsync(application.UserId.Value, NotificationCategory.Account,
                "Instructor application approved",
                $"Your application {application.ApplicationReference} was approved.",
                link: "/instructor/dashboard",
                type: "InstructorApplicationApproved",
                channels: [NotificationChannel.InApp], cancellationToken: cancellationToken);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(input.Notes))
                throw new InvalidOperationException("A rejection reason is required.");
            application.ReviewActions.Add(new InstructorApplicationReviewAction
            {
                Id = Guid.NewGuid(),
                ApplicationId = application.Id,
                ActorUserId = reviewerId,
                ActionType = InstructorApplicationReviewActionType.Rejected,
                Message = input.Notes.Trim(),
                VisibleToApplicant = true,
                CreatedAtUtc = DateTimeOffset.UtcNow
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return application;
    }

    public async Task<InstructorApplication> StartReviewAsync(Guid applicationId, Guid reviewerId, CancellationToken cancellationToken)
    {
        var application = await dbContext.InstructorApplications.FirstOrDefaultAsync(a => a.Id == applicationId, cancellationToken)
            ?? throw new InvalidOperationException("Application not found.");
        if (application.Status is InstructorApplicationStatus.Approved or InstructorApplicationStatus.Rejected or InstructorApplicationStatus.Withdrawn)
            throw new InvalidOperationException("This application cannot be started.");

        application.Status = InstructorApplicationStatus.UnderInitialReview;
        application.AssignedReviewerUserId = reviewerId;
        application.ReviewStage = "Initial application review";
        application.UpdatedAtUtc = DateTimeOffset.UtcNow;
        application.ReviewActions.Add(new InstructorApplicationReviewAction
        {
            Id = Guid.NewGuid(),
            ApplicationId = application.Id,
            ActorUserId = reviewerId,
            ActionType = InstructorApplicationReviewActionType.ReviewStarted,
            Message = "Initial application review started.",
            VisibleToApplicant = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return application;
    }

    public async Task<InstructorApplication> AssignReviewerAsync(Guid applicationId, Guid reviewerId, Guid actorUserId, CancellationToken cancellationToken)
    {
        var application = await dbContext.InstructorApplications.FirstOrDefaultAsync(a => a.Id == applicationId, cancellationToken)
            ?? throw new InvalidOperationException("Application not found.");
        application.AssignedReviewerUserId = reviewerId;
        application.UpdatedAtUtc = DateTimeOffset.UtcNow;
        application.ReviewActions.Add(new InstructorApplicationReviewAction
        {
            Id = Guid.NewGuid(),
            ApplicationId = application.Id,
            ActorUserId = actorUserId,
            ActionType = InstructorApplicationReviewActionType.ReviewerAssigned,
            Target = reviewerId.ToString(),
            VisibleToApplicant = false,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return application;
    }

    public async Task<InstructorApplicationCredential> VerifyCredentialAsync(
        Guid applicationId,
        Guid credentialId,
        Guid reviewerId,
        InstructorCredentialVerificationInput input,
        CancellationToken cancellationToken)
    {
        var credential = await dbContext.InstructorApplicationCredentials
            .FirstOrDefaultAsync(c => c.Id == credentialId && c.ApplicationId == applicationId, cancellationToken)
            ?? throw new InvalidOperationException("Credential not found.");
        if (!Enum.TryParse<InstructorCredentialVerificationStatus>(input.Status, true, out var status))
            throw new InvalidOperationException("Invalid credential verification status.");

        credential.Status = status;
        credential.VerificationMethod = input.VerificationMethod?.Trim();
        credential.VerificationReference = input.VerificationReference?.Trim();
        credential.VerificationEvidence = input.VerificationEvidence?.Trim();
        credential.Explanation = input.Explanation?.Trim();
        credential.ReviewedByUserId = reviewerId;
        credential.ReviewedAtUtc = DateTimeOffset.UtcNow;

        var application = await dbContext.InstructorApplications
            .FirstAsync(a => a.Id == applicationId, cancellationToken);
        application.Status = InstructorApplicationStatus.UnderCredentialVerification;
        application.ReviewStage = "Credential verification";
        application.UpdatedAtUtc = DateTimeOffset.UtcNow;
        application.ReviewActions.Add(new InstructorApplicationReviewAction
        {
            Id = Guid.NewGuid(),
            ApplicationId = application.Id,
            ActorUserId = reviewerId,
            ActionType = status == InstructorCredentialVerificationStatus.Verified
                ? InstructorApplicationReviewActionType.CredentialVerified
                : InstructorApplicationReviewActionType.CredentialRejected,
            Target = credential.Title,
            Message = input.Explanation?.Trim(),
            VisibleToApplicant = true,
            CreatedAtUtc = DateTimeOffset.UtcNow
        });
        await dbContext.SaveChangesAsync(cancellationToken);
        return credential;
    }

    public async Task<InstructorApplicationDocument> AddDocumentAsync(
        Guid applicationId,
        Guid applicantUserId,
        InstructorApplicationDocumentInput input,
        CancellationToken cancellationToken)
    {
        var application = await dbContext.InstructorApplications
            .Include(a => a.Documents)
            .FirstOrDefaultAsync(a => a.Id == applicationId && a.UserId == applicantUserId, cancellationToken)
            ?? throw new InvalidOperationException("Application not found or access denied.");

        if (application.Status is InstructorApplicationStatus.Approved or InstructorApplicationStatus.Rejected or
            InstructorApplicationStatus.Withdrawn)
            throw new InvalidOperationException("Documents cannot be added to this application.");

        var document = new InstructorApplicationDocument
        {
            Id = Guid.NewGuid(),
            ApplicationId = application.Id,
            DocumentType = input.DocumentType.Trim(),
            DisplayName = input.DisplayName.Trim(),
            OriginalFileName = input.OriginalFileName.Trim(),
            StorageKey = input.StorageKey,
            ContentType = input.ContentType,
            FileSizeBytes = input.FileSizeBytes,
            Status = InstructorApplicationDocumentStatus.Submitted,
            UploadedAtUtc = DateTimeOffset.UtcNow
        };
        dbContext.InstructorApplicationDocuments.Add(document);
        application.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return document;
    }

    public async Task<InstructorApplicationDocument> ReplaceDocumentAsync(
        Guid applicationId,
        Guid documentId,
        Guid applicantUserId,
        InstructorApplicationDocumentInput input,
        CancellationToken cancellationToken)
    {
        var application = await dbContext.InstructorApplications
            .Include(a => a.Documents)
            .FirstOrDefaultAsync(a => a.Id == applicationId && a.UserId == applicantUserId, cancellationToken)
            ?? throw new InvalidOperationException("Application not found or access denied.");
        var existing = application.Documents.FirstOrDefault(d => d.Id == documentId)
            ?? throw new InvalidOperationException("Document not found.");

        existing.Status = InstructorApplicationDocumentStatus.Submitted;
        existing.ReplacedAtUtc = DateTimeOffset.UtcNow;

        var replacement = new InstructorApplicationDocument
        {
            Id = Guid.NewGuid(),
            ApplicationId = application.Id,
            DocumentType = input.DocumentType.Trim(),
            DisplayName = input.DisplayName.Trim(),
            OriginalFileName = input.OriginalFileName.Trim(),
            StorageKey = input.StorageKey,
            ContentType = input.ContentType,
            FileSizeBytes = input.FileSizeBytes,
            Status = InstructorApplicationDocumentStatus.Submitted,
            UploadedAtUtc = DateTimeOffset.UtcNow
        };
        existing.ReplacedByDocumentId = replacement.Id;
        dbContext.InstructorApplicationDocuments.Add(replacement);
        application.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        return replacement;
    }

    private static InstructorOnboarding CreateOnboarding(Guid applicationId, Guid instructorProfileId)
    {
        var onboarding = new InstructorOnboarding
        {
            Id = Guid.NewGuid(),
            ApplicationId = applicationId,
            InstructorProfileId = instructorProfileId,
            IsCompleted = false,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };
        (string Key, string Title, string Description, bool Required, int Order)[] tasks =
        [
            ("confirm-profile", "Confirm professional profile", "Review your approved name, title and department.", true, 1),
            ("complete-photo", "Add profile image", "Upload or confirm a professional profile image.", false, 2),
            ("complete-bio", "Complete biography", "Describe your clinical and academic background.", true, 3),
            ("confirm-expertise", "Confirm expertise", "Review and confirm your teaching specialties.", true, 4),
            ("teaching-language", "Configure teaching language", "Select the languages you can teach in.", false, 5),
            ("instructor-policies", "Review instructor policies", "Read and accept the instructor operating policies.", true, 6),
            ("publishing-guidelines", "Review publishing guidelines", "Understand course quality and publication requirements.", true, 7),
            ("orientation", "Complete teaching orientation", "Review the orientation for instructors.", false, 8),
            ("notification-preferences", "Configure notifications", "Choose which teaching notifications you receive.", false, 9),
            ("course-guide", "Review course creation guide", "Learn the course and curriculum workflow.", true, 10),
            ("explore-dashboard", "Explore instructor dashboard", "Open the dashboard and review available workspace areas.", false, 11)
        ];
        foreach (var task in tasks)
        {
            onboarding.Tasks.Add(new InstructorOnboardingTask
            {
                Id = Guid.NewGuid(),
                OnboardingId = onboarding.Id,
                TaskKey = task.Key,
                Title = task.Title,
                Description = task.Description,
                IsRequired = task.Required,
                SortOrder = task.Order
            });
        }
        return onboarding;
    }

    private static string GenerateSlug(string name, ApplicationDbContext dbContext)
    {
        var baseSlug = name.ToLowerInvariant()
            .Replace(" ", "-")
            .Replace(".", "")
            .Replace("'", "")
            .Replace(",", "");
        var slug = baseSlug;
        var counter = 1;
        while (dbContext.InstructorProfiles.Any(p => p.Slug == slug))
        {
            slug = $"{baseSlug}-{counter}";
            counter++;
        }
        return slug;
    }
}

public sealed record InstructorApplicationInput(
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    string CredentialsSummary,
    string? EducationJson,
    string? ExperienceJson,
    string? CertificationsJson,
    string? SpecializationsJson,
    string? TeachingPhilosophy,
    string? PortfolioUrl,
    string? LinkedInUrl,
    string? ResearchGateUrl,
    string? GoogleScholarUrl);

public sealed record InstructorApplicationReviewInput(
    bool Approve,
    string? Notes,
    string? Headline,
    string? Bio,
    string? Department,
    string? SpecialtiesJson);

public sealed record InstructorApplicationListFilter(
    InstructorApplicationStatus? Status = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 20);

public sealed record InstructorApplicationDraftInput(
    string? FirstName,
    string? LastName,
    string? Email,
    string? PhoneNumber,
    string? CredentialsSummary,
    string? EducationJson,
    string? ExperienceJson,
    string? CertificationsJson,
    string? SpecializationsJson,
    string? TeachingPhilosophy,
    string? PortfolioUrl,
    string? LinkedInUrl,
    string? ResearchGateUrl,
    string? GoogleScholarUrl);

public sealed record ApplicationConsentInput(
    string PolicyType,
    string PolicyVersion,
    bool Accepted);

public sealed record InstructorApplicationSubmitInput(
    bool AccuracyAccepted,
    bool CredentialsBelongToApplicant,
    bool VerificationAccepted,
    bool InstructorPolicyAccepted,
    bool PrivacyAccepted,
    IReadOnlyList<ApplicationConsentInput> Consents);

public sealed record InstructorCredentialVerificationInput(
    string Status,
    string? VerificationMethod,
    string? VerificationReference,
    string? VerificationEvidence,
    string? Explanation);

public sealed record InstructorApplicationDocumentInput(
    string DocumentType,
    string DisplayName,
    string OriginalFileName,
    string StorageKey,
    string ContentType,
    long FileSizeBytes);