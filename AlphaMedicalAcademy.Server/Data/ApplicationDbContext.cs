using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<DemoNote> DemoNotes => Set<DemoNote>();

    public DbSet<Department> Departments => Set<Department>();

public DbSet<CourseCategory> CourseCategories => Set<CourseCategory>();

    public DbSet<CourseSubcategory> CourseSubcategories => Set<CourseSubcategory>();

    public DbSet<CourseAcademicProgram> CourseAcademicPrograms => Set<CourseAcademicProgram>();

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<CourseTag> CourseTags => Set<CourseTag>();

    public DbSet<TaxonomyAudit> TaxonomyAudits => Set<TaxonomyAudit>();

    public DbSet<TaxonomyMergeRecord> TaxonomyMergeRecords => Set<TaxonomyMergeRecord>();

    public DbSet<CourseTypeEntity> CourseTypes => Set<CourseTypeEntity>();

    public DbSet<Course> Courses => Set<Course>();

    public DbSet<CourseInstructor> CourseInstructors => Set<CourseInstructor>();

    public DbSet<CourseLearningObjective> CourseLearningObjectives => Set<CourseLearningObjective>();

    public DbSet<CoursePrerequisite> CoursePrerequisites => Set<CoursePrerequisite>();

    public DbSet<CourseWaitlist> CourseWaitlists => Set<CourseWaitlist>();

    public DbSet<CourseReview> CourseReviews => Set<CourseReview>();

    public DbSet<CourseStatusHistory> CourseStatusHistory => Set<CourseStatusHistory>();

    public DbSet<CourseCompletionSettings> CourseCompletionSettings => Set<CourseCompletionSettings>();

    public DbSet<CourseCurriculumItem> CourseCurriculumItems => Set<CourseCurriculumItem>();

    public DbSet<CourseCurriculumTopic> CourseCurriculumTopics => Set<CourseCurriculumTopic>();

    public DbSet<CourseCurriculumMilestone> CourseCurriculumMilestones => Set<CourseCurriculumMilestone>();

    public DbSet<SearchSynonym> SearchSynonyms => Set<SearchSynonym>();

    public DbSet<CourseFaq> CourseFaqs => Set<CourseFaq>();

    public DbSet<CourseRevision> CourseRevisions => Set<CourseRevision>();

    public DbSet<Enrollment> Enrollments => Set<Enrollment>();

    public DbSet<EnrollmentStatusHistory> EnrollmentStatusHistories => Set<EnrollmentStatusHistory>();

    public DbSet<CourseSection> CourseSections => Set<CourseSection>();

    public DbSet<CourseLesson> CourseLessons => Set<CourseLesson>();

    public DbSet<LessonResource> LessonResources => Set<LessonResource>();

public DbSet<LessonProgress> LessonProgress => Set<LessonProgress>();

    public DbSet<LessonAssessment> LessonAssessments => Set<LessonAssessment>();

    public DbSet<Exam> Exams => Set<Exam>();

    public DbSet<ExamQuestion> ExamQuestions => Set<ExamQuestion>();

    public DbSet<ExamAttempt> ExamAttempts => Set<ExamAttempt>();

    public DbSet<ExamAnswer> ExamAnswers => Set<ExamAnswer>();

    public DbSet<ExamAuditEvent> ExamAuditEvents => Set<ExamAuditEvent>();

    public DbSet<Quiz> Quizzes => Set<Quiz>();

    public DbSet<QuizQuestion> QuizQuestions => Set<QuizQuestion>();

    public DbSet<QuizAttempt> QuizAttempts => Set<QuizAttempt>();

    public DbSet<QuizAnswer> QuizAnswers => Set<QuizAnswer>();

    public DbSet<AssessmentQuestion> AssessmentQuestions => Set<AssessmentQuestion>();

    public DbSet<AssessmentOption> AssessmentOptions => Set<AssessmentOption>();

    public DbSet<AssessmentAttempt> AssessmentAttempts => Set<AssessmentAttempt>();

    public DbSet<AssessmentAnswer> AssessmentAnswers => Set<AssessmentAnswer>();

    public DbSet<QuestionCategory> QuestionCategories => Set<QuestionCategory>();

    public DbSet<QuestionTopic> QuestionTopics => Set<QuestionTopic>();

    public DbSet<QuestionTag> QuestionTags => Set<QuestionTag>();

    public DbSet<QuestionBankQuestion> QuestionBankQuestions => Set<QuestionBankQuestion>();

    public DbSet<QuestionBankOption> QuestionBankOptions => Set<QuestionBankOption>();

    public DbSet<QuestionBankQuestionVersion> QuestionBankQuestionVersions => Set<QuestionBankQuestionVersion>();

    public DbSet<LessonContentRevision> LessonContentRevisions => Set<LessonContentRevision>();

    public DbSet<LessonReview> LessonReviews => Set<LessonReview>();

    public DbSet<EducationalResource> EducationalResources => Set<EducationalResource>();

    public DbSet<ContentAccessRule> ContentAccessRules => Set<ContentAccessRule>();

    public DbSet<MedicalContentSource> MedicalContentSources => Set<MedicalContentSource>();

    public DbSet<LessonNote> LessonNotes => Set<LessonNote>();

    public DbSet<LessonBookmark> LessonBookmarks => Set<LessonBookmark>();

    public DbSet<LessonCompletion> LessonCompletions => Set<LessonCompletion>();

    public DbSet<LessonReference> LessonReferences => Set<LessonReference>();

    public DbSet<ResourceAudit> ResourceAudits => Set<ResourceAudit>();

    public DbSet<ExternalLinkValidation> ExternalLinkValidations => Set<ExternalLinkValidation>();

    public DbSet<Achievement> Achievements => Set<Achievement>();

    public DbSet<StudentAchievement> StudentAchievements => Set<StudentAchievement>();

    public DbSet<CourseCertificate> CourseCertificates => Set<CourseCertificate>();

    public DbSet<CertificateTemplate> CertificateTemplates => Set<CertificateTemplate>();

    public DbSet<CertificateEligibilityRule> CertificateEligibilityRules => Set<CertificateEligibilityRule>();

    public DbSet<CertificateVerificationLog> CertificateVerificationLogs => Set<CertificateVerificationLog>();

    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();

    public DbSet<CertificateApproval> CertificateApprovals => Set<CertificateApproval>();

    public DbSet<FeePayment> FeePayments => Set<FeePayment>();

    public DbSet<PaymentOrder> PaymentOrders => Set<PaymentOrder>();

    public DbSet<PaymentOrderItem> PaymentOrderItems => Set<PaymentOrderItem>();

    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();

    public DbSet<PaymentRefund> PaymentRefunds => Set<PaymentRefund>();

    public DbSet<PaymentWebhookEvent> PaymentWebhookEvents => Set<PaymentWebhookEvent>();

    public DbSet<UserMembership> UserMemberships => Set<UserMembership>();

    public DbSet<Subscription> Subscriptions => Set<Subscription>();

    public DbSet<SubscriptionInvoice> SubscriptionInvoices => Set<SubscriptionInvoice>();

    public DbSet<SubscriptionEvent> SubscriptionEvents => Set<SubscriptionEvent>();

    public DbSet<MembershipPlanCourse> MembershipPlanCourses => Set<MembershipPlanCourse>();

    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<CouponCourse> CouponCourses => Set<CouponCourse>();
    public DbSet<CouponCategory> CouponCategories => Set<CouponCategory>();
    public DbSet<CouponRedemption> CouponRedemptions => Set<CouponRedemption>();
    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<CampaignCourse> CampaignCourses => Set<CampaignCourse>();
    public DbSet<CampaignCategory> CampaignCategories => Set<CampaignCategory>();
    public DbSet<Scholarship> Scholarships => Set<Scholarship>();
    public DbSet<ScholarshipCourse> ScholarshipCourses => Set<ScholarshipCourse>();
    public DbSet<ScholarshipApplication> ScholarshipApplications => Set<ScholarshipApplication>();
    public DbSet<Organization> Organizations => Set<Organization>();
    public DbSet<OrganizationMember> OrganizationMembers => Set<OrganizationMember>();
public DbSet<OrganizationCourse> OrganizationCourses => Set<OrganizationCourse>();

    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<RefundLine> RefundLines => Set<RefundLine>();
    public DbSet<RefundPolicy> RefundPolicies => Set<RefundPolicy>();
    public DbSet<FinancialSettings> FinancialSettings => Set<FinancialSettings>();

    public DbSet<InstructorCourseAssignment> InstructorCourseAssignments => Set<InstructorCourseAssignment>();
    public DbSet<InstructorEarnings> InstructorEarnings => Set<InstructorEarnings>();
    public DbSet<InstructorPayout> InstructorPayouts => Set<InstructorPayout>();
    public DbSet<LiveClass> LiveClasses => Set<LiveClass>();
    public DbSet<LiveClassAttendee> LiveClassAttendees => Set<LiveClassAttendee>();
    public DbSet<LiveClassRegistration> LiveClassRegistrations => Set<LiveClassRegistration>();
    public DbSet<LiveClassRecording> LiveClassRecordings => Set<LiveClassRecording>();
    public DbSet<MeetingWebhookEvent> MeetingWebhookEvents => Set<MeetingWebhookEvent>();
    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<InstructorResource> InstructorResources => Set<InstructorResource>();

    public DbSet<CourseDiscussionPost> CourseDiscussionPosts => Set<CourseDiscussionPost>();

    public DbSet<CourseDiscussionReply> CourseDiscussionReplies => Set<CourseDiscussionReply>();

    public DbSet<CourseAssignment> CourseAssignments => Set<CourseAssignment>();

    public DbSet<AssignmentGroup> AssignmentGroups => Set<AssignmentGroup>();

    public DbSet<GroupMembership> GroupMemberships => Set<GroupMembership>();

    public DbSet<AssignmentSubmission> AssignmentSubmissions => Set<AssignmentSubmission>();

    public DbSet<AssignmentAttachment> AssignmentAttachments => Set<AssignmentAttachment>();

    public DbSet<CourseGradingConfig> CourseGradingConfigs => Set<CourseGradingConfig>();

    public DbSet<GradeCategory> GradeCategories => Set<GradeCategory>();

    public DbSet<ManualAssessment> ManualAssessments => Set<ManualAssessment>();

    public DbSet<ManualAssessmentScore> ManualAssessmentScores => Set<ManualAssessmentScore>();

    public DbSet<StudentCourseGrade> StudentCourseGrades => Set<StudentCourseGrade>();

    public DbSet<GradeAdjustmentAudit> GradeAdjustmentAudits => Set<GradeAdjustmentAudit>();

    public DbSet<AssessmentSnapshot> AssessmentSnapshots => Set<AssessmentSnapshot>();

    public DbSet<GradingRuleVersion> GradingRuleVersions => Set<GradingRuleVersion>();

    public DbSet<GradeModeration> GradeModerations => Set<GradeModeration>();

    public DbSet<CourseWishlistItem> CourseWishlistItems => Set<CourseWishlistItem>();

    public DbSet<InAppNotification> InAppNotifications => Set<InAppNotification>();

    public DbSet<ForumDiscussion> ForumDiscussions => Set<ForumDiscussion>();
    public DbSet<ForumReply> ForumReplies => Set<ForumReply>();
    public DbSet<ForumVote> ForumVotes => Set<ForumVote>();
    public DbSet<ForumAttachment> ForumAttachments => Set<ForumAttachment>();
    public DbSet<ForumReport> ForumReports => Set<ForumReport>();
    public DbSet<ForumModerationAction> ForumModerationActions => Set<ForumModerationAction>();
    public DbSet<ForumPostingSuspension> ForumPostingSuspensions => Set<ForumPostingSuspension>();

    public DbSet<MessageConversation> MessageConversations => Set<MessageConversation>();
    public DbSet<MessageParticipant> MessageParticipants => Set<MessageParticipant>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<MessageAttachment> MessageAttachments => Set<MessageAttachment>();
    public DbSet<MessageBlock> MessageBlocks => Set<MessageBlock>();
    public DbSet<MessageReport> MessageReports => Set<MessageReport>();

    public DbSet<NotificationDeliveryJob> NotificationDeliveryJobs => Set<NotificationDeliveryJob>();
    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();
    public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();
    public DbSet<EmailTemplateVersion> EmailTemplateVersions => Set<EmailTemplateVersion>();
    public DbSet<NotificationUnsubscribe> NotificationUnsubscribes => Set<NotificationUnsubscribe>();
    public DbSet<NotificationDigest> NotificationDigests => Set<NotificationDigest>();
    public DbSet<NotificationConsent> NotificationConsents => Set<NotificationConsent>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SiteSetting> SiteSettings => Set<SiteSetting>();
    public DbSet<NavigationItem> NavigationItems => Set<NavigationItem>();
    public DbSet<SiteAnnouncement> SiteAnnouncements => Set<SiteAnnouncement>();
    public DbSet<AiUsageRecord> AiUsageRecords => Set<AiUsageRecord>();

    public DbSet<WebhookEvent> WebhookEvents => Set<WebhookEvent>();
    public DbSet<FailedJob> FailedJobs => Set<FailedJob>();
    public DbSet<ContentProcessingFailure> ContentProcessingFailures => Set<ContentProcessingFailure>();
    public DbSet<SystemHealthCheck> SystemHealthChecks => Set<SystemHealthCheck>();
    public DbSet<PlatformSetting> PlatformSettings => Set<PlatformSetting>();

    public DbSet<VideoAsset> VideoAssets => Set<VideoAsset>();
    public DbSet<VideoUpload> VideoUploads => Set<VideoUpload>();
    public DbSet<LessonVideoMapping> LessonVideoMappings => Set<LessonVideoMapping>();
    public DbSet<VideoSubtitle> VideoSubtitles => Set<VideoSubtitle>();
    public DbSet<VideoTranscript> VideoTranscripts => Set<VideoTranscript>();
    public DbSet<VideoPlaybackSession> VideoPlaybackSessions => Set<VideoPlaybackSession>();
    public DbSet<VideoBookmark> VideoBookmarks => Set<VideoBookmark>();
    public DbSet<VideoProcessingEvent> VideoProcessingEvents => Set<VideoProcessingEvent>();

public DbSet<InstructorApplication> InstructorApplications => Set<InstructorApplication>();
    public DbSet<PasswordHistory> PasswordHistories => Set<PasswordHistory>();
    public DbSet<SecurityAuditEvent> SecurityAuditEvents => Set<SecurityAuditEvent>();
    public DbSet<EmailChangeRequest> EmailChangeRequests => Set<EmailChangeRequest>();

    public DbSet<ContentPage> ContentPages => Set<ContentPage>();

    public DbSet<AdminContentPage> AdminContentPages => Set<AdminContentPage>();

    public DbSet<AdminContentPageVersion> AdminContentPageVersions => Set<AdminContentPageVersion>();

    public DbSet<BlogPost> BlogPosts => Set<BlogPost>();

    public DbSet<Testimonial> Testimonials => Set<Testimonial>();

    public DbSet<MembershipPlan> MembershipPlans => Set<MembershipPlan>();

    public DbSet<InstructorProfile> InstructorProfiles => Set<InstructorProfile>();

    public DbSet<FaqItem> FaqItems => Set<FaqItem>();

    public DbSet<SiteStat> SiteStats => Set<SiteStat>();

    public DbSet<LearningBenefit> LearningBenefits => Set<LearningBenefit>();

    public DbSet<HowItWorksStep> HowItWorksSteps => Set<HowItWorksStep>();

    public DbSet<NewsletterSubscription> NewsletterSubscriptions => Set<NewsletterSubscription>();

    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(user => user.LastName).HasMaxLength(100).IsRequired();
            entity.HasIndex(user => user.Email).IsUnique();
        });

        builder.Entity<DemoNote>(entity =>
        {
            entity.HasKey(note => note.Id);
            entity.Property(note => note.Title).HasMaxLength(200).IsRequired();
            entity.Property(note => note.Content).HasMaxLength(10000).IsRequired();
            entity.Property(note => note.Tags).HasMaxLength(500);
            entity.HasIndex(note => note.OwnerId);
            entity.HasIndex(note => note.CreatedAtUtc);
            entity.HasOne(note => note.Owner).WithMany()
                .HasForeignKey(note => note.OwnerId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Department>(entity =>
        {
            entity.HasKey(department => department.Id);
            entity.Property(department => department.Name).HasMaxLength(100).IsRequired();
            entity.Property(department => department.Slug).HasMaxLength(120).IsRequired();
            entity.Property(department => department.Description).HasMaxLength(1000).IsRequired();
            entity.Property(department => department.ImageUrl).HasMaxLength(2048);
            entity.Property(department => department.ContactEmail).HasMaxLength(200);
            entity.Property(department => department.ContactPhone).HasMaxLength(50);
            entity.Property(department => department.OfficeLocation).HasMaxLength(200);
            entity.HasIndex(department => department.Name).IsUnique();
            entity.HasIndex(department => department.Slug).IsUnique();
            entity.HasOne(department => department.DepartmentHead).WithMany()
                .HasForeignKey(department => department.DepartmentHeadId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<CourseCategory>(entity =>
        {
            entity.HasKey(category => category.Id);
            entity.Property(category => category.Name).HasMaxLength(100).IsRequired();
            entity.Property(category => category.Slug).HasMaxLength(120).IsRequired();
            entity.Property(category => category.Description).HasMaxLength(1000).IsRequired();
            entity.Property(category => category.CategoryImageUrl).HasMaxLength(2048);
            entity.Property(category => category.MetaTitle).HasMaxLength(200);
            entity.Property(category => category.MetaDescription).HasMaxLength(500);
            entity.Property(category => category.MetaKeywords).HasMaxLength(500);
            entity.HasIndex(category => category.Name).IsUnique();
            entity.HasIndex(category => category.Slug).IsUnique();
            entity.HasOne(category => category.ParentCategory).WithMany(category => category.ChildCategories)
                .HasForeignKey(category => category.ParentCategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Course>(entity =>
        {
            entity.HasKey(course => course.Id);
            entity.Property(course => course.Title).HasMaxLength(180).IsRequired();
            entity.Property(course => course.Slug).HasMaxLength(180).IsRequired();
            entity.Property(course => course.ShortDescription).HasMaxLength(500).IsRequired();
            entity.Property(course => course.FullDescription).HasMaxLength(10000).IsRequired();
            entity.Property(course => course.ThumbnailUrl).HasMaxLength(2048);
            entity.Property(course => course.PromotionalVideoUrl).HasMaxLength(2048);
            entity.Property(course => course.Keywords).HasMaxLength(1000);
            entity.Property(course => course.Language).HasMaxLength(10).IsRequired();
            entity.Property(course => course.Price).HasPrecision(10, 2);
            entity.Property(course => course.DiscountPrice).HasPrecision(10, 2);
            entity.Property(course => course.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(course => course.Difficulty).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(course => course.Slug).IsUnique();
            entity.HasIndex(course => new { course.Status, course.CreatedAtUtc });
            entity.HasIndex(course => new { course.DepartmentId, course.Status });
            entity.HasIndex(course => new { course.CategoryId, course.Status });
            entity.HasIndex(course => new { course.Status, course.DiscountPrice });
            entity.HasIndex(course => new { course.Status, course.DurationMinutes });
            entity.HasIndex(course => new { course.Status, course.InstructorUserId });
            entity.HasIndex(course => new { course.Status, course.IsFeatured });
            entity.HasOne(course => course.Department).WithMany(department => department.Courses)
                .HasForeignKey(course => course.DepartmentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(course => course.Category).WithMany(category => category.Courses)
                .HasForeignKey(course => course.CategoryId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(course => course.Instructor).WithMany()
                .HasForeignKey(course => course.InstructorUserId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(course => course.Subcategory).WithMany(subcategory => subcategory.Courses)
                .HasForeignKey(course => course.SubcategoryId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(course => course.AcademicProgram).WithMany(program => program.Courses)
                .HasForeignKey(course => course.AcademicProgramId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(course => course.CourseType).WithMany(type => type.Courses)
                .HasForeignKey(course => course.CourseTypeEntityId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(course => course.ReviewedBy).WithMany()
                .HasForeignKey(course => course.ReviewedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<CourseSubcategory>(entity =>
        {
            entity.HasKey(subcategory => subcategory.Id);
            entity.Property(subcategory => subcategory.Name).HasMaxLength(100).IsRequired();
            entity.Property(subcategory => subcategory.Slug).HasMaxLength(120).IsRequired();
            entity.Property(subcategory => subcategory.Description).HasMaxLength(1000).IsRequired();
            entity.HasIndex(subcategory => new { subcategory.CategoryId, subcategory.Slug }).IsUnique();
            entity.HasOne(subcategory => subcategory.Category).WithMany(category => category.Subcategories)
                .HasForeignKey(subcategory => subcategory.CategoryId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CourseAcademicProgram>(entity =>
        {
            entity.HasKey(program => program.Id);
            entity.Property(program => program.Name).HasMaxLength(100).IsRequired();
            entity.Property(program => program.Slug).HasMaxLength(120).IsRequired();
            entity.Property(program => program.Description).HasMaxLength(1000).IsRequired();
            entity.Property(program => program.ProgramImageUrl).HasMaxLength(2048);
            entity.HasIndex(program => program.Slug).IsUnique();
            entity.HasIndex(program => new { program.DepartmentId, program.Slug }).IsUnique();
            entity.HasOne(program => program.Department).WithMany(department => department.AcademicPrograms)
                .HasForeignKey(program => program.DepartmentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CourseTypeEntity>(entity =>
        {
            entity.HasKey(type => type.Id);
            entity.Property(type => type.Name).HasMaxLength(100).IsRequired();
            entity.Property(type => type.NameFa).HasMaxLength(100);
            entity.Property(type => type.NamePs).HasMaxLength(100);
            entity.Property(type => type.Slug).HasMaxLength(120).IsRequired();
            entity.Property(type => type.Description).HasMaxLength(1000);
            entity.Property(type => type.DescriptionFa).HasMaxLength(1000);
            entity.Property(type => type.DescriptionPs).HasMaxLength(1000);
            entity.HasIndex(type => type.Slug).IsUnique();
        });

        builder.Entity<Tag>(entity =>
        {
            entity.HasKey(tag => tag.Id);
            entity.Property(tag => tag.Name).HasMaxLength(100).IsRequired();
            entity.Property(tag => tag.NameFa).HasMaxLength(100);
            entity.Property(tag => tag.NamePs).HasMaxLength(100);
            entity.Property(tag => tag.Slug).HasMaxLength(120).IsRequired();
            entity.Property(tag => tag.Description).HasMaxLength(1000);
            entity.Property(tag => tag.DescriptionFa).HasMaxLength(1000);
            entity.Property(tag => tag.DescriptionPs).HasMaxLength(1000);
            entity.Property(tag => tag.Color).HasMaxLength(7);
            entity.HasIndex(tag => tag.Slug).IsUnique();
            entity.HasIndex(tag => new { tag.Type, tag.IsActive });
            entity.HasIndex(tag => tag.DisplayOrder);
        });

        builder.Entity<CourseTag>(entity =>
        {
            entity.HasKey(ct => ct.Id);
            entity.HasIndex(ct => new { ct.CourseId, ct.TagId }).IsUnique();
            entity.HasOne(ct => ct.Course).WithMany(c => c.CourseTags)
                .HasForeignKey(ct => ct.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(ct => ct.Tag).WithMany(t => t.CourseTags)
                .HasForeignKey(ct => ct.TagId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<TaxonomyAudit>(entity =>
        {
            entity.HasKey(ta => ta.Id);
            entity.Property(ta => ta.EntityType).HasMaxLength(100).IsRequired();
            entity.Property(ta => ta.Action).HasMaxLength(100).IsRequired();
            entity.HasIndex(ta => new { ta.EntityType, ta.EntityId, ta.CreatedAtUtc });
            entity.HasIndex(ta => ta.CreatedAtUtc);
        });

        builder.Entity<TaxonomyMergeRecord>(entity =>
        {
            entity.HasKey(tmr => tmr.Id);
            entity.Property(tmr => tmr.EntityType).HasMaxLength(100).IsRequired();
            entity.Property(tmr => tmr.SourceEntityName).HasMaxLength(200).IsRequired();
            entity.Property(tmr => tmr.TargetEntityName).HasMaxLength(200).IsRequired();
            entity.HasIndex(tmr => new { tmr.EntityType, tmr.SourceEntityId });
            entity.HasIndex(tmr => tmr.MergedAtUtc);
        });

        builder.Entity<CourseInstructor>(entity =>
        {
            entity.HasKey(ci => ci.Id);
            entity.HasIndex(ci => new { ci.CourseId, ci.InstructorUserId }).IsUnique();
            entity.HasOne(ci => ci.Course).WithMany(course => course.Instructors)
                .HasForeignKey(ci => ci.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(ci => ci.Instructor).WithMany()
                .HasForeignKey(ci => ci.InstructorUserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CoursePrerequisite>(entity =>
        {
            entity.HasKey(prereq => prereq.Id);
            entity.HasOne(prereq => prereq.Course).WithMany(course => course.Prerequisites)
                .HasForeignKey(prereq => prereq.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(prereq => prereq.RequiredCourse).WithMany()
                .HasForeignKey(prereq => prereq.RequiredCourseId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CourseWaitlist>(entity =>
        {
            entity.HasKey(w => w.Id);
            entity.HasIndex(w => new { w.CourseId, w.Position }).IsUnique();
            entity.HasIndex(w => new { w.CourseId, w.StudentUserId }).IsUnique();
            entity.HasIndex(w => new { w.CourseId, w.Status });
            entity.HasOne(w => w.Course).WithMany(course => course.Waitlist)
                .HasForeignKey(w => w.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(w => w.Student).WithMany()
                .HasForeignKey(w => w.StudentUserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CourseReview>(entity =>
        {
            entity.HasKey(review => review.Id);
            entity.HasIndex(review => new { review.CourseId, review.StudentUserId }).IsUnique();
            entity.HasIndex(review => new { review.CourseId, review.Rating });
            entity.HasOne(review => review.Course).WithMany(course => course.Reviews)
                .HasForeignKey(review => review.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(review => review.Student).WithMany()
                .HasForeignKey(review => review.StudentUserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CourseStatusHistory>(entity =>
        {
            entity.HasKey(history => history.Id);
            entity.HasIndex(history => new { history.CourseId, history.ChangedAtUtc });
            entity.HasOne(history => history.Course).WithMany(course => course.StatusHistory)
                .HasForeignKey(history => history.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(history => history.ChangedBy).WithMany()
                .HasForeignKey(history => history.ChangedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<CourseCompletionSettings>(entity =>
        {
            entity.HasKey(settings => settings.Id);
            entity.HasIndex(settings => settings.CourseId).IsUnique();
            entity.HasOne(settings => settings.Course).WithOne(course => course.CompletionSettings)
                .HasForeignKey<CourseCompletionSettings>(settings => settings.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CourseCurriculumItem>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.HasIndex(item => new { item.CourseId, item.Position }).IsUnique();
            entity.HasOne(item => item.Course).WithMany(course => course.CurriculumItems)
                .HasForeignKey(item => item.CourseId).OnDelete(DeleteBehavior.Cascade);
            // Section, Lesson, Assessment, Assignment are [NotMapped] - loaded manually
        });

        builder.Entity<CourseCurriculumTopic>(entity =>
        {
            entity.HasKey(topic => topic.Id);
            entity.Property(topic => topic.Title).HasMaxLength(160).IsRequired();
            entity.Property(topic => topic.Description).HasMaxLength(2000);
            entity.HasIndex(topic => new { topic.CourseId, topic.SectionId, topic.Position }).IsUnique();
            entity.HasOne(topic => topic.Course).WithMany(course => course.Topics)
                .HasForeignKey(topic => topic.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(topic => topic.Section).WithMany(section => section.Topics)
                .HasForeignKey(topic => topic.SectionId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CourseCurriculumMilestone>(entity =>
        {
            entity.HasKey(milestone => milestone.Id);
            entity.Property(milestone => milestone.Title).HasMaxLength(160).IsRequired();
            entity.Property(milestone => milestone.Description).HasMaxLength(2000);
            entity.Property(milestone => milestone.Type).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(milestone => new { milestone.CourseId, milestone.Position }).IsUnique();
            entity.HasOne(milestone => milestone.Course).WithMany(course => course.Milestones)
                .HasForeignKey(milestone => milestone.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SearchSynonym>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Term).HasMaxLength(200).IsRequired();
            entity.Property(s => s.Synonym).HasMaxLength(200).IsRequired();
            entity.HasIndex(s => s.Term).IsUnique();
            entity.HasIndex(s => s.Synonym);
        });

        builder.Entity<CourseFaq>(entity =>
        {
            entity.HasKey(f => f.Id);
            entity.Property(f => f.Question).HasMaxLength(500).IsRequired();
            entity.Property(f => f.Answer).HasMaxLength(4000).IsRequired();
            entity.Property(f => f.SortOrder).IsRequired();
            entity.HasIndex(f => new { f.CourseId, f.SortOrder });
            entity.HasOne(f => f.Course).WithMany(course => course.Faqs)
                .HasForeignKey(f => f.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CourseRevision>(entity =>
        {
            entity.HasKey(revision => revision.Id);
            entity.Property(revision => revision.ChangeType).HasMaxLength(60).IsRequired();
            entity.Property(revision => revision.FieldName).HasMaxLength(100);
            entity.Property(revision => revision.OldValue).HasMaxLength(4000);
            entity.Property(revision => revision.NewValue).HasMaxLength(4000);
            entity.Property(revision => revision.ChangeSummary).HasMaxLength(2000);
            entity.HasIndex(revision => new { revision.CourseId, revision.ChangedAtUtc });
            entity.HasOne(revision => revision.Course).WithMany(course => course.Revisions)
                .HasForeignKey(revision => revision.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(revision => revision.ChangedBy).WithMany()
                .HasForeignKey(revision => revision.ChangedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<CourseLearningObjective>(entity =>
        {
            entity.HasKey(objective => objective.Id);
            entity.Property(objective => objective.Description).HasMaxLength(500).IsRequired();
            entity.HasIndex(objective => new { objective.CourseId, objective.Position }).IsUnique();
            entity.HasOne(objective => objective.Course).WithMany(course => course.LearningObjectives)
                .HasForeignKey(objective => objective.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CourseSection>(entity =>
        {
            entity.HasKey(section => section.Id);
            entity.Property(section => section.Title).HasMaxLength(160).IsRequired();
            entity.Property(section => section.Description).HasMaxLength(2000).IsRequired();
            entity.Property(section => section.LearningObjectivesJson).HasMaxLength(4000);
            entity.Property(section => section.CompletionRequirementsJson).HasMaxLength(2000);
            entity.HasIndex(section => new { section.CourseId, section.Position }).IsUnique();
            entity.HasOne(section => section.Course).WithMany(course => course.Sections)
                .HasForeignKey(section => section.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CourseLesson>(entity =>
        {
            entity.HasKey(lesson => lesson.Id);
            entity.Property(lesson => lesson.Title).HasMaxLength(180).IsRequired();
            entity.Property(lesson => lesson.Description).HasMaxLength(2000).IsRequired();
            entity.Property(lesson => lesson.Content).HasMaxLength(20000);
            entity.Property(lesson => lesson.VideoUrl).HasMaxLength(2048);
            entity.Property(lesson => lesson.ExternalUrl).HasMaxLength(2048);
            entity.Property(lesson => lesson.ResourceUrl).HasMaxLength(2048);
            entity.Property(lesson => lesson.LessonType).HasConversion<string>().HasMaxLength(30);
            entity.HasIndex(lesson => new { lesson.SectionId, lesson.Position }).IsUnique();
            entity.HasOne(lesson => lesson.Section).WithMany(section => section.Lessons)
                .HasForeignKey(lesson => lesson.SectionId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<LessonResource>(entity =>
        {
            entity.HasKey(resource => resource.Id);
            entity.Property(resource => resource.Title).HasMaxLength(200).IsRequired();
            entity.Property(resource => resource.Url).HasMaxLength(2048);
            entity.Property(resource => resource.FilePath).HasMaxLength(2048);
            entity.Property(resource => resource.ContentType).HasMaxLength(100);
            entity.HasIndex(resource => resource.LessonId);
            entity.HasOne(resource => resource.Lesson).WithMany(lesson => lesson.Resources)
                .HasForeignKey(resource => resource.LessonId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<LessonProgress>(entity =>
        {
            entity.HasKey(progress => progress.Id);
            entity.Property(progress => progress.LastPositionSeconds).HasPrecision(18, 3);
            entity.Property(progress => progress.WatchedPercent).HasPrecision(5, 2);
            entity.Property(progress => progress.TotalWatchTimeSeconds).HasDefaultValue(0);
            entity.Property(progress => progress.AccessCount).HasDefaultValue(0);
            entity.HasIndex(progress => new { progress.StudentUserId, progress.LessonId }).IsUnique();
            entity.HasOne(progress => progress.Student).WithMany()
                .HasForeignKey(progress => progress.StudentUserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(progress => progress.Lesson).WithMany(lesson => lesson.ProgressRecords)
                .HasForeignKey(progress => progress.LessonId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<LessonAssessment>(entity =>
        {
            entity.HasKey(assessment => assessment.Id);
            entity.Property(assessment => assessment.Title).HasMaxLength(180).IsRequired();
            entity.HasIndex(assessment => assessment.LessonId).IsUnique();
            entity.HasOne(assessment => assessment.Lesson).WithOne(lesson => lesson.Assessment)
                .HasForeignKey<LessonAssessment>(assessment => assessment.LessonId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AssessmentQuestion>(entity =>
        {
            entity.HasKey(question => question.Id);
            entity.Property(question => question.Prompt).HasMaxLength(1000).IsRequired();
            entity.HasIndex(question => new { question.AssessmentId, question.Position }).IsUnique();
            entity.HasOne(question => question.Assessment).WithMany(assessment => assessment.Questions)
                .HasForeignKey(question => question.AssessmentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AssessmentOption>(entity =>
        {
            entity.HasKey(option => option.Id);
            entity.Property(option => option.Text).HasMaxLength(500).IsRequired();
            entity.HasIndex(option => new { option.QuestionId, option.Position }).IsUnique();
            entity.HasOne(option => option.Question).WithMany(question => question.Options)
                .HasForeignKey(option => option.QuestionId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AssessmentAttempt>(entity =>
        {
            entity.HasKey(attempt => attempt.Id);
            entity.HasIndex(attempt => new { attempt.StudentUserId, attempt.AssessmentId, attempt.SubmittedAtUtc });
            entity.HasOne(attempt => attempt.Student).WithMany()
                .HasForeignKey(attempt => attempt.StudentUserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(attempt => attempt.Assessment).WithMany(assessment => assessment.Attempts)
                .HasForeignKey(attempt => attempt.AssessmentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AssessmentAnswer>(entity =>
        {
            entity.HasKey(answer => answer.Id);
            entity.HasIndex(answer => new { answer.AttemptId, answer.QuestionId }).IsUnique();
            entity.HasOne(answer => answer.Attempt).WithMany(attempt => attempt.Answers)
                .HasForeignKey(answer => answer.AttemptId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(answer => answer.Question).WithMany()
                .HasForeignKey(answer => answer.QuestionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(answer => answer.SelectedOption).WithMany()
                .HasForeignKey(answer => answer.SelectedOptionId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CourseCertificate>(entity =>
        {
            entity.HasKey(certificate => certificate.Id);
            entity.Property(certificate => certificate.CertificateNumber).HasMaxLength(32).IsRequired();
            entity.Property(certificate => certificate.RecipientName).HasMaxLength(201).IsRequired();
            entity.Property(certificate => certificate.CourseTitle).HasMaxLength(180).IsRequired();
            entity.Property(certificate => certificate.VerificationCode).HasMaxLength(32);
            entity.Property(certificate => certificate.InstructorName).HasMaxLength(201);
            entity.Property(certificate => certificate.RevocationReason).HasMaxLength(1000);
            entity.HasIndex(certificate => certificate.EnrollmentId).IsUnique();
            entity.HasIndex(certificate => certificate.CertificateNumber).IsUnique();
            entity.HasIndex(certificate => certificate.VerificationCode).IsUnique();
            entity.HasIndex(certificate => certificate.Status);
            entity.HasOne(certificate => certificate.Enrollment).WithOne()
                .HasForeignKey<CourseCertificate>(certificate => certificate.EnrollmentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(certificate => certificate.Template).WithMany(template => template.Certificates)
                .HasForeignKey(certificate => certificate.TemplateId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<CertificateTemplate>(entity =>
        {
            entity.HasKey(template => template.Id);
            entity.Property(template => template.Name).HasMaxLength(120).IsRequired();
            entity.Property(template => template.Heading).HasMaxLength(200).IsRequired();
            entity.Property(template => template.Subheading).HasMaxLength(200);
            entity.Property(template => template.InstructorDetails).HasMaxLength(500);
            entity.HasIndex(template => template.IsDefault);
        });

        builder.Entity<CertificateEligibilityRule>(entity =>
        {
            entity.HasKey(rule => rule.Id);
            entity.HasIndex(rule => new { rule.CourseId, rule.RequirementType });
            entity.HasOne(rule => rule.Course).WithMany()
                .HasForeignKey(rule => rule.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CertificateVerificationLog>(entity =>
        {
            entity.HasKey(log => log.Id);
            entity.Property(log => log.CertificateNumber).HasMaxLength(32).IsRequired();
            entity.Property(log => log.IpAddress).HasMaxLength(64);
            entity.Property(log => log.UserAgent).HasMaxLength(400);
            entity.HasIndex(log => log.CertificateNumber);
            entity.HasIndex(log => log.VerifiedAtUtc);
            entity.HasOne(log => log.Certificate).WithMany(certificate => certificate.VerificationLogs)
                .HasForeignKey(log => log.CertificateId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<AttendanceRecord>(entity =>
        {
            entity.HasKey(record => record.Id);
            entity.Property(record => record.Notes).HasMaxLength(500);
            entity.HasIndex(record => new { record.EnrollmentId, record.SessionDateUtc });
            entity.HasOne(record => record.Enrollment).WithMany()
                .HasForeignKey(record => record.EnrollmentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CertificateApproval>(entity =>
        {
            entity.HasKey(approval => approval.Id);
            entity.Property(approval => approval.Notes).HasMaxLength(1000);
            entity.HasIndex(approval => approval.EnrollmentId).IsUnique();
            entity.HasOne(approval => approval.Enrollment).WithMany()
                .HasForeignKey(approval => approval.EnrollmentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<FeePayment>(entity =>
        {
            entity.HasKey(fp => fp.Id);
            entity.Property(fp => fp.Currency).HasMaxLength(3).IsRequired();
            entity.Property(fp => fp.PaymentProvider).HasMaxLength(40);
            entity.Property(fp => fp.TransactionId).HasMaxLength(200);
            entity.Property(fp => fp.Notes).HasMaxLength(1000);
            entity.HasIndex(fp => fp.EnrollmentId);
            entity.HasIndex(fp => fp.Status);
            entity.HasOne(fp => fp.Enrollment).WithMany()
                .HasForeignKey(fp => fp.EnrollmentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PaymentOrder>(entity =>
        {
            entity.HasKey(order => order.Id);
            entity.Property(order => order.OrderNumber).HasMaxLength(40).IsRequired();
            entity.Property(order => order.Currency).HasMaxLength(3).IsRequired();
            entity.Property(order => order.ProviderName).HasMaxLength(40);
            entity.Property(order => order.FailureReason).HasMaxLength(1000);
            entity.HasIndex(order => order.OrderNumber).IsUnique();
            entity.HasIndex(order => order.StudentUserId);
            entity.HasIndex(order => order.Status);
            entity.HasIndex(order => order.SubscriptionId);
            entity.HasOne(order => order.Student).WithMany()
                .HasForeignKey(order => order.StudentUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PaymentOrderItem>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Description).HasMaxLength(300).IsRequired();
            entity.HasIndex(item => item.OrderId);
            entity.HasOne(item => item.Order).WithMany(order => order.Items)
                .HasForeignKey(item => item.OrderId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PaymentTransaction>(entity =>
        {
            entity.HasKey(transaction => transaction.Id);
            entity.Property(transaction => transaction.TransactionNumber).HasMaxLength(40).IsRequired();
            entity.Property(transaction => transaction.Provider).HasMaxLength(40).IsRequired();
            entity.Property(transaction => transaction.ProviderReference).HasMaxLength(200);
            entity.Property(transaction => transaction.Currency).HasMaxLength(3).IsRequired();
            entity.Property(transaction => transaction.FailureReason).HasMaxLength(1000);
            entity.Property(transaction => transaction.IdempotencyKey).HasMaxLength(120);
            entity.HasIndex(transaction => transaction.TransactionNumber).IsUnique();
            entity.HasIndex(transaction => transaction.OrderId);
            entity.HasIndex(transaction => transaction.Status);
            entity.HasIndex(transaction => new { transaction.Provider, transaction.IdempotencyKey }).IsUnique();
            entity.HasOne(transaction => transaction.Order).WithMany(order => order.Transactions)
                .HasForeignKey(transaction => transaction.OrderId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PaymentRefund>(entity =>
        {
            entity.HasKey(refund => refund.Id);
            entity.Property(refund => refund.Currency).HasMaxLength(3).IsRequired();
            entity.Property(refund => refund.Reason).HasMaxLength(1000);
            entity.HasIndex(refund => refund.TransactionId);
            entity.HasOne(refund => refund.Transaction).WithMany(transaction => transaction.Refunds)
                .HasForeignKey(refund => refund.TransactionId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PaymentWebhookEvent>(entity =>
        {
            entity.HasKey(eventEntity => eventEntity.Id);
            entity.Property(eventEntity => eventEntity.Provider).HasMaxLength(40).IsRequired();
            entity.Property(eventEntity => eventEntity.EventId).HasMaxLength(200).IsRequired();
            entity.Property(eventEntity => eventEntity.EventType).HasMaxLength(100).IsRequired();
            entity.Property(eventEntity => eventEntity.PayloadHash).HasMaxLength(128).IsRequired();
            entity.HasIndex(eventEntity => new { eventEntity.Provider, eventEntity.EventId }).IsUnique();
        });

        builder.Entity<UserMembership>(entity =>
        {
            entity.HasKey(membership => membership.Id);
            entity.Property(membership => membership.Currency).HasMaxLength(3).IsRequired();
            entity.HasIndex(membership => membership.StudentUserId).IsUnique();
            entity.HasOne(membership => membership.Student).WithMany()
                .HasForeignKey(membership => membership.StudentUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(membership => membership.Plan).WithMany()
                .HasForeignKey(membership => membership.MembershipPlanId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<MembershipPlanCourse>(entity =>
        {
            entity.HasKey(course => course.Id);
            entity.HasIndex(course => new { course.MembershipPlanId, course.CourseId }).IsUnique();
            entity.HasOne(course => course.Plan).WithMany(plan => plan.IncludedCourses)
                .HasForeignKey(course => course.MembershipPlanId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(course => course.Course).WithMany()
                .HasForeignKey(course => course.CourseId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Subscription>(entity =>
        {
            entity.HasKey(subscription => subscription.Id);
            entity.Property(subscription => subscription.Currency).HasMaxLength(3).IsRequired();
            entity.Property(subscription => subscription.Price).HasPrecision(10, 2);
            entity.HasIndex(subscription => subscription.StudentUserId);
            entity.HasIndex(subscription => new { subscription.Status, subscription.CurrentPeriodEndUtc });
            entity.HasOne(subscription => subscription.Student).WithMany()
                .HasForeignKey(subscription => subscription.StudentUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(subscription => subscription.Plan).WithMany()
                .HasForeignKey(subscription => subscription.MembershipPlanId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(subscription => subscription.PendingPlan).WithMany()
                .HasForeignKey(subscription => subscription.PendingPlanId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(subscription => subscription.Invoices).WithOne(invoice => invoice.Subscription)
                .HasForeignKey(invoice => invoice.SubscriptionId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(subscription => subscription.Events).WithOne(eventEntity => eventEntity.Subscription)
                .HasForeignKey(eventEntity => eventEntity.SubscriptionId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SubscriptionInvoice>(entity =>
        {
            entity.HasKey(invoice => invoice.Id);
            entity.Property(invoice => invoice.InvoiceNumber).HasMaxLength(64).IsRequired();
            entity.Property(invoice => invoice.Currency).HasMaxLength(3).IsRequired();
            entity.Property(invoice => invoice.Amount).HasPrecision(10, 2);
            entity.HasIndex(invoice => invoice.InvoiceNumber).IsUnique();
            entity.HasIndex(invoice => new { invoice.SubscriptionId, invoice.Status });
            entity.HasOne(invoice => invoice.PaymentOrder).WithMany()
                .HasForeignKey(invoice => invoice.PaymentOrderId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<SubscriptionEvent>(entity =>
        {
            entity.HasKey(eventEntity => eventEntity.Id);
            entity.Property(eventEntity => eventEntity.Description).HasMaxLength(1000).IsRequired();
            entity.Property(eventEntity => eventEntity.Currency).HasMaxLength(3);
            entity.HasIndex(eventEntity => new { eventEntity.SubscriptionId, eventEntity.CreatedAtUtc });
        });

        builder.Entity<Coupon>(entity =>
        {
            entity.HasKey(coupon => coupon.Id);
            entity.Property(coupon => coupon.Code).HasMaxLength(40).IsRequired();
            entity.Property(coupon => coupon.Description).HasMaxLength(500);
            entity.Property(coupon => coupon.Currency).HasMaxLength(3).IsRequired();
            entity.Property(coupon => coupon.Value).HasPrecision(10, 2);
            entity.Property(coupon => coupon.MinPurchaseAmount).HasPrecision(10, 2);
            entity.Property(coupon => coupon.MaxDiscountAmount).HasPrecision(10, 2);
            entity.HasIndex(coupon => coupon.Code).IsUnique();
            entity.HasIndex(coupon => new { coupon.IsActive, coupon.ExpiresAtUtc });
            entity.HasMany(coupon => coupon.Courses).WithOne(course => course.Coupon)
                .HasForeignKey(course => course.CouponId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(coupon => coupon.Categories).WithOne(category => category.Coupon)
                .HasForeignKey(category => category.CouponId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(coupon => coupon.Redemptions).WithOne(redemption => redemption.Coupon)
                .HasForeignKey(redemption => redemption.CouponId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CouponCourse>(entity =>
        {
            entity.HasKey(course => course.Id);
            entity.HasIndex(course => new { course.CouponId, course.CourseId }).IsUnique();
            entity.HasOne(course => course.Course).WithMany()
                .HasForeignKey(course => course.CourseId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CouponCategory>(entity =>
        {
            entity.HasKey(category => category.Id);
            entity.HasIndex(category => new { category.CouponId, category.CategoryId }).IsUnique();
            entity.HasOne(category => category.Category).WithMany()
                .HasForeignKey(category => category.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CouponRedemption>(entity =>
        {
            entity.HasKey(redemption => redemption.Id);
            entity.Property(redemption => redemption.Currency).HasMaxLength(3).IsRequired();
            entity.Property(redemption => redemption.Amount).HasPrecision(10, 2);
            entity.HasIndex(redemption => new { redemption.CouponId, redemption.StudentUserId });
        });

        builder.Entity<Campaign>(entity =>
        {
            entity.HasKey(campaign => campaign.Id);
            entity.Property(campaign => campaign.Name).HasMaxLength(160).IsRequired();
            entity.Property(campaign => campaign.Description).HasMaxLength(1000);
            entity.Property(campaign => campaign.Currency).HasMaxLength(3).IsRequired();
            entity.Property(campaign => campaign.DiscountValue).HasPrecision(10, 2);
            entity.Property(campaign => campaign.MinPurchaseAmount).HasPrecision(10, 2);
            entity.HasIndex(campaign => new { campaign.Status, campaign.StartsAtUtc, campaign.EndsAtUtc });
            entity.HasMany(campaign => campaign.Courses).WithOne(course => course.Campaign)
                .HasForeignKey(course => course.CampaignId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(campaign => campaign.Categories).WithOne(category => category.Campaign)
                .HasForeignKey(category => category.CampaignId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CampaignCourse>(entity =>
        {
            entity.HasKey(course => course.Id);
            entity.HasIndex(course => new { course.CampaignId, course.CourseId }).IsUnique();
            entity.HasOne(course => course.Course).WithMany()
                .HasForeignKey(course => course.CourseId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CampaignCategory>(entity =>
        {
            entity.HasKey(category => category.Id);
            entity.HasIndex(category => new { category.CampaignId, category.CategoryId }).IsUnique();
            entity.HasOne(category => category.Category).WithMany()
                .HasForeignKey(category => category.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Scholarship>(entity =>
        {
            entity.HasKey(scholarship => scholarship.Id);
            entity.Property(scholarship => scholarship.Name).HasMaxLength(160).IsRequired();
            entity.Property(scholarship => scholarship.Description).HasMaxLength(2000);
            entity.Property(scholarship => scholarship.Currency).HasMaxLength(3).IsRequired();
            entity.Property(scholarship => scholarship.EligibilityCriteriaJson).HasMaxLength(4000);
            entity.Property(scholarship => scholarship.CoveragePercent).HasPrecision(5, 2);
            entity.HasIndex(scholarship => new { scholarship.Status, scholarship.ApplicationOpen });
            entity.HasMany(scholarship => scholarship.Courses).WithOne(course => course.Scholarship)
                .HasForeignKey(course => course.ScholarshipId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(scholarship => scholarship.Applications).WithOne(application => application.Scholarship)
                .HasForeignKey(application => application.ScholarshipId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ScholarshipCourse>(entity =>
        {
            entity.HasKey(course => course.Id);
            entity.HasIndex(course => new { course.ScholarshipId, course.CourseId }).IsUnique();
            entity.HasOne(course => course.Course).WithMany()
                .HasForeignKey(course => course.CourseId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ScholarshipApplication>(entity =>
        {
            entity.HasKey(application => application.Id);
            entity.Property(application => application.Statement).HasMaxLength(4000);
            entity.Property(application => application.SupportingDocumentsJson).HasMaxLength(8000);
            entity.Property(application => application.EligibilityAnswersJson).HasMaxLength(8000);
            entity.Property(application => application.DecisionNotes).HasMaxLength(2000);
            entity.Property(application => application.AwardedPercent).HasPrecision(5, 2);
            entity.HasIndex(application => new { application.ScholarshipId, application.StudentUserId });
            entity.HasIndex(application => application.Status);
            entity.HasOne(application => application.Student).WithMany()
                .HasForeignKey(application => application.StudentUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Organization>(entity =>
        {
            entity.HasKey(organization => organization.Id);
            entity.Property(organization => organization.Name).HasMaxLength(200).IsRequired();
            entity.Property(organization => organization.ContactEmail).HasMaxLength(256);
            entity.HasIndex(organization => organization.Status);
            entity.HasMany(organization => organization.Members).WithOne(member => member.Organization)
                .HasForeignKey(member => member.OrganizationId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(organization => organization.Courses).WithOne(course => course.Organization)
                .HasForeignKey(course => course.OrganizationId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<OrganizationMember>(entity =>
        {
            entity.HasKey(member => member.Id);
            entity.HasIndex(member => new { member.OrganizationId, member.StudentUserId }).IsUnique();
            entity.HasOne(member => member.Student).WithMany()
                .HasForeignKey(member => member.StudentUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<OrganizationCourse>(entity =>
        {
            entity.HasKey(course => course.Id);
            entity.HasIndex(course => new { course.OrganizationId, course.CourseId }).IsUnique();
            entity.HasOne(course => course.Course).WithMany()
                .HasForeignKey(course => course.CourseId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<InAppNotification>(entity =>
        {
            entity.HasKey(notification => notification.Id);
            entity.Property(notification => notification.Type).HasMaxLength(60).IsRequired();
            entity.Property(notification => notification.Title).HasMaxLength(180).IsRequired();
            entity.Property(notification => notification.Message).HasMaxLength(1000).IsRequired();
            entity.Property(notification => notification.Link).HasMaxLength(2048);
            entity.Property(notification => notification.Category).HasMaxLength(40).IsRequired();
            entity.Property(notification => notification.Priority).HasMaxLength(16).IsRequired();
            entity.Property(notification => notification.DedupeKey).HasMaxLength(128);
            entity.HasIndex(notification => new { notification.RecipientUserId, notification.CreatedAtUtc });
            entity.HasIndex(notification => new { notification.RecipientUserId, notification.ReadAtUtc });
            entity.HasIndex(notification => new { notification.RecipientUserId, notification.IsArchived });
            entity.HasIndex(notification => new { notification.RecipientUserId, notification.DedupeKey })
                .IsUnique().HasFilter("[DedupeKey] IS NOT NULL");
            entity.HasOne(notification => notification.Recipient).WithMany()
                .HasForeignKey(notification => notification.RecipientUserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CourseWishlistItem>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.HasIndex(item => new { item.StudentUserId, item.CourseId }).IsUnique();
            entity.HasIndex(item => new { item.StudentUserId, item.SavedAtUtc });
            entity.HasOne(item => item.Student).WithMany()
                .HasForeignKey(item => item.StudentUserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(item => item.Course).WithMany()
                .HasForeignKey(item => item.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CourseAssignment>(entity =>
        {
            entity.HasKey(assignment => assignment.Id);
            entity.Property(assignment => assignment.Title).HasMaxLength(180).IsRequired();
            entity.Property(assignment => assignment.Description).HasMaxLength(4000);
            entity.Property(assignment => assignment.Instructions).HasMaxLength(10000).IsRequired();
            entity.Property(assignment => assignment.LateSubmissionPolicy).HasMaxLength(2000);
            entity.Property(assignment => assignment.ResubmissionPolicy).HasMaxLength(2000);
            entity.Property(assignment => assignment.AllowedFileTypes).HasMaxLength(500).IsRequired();
            entity.Property(assignment => assignment.ReferenceAttachments).HasMaxLength(8000);
            entity.Property(assignment => assignment.RubricJson).HasMaxLength(8000);
            entity.HasIndex(assignment => new { assignment.CourseId, assignment.DueAtUtc });
            entity.HasOne(assignment => assignment.Course).WithMany()
                .HasForeignKey(assignment => assignment.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(assignment => assignment.Section).WithMany()
                .HasForeignKey(assignment => assignment.SectionId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(assignment => assignment.Lesson).WithMany()
                .HasForeignKey(assignment => assignment.LessonId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<AssignmentSubmission>(entity =>
        {
            entity.HasKey(submission => submission.Id);
            entity.Property(submission => submission.Text).HasMaxLength(20000).IsRequired();
            entity.Property(submission => submission.ExternalUrl).HasMaxLength(2000);
            entity.Property(submission => submission.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(submission => submission.Feedback).HasMaxLength(5000);
            entity.Property(submission => submission.RubricScoresJson).HasMaxLength(8000);
            entity.HasIndex(submission => new { submission.AssignmentId, submission.StudentUserId, submission.AttemptNumber }).IsUnique();
            entity.HasIndex(submission => new { submission.StudentUserId, submission.SubmittedAtUtc });
            entity.HasOne(submission => submission.Assignment).WithMany(assignment => assignment.Submissions)
                .HasForeignKey(submission => submission.AssignmentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(submission => submission.Student).WithMany()
                .HasForeignKey(submission => submission.StudentUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(submission => submission.Reviewer).WithMany()
                .HasForeignKey(submission => submission.ReviewerUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<AssignmentAttachment>(entity =>
        {
            entity.HasKey(attachment => attachment.Id);
            entity.Property(attachment => attachment.FileName).HasMaxLength(512).IsRequired();
            entity.Property(attachment => attachment.ContentType).HasMaxLength(128).IsRequired();
            entity.Property(attachment => attachment.StoredPath).HasMaxLength(1024).IsRequired();
            entity.HasIndex(attachment => attachment.SubmissionId);
            entity.HasOne(attachment => attachment.Submission).WithMany(submission => submission.Attachments)
                .HasForeignKey(attachment => attachment.SubmissionId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AssignmentGroup>(entity =>
        {
            entity.HasKey(g => g.Id);
            entity.Property(g => g.Name).HasMaxLength(180).IsRequired();
            entity.Property(g => g.Description).HasMaxLength(2000);
            entity.HasIndex(g => new { g.AssignmentId, g.Name }).IsUnique();
            entity.HasOne(g => g.Assignment).WithMany(a => a.Groups)
                .HasForeignKey(g => g.AssignmentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<GroupMembership>(entity =>
        {
            entity.HasKey(m => m.Id);
            entity.HasIndex(m => new { m.GroupId, m.StudentUserId }).IsUnique();
            entity.HasOne(m => m.Group).WithMany(g => g.Memberships)
                .HasForeignKey(m => m.GroupId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(m => m.Student).WithMany()
                .HasForeignKey(m => m.StudentUserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CourseGradingConfig>(entity =>
        {
            entity.HasKey(config => config.Id);
            entity.Property(config => config.GradeScale).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(config => config.CourseId).IsUnique();
            entity.HasOne(config => config.Course).WithMany()
                .HasForeignKey(config => config.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<GradeCategory>(entity =>
        {
            entity.HasKey(category => category.Id);
            entity.Property(category => category.Name).HasMaxLength(120).IsRequired();
            entity.Property(category => category.Type).HasConversion<string>().HasMaxLength(32);
            entity.Property(category => category.Weight).HasPrecision(5, 2);
            entity.HasIndex(category => new { category.CourseId, category.Position });
            entity.HasOne(category => category.Course).WithMany()
                .HasForeignKey(category => category.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ManualAssessment>(entity =>
        {
            entity.HasKey(assessment => assessment.Id);
            entity.Property(assessment => assessment.Title).HasMaxLength(180).IsRequired();
            entity.Property(assessment => assessment.MaxMarks).HasPrecision(10, 2);
            entity.HasIndex(assessment => new { assessment.CourseId, assessment.CategoryId });
            entity.HasOne(assessment => assessment.Category).WithMany(category => category.ManualAssessments)
                .HasForeignKey(assessment => assessment.CategoryId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ManualAssessmentScore>(entity =>
        {
            entity.HasKey(score => score.Id);
            entity.Property(score => score.ObtainedMarks).HasPrecision(10, 2);
            entity.Property(score => score.Feedback).HasMaxLength(2000);
            entity.HasIndex(score => new { score.ManualAssessmentId, score.StudentUserId }).IsUnique();
            entity.HasOne(score => score.Assessment).WithMany(assessment => assessment.Scores)
                .HasForeignKey(score => score.ManualAssessmentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<StudentCourseGrade>(entity =>
        {
            entity.HasKey(grade => grade.Id);
            entity.Property(grade => grade.FinalPercentage).HasPrecision(5, 2);
            entity.Property(grade => grade.ManualAdjustmentPercent).HasPrecision(5, 2);
            entity.Property(grade => grade.LetterGrade).HasMaxLength(8);
            entity.Property(grade => grade.GpaPoints).HasPrecision(3, 2);
            entity.Property(grade => grade.CompletionStatus).HasConversion<string>().HasMaxLength(24);
            entity.Property(grade => grade.AdjustmentReason).HasMaxLength(1000);
            entity.HasIndex(grade => new { grade.CourseId, grade.StudentUserId }).IsUnique();
            entity.HasOne(grade => grade.Student).WithMany()
                .HasForeignKey(grade => grade.StudentUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(grade => grade.Course).WithMany()
                .HasForeignKey(grade => grade.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<GradeAdjustmentAudit>(entity =>
        {
            entity.HasKey(audit => audit.Id);
            entity.Property(audit => audit.Reason).HasMaxLength(1000).IsRequired();
            entity.HasIndex(audit => audit.StudentCourseGradeId);
            entity.HasOne(audit => audit.StudentCourseGrade).WithMany(grade => grade.AuditHistory)
                .HasForeignKey(audit => audit.StudentCourseGradeId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AssessmentSnapshot>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.SnapshotJson).IsRequired();
            entity.Property(s => s.LetterGrade).HasMaxLength(8);
            entity.Property(s => s.GpaPoints).HasPrecision(3, 2);
            entity.Property(s => s.CompletionStatus).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(s => new { s.CourseId, s.StudentUserId, s.GradingRuleVersionId });
            entity.HasOne(s => s.Course).WithMany().HasForeignKey(s => s.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(s => s.Student).WithMany().HasForeignKey(s => s.StudentUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(s => s.GradingRuleVersion).WithMany(v => v.Snapshots).HasForeignKey(s => s.GradingRuleVersionId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<GradingRuleVersion>(entity =>
        {
            entity.HasKey(v => v.Id);
            entity.Property(v => v.ConfigJson).IsRequired();
            entity.Property(v => v.CreatedByUserId).HasMaxLength(450).IsRequired();
            entity.Property(v => v.Description).HasMaxLength(2000);
            entity.HasIndex(v => new { v.CourseId, v.Version }).IsUnique();
            entity.HasOne(v => v.Course).WithMany().HasForeignKey(v => v.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<GradeModeration>(entity =>
        {
            entity.HasKey(m => m.Id);
            entity.Property(m => m.ProposedLetterGrade).HasMaxLength(8);
            entity.Property(m => m.ProposedGpaPoints).HasPrecision(3, 2);
            entity.Property(m => m.ProposedCompletionStatus).HasConversion<string>().HasMaxLength(24);
            entity.Property(m => m.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(m => m.ModeratorNotes).HasMaxLength(2000);
            entity.HasIndex(m => new { m.CourseId, m.StudentUserId, m.Status });
            entity.HasOne(m => m.Course).WithMany().HasForeignKey(m => m.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(m => m.Student).WithMany().HasForeignKey(m => m.StudentUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(m => m.GradingRuleVersion).WithMany().HasForeignKey(m => m.GradingRuleVersionId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CourseDiscussionPost>(entity =>
        {
            entity.HasKey(post => post.Id);
            entity.Property(post => post.Title).HasMaxLength(180).IsRequired();
            entity.Property(post => post.Body).HasMaxLength(10000).IsRequired();
            entity.HasIndex(post => new { post.CourseId, post.IsPinned, post.UpdatedAtUtc });
            entity.HasOne(post => post.Course).WithMany().HasForeignKey(post => post.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(post => post.Author).WithMany().HasForeignKey(post => post.AuthorUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CourseDiscussionReply>(entity =>
        {
            entity.HasKey(reply => reply.Id);
            entity.Property(reply => reply.Body).HasMaxLength(10000).IsRequired();
            entity.HasIndex(reply => new { reply.PostId, reply.CreatedAtUtc });
            entity.HasOne(reply => reply.Post).WithMany(post => post.Replies)
                .HasForeignKey(reply => reply.PostId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(reply => reply.Author).WithMany().HasForeignKey(reply => reply.AuthorUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Enrollment>(entity =>
        {
            entity.HasKey(enrollment => enrollment.Id);
            entity.Property(enrollment => enrollment.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(enrollment => enrollment.Method).HasConversion<string>().HasMaxLength(32);
            entity.Property(enrollment => enrollment.AmountPaid).HasPrecision(10, 2);
            entity.Property(enrollment => enrollment.Currency).HasMaxLength(3).IsRequired();
            entity.Property(enrollment => enrollment.SubscriptionId).HasMaxLength(128);
            entity.Property(enrollment => enrollment.InvitationToken).HasMaxLength(128);
            entity.Property(enrollment => enrollment.ScholarshipReference).HasMaxLength(128);
            entity.HasIndex(enrollment => new { enrollment.StudentUserId, enrollment.CourseId }).IsUnique();
            entity.HasIndex(enrollment => new { enrollment.StudentUserId, enrollment.EnrolledAtUtc });
            entity.HasIndex(enrollment => new { enrollment.Status, enrollment.EnrolledAtUtc });
            entity.HasIndex(enrollment => enrollment.CourseId);
            entity.HasOne(enrollment => enrollment.Student).WithMany()
                .HasForeignKey(enrollment => enrollment.StudentUserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(enrollment => enrollment.Course).WithMany()
                .HasForeignKey(enrollment => enrollment.CourseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(enrollment => enrollment.Sponsor).WithMany()
                .HasForeignKey(enrollment => enrollment.SponsorUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<EnrollmentStatusHistory>(entity =>
        {
            entity.HasKey(history => history.Id);
            entity.Property(history => history.FromStatus).HasConversion<string>().HasMaxLength(24);
            entity.Property(history => history.ToStatus).HasConversion<string>().HasMaxLength(24);
            entity.Property(history => history.Note).HasMaxLength(500);
            entity.HasIndex(history => new { history.EnrollmentId, history.ChangedAtUtc });
            entity.HasOne(history => history.Enrollment).WithMany(enrollment => enrollment.StatusHistory)
                .HasForeignKey(history => history.EnrollmentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VideoAsset>(entity =>
        {
            entity.HasKey(asset => asset.Id);
            entity.Property(asset => asset.Provider).HasConversion<string>().HasMaxLength(32);
            entity.Property(asset => asset.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(asset => asset.ProviderAssetId).HasMaxLength(256).IsRequired();
            entity.Property(asset => asset.ProviderUploadId).HasMaxLength(256);
            entity.Property(asset => asset.PlaybackId).HasMaxLength(256);
            entity.Property(asset => asset.Title).HasMaxLength(180).IsRequired();
            entity.Property(asset => asset.Description).HasMaxLength(5000);
            entity.Property(asset => asset.ThumbnailUrl).HasMaxLength(2048);
            entity.Property(asset => asset.PlaybackUrl).HasMaxLength(2048);
            entity.Property(asset => asset.ProcessingError).HasMaxLength(4000);
            entity.HasIndex(asset => new { asset.Provider, asset.ProviderAssetId }).IsUnique();
        });

        builder.Entity<VideoUpload>(entity =>
        {
            entity.HasKey(upload => upload.Id);
            entity.Property(upload => upload.ProviderUploadId).HasMaxLength(256).IsRequired();
            entity.Property(upload => upload.DirectUploadUrl).HasMaxLength(2048);
            entity.Property(upload => upload.UploadHeadersJson).HasMaxLength(4000);
            entity.HasIndex(upload => new { upload.VideoAssetId, upload.CreatedAtUtc });
            entity.HasOne(upload => upload.VideoAsset).WithMany(asset => asset.Uploads)
                .HasForeignKey(upload => upload.VideoAssetId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<LessonVideoMapping>(entity =>
        {
            entity.HasKey(mapping => mapping.Id);
            entity.HasIndex(mapping => new { mapping.LessonId, mapping.Position }).IsUnique();
            entity.HasIndex(mapping => new { mapping.VideoAssetId, mapping.LessonId }).IsUnique();
            entity.HasOne(mapping => mapping.Lesson).WithMany()
                .HasForeignKey(mapping => mapping.LessonId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(mapping => mapping.VideoAsset).WithMany(asset => asset.LessonMappings)
                .HasForeignKey(mapping => mapping.VideoAssetId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VideoSubtitle>(entity =>
        {
            entity.HasKey(subtitle => subtitle.Id);
            entity.Property(subtitle => subtitle.LanguageCode).HasMaxLength(10).IsRequired();
            entity.Property(subtitle => subtitle.Label).HasMaxLength(100).IsRequired();
            entity.Property(subtitle => subtitle.Url).HasMaxLength(2048);
            entity.Property(subtitle => subtitle.Content).HasMaxLength(200000);
            entity.HasIndex(subtitle => new { subtitle.VideoAssetId, subtitle.LanguageCode }).IsUnique();
            entity.HasOne(subtitle => subtitle.VideoAsset).WithMany(asset => asset.Subtitles)
                .HasForeignKey(subtitle => subtitle.VideoAssetId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VideoTranscript>(entity =>
        {
            entity.HasKey(transcript => transcript.Id);
            entity.Property(transcript => transcript.LanguageCode).HasMaxLength(10).IsRequired();
            entity.Property(transcript => transcript.Label).HasMaxLength(100).IsRequired();
            entity.HasIndex(transcript => new { transcript.VideoAssetId, transcript.LanguageCode }).IsUnique();
            entity.HasOne(transcript => transcript.VideoAsset).WithMany(asset => asset.Transcripts)
                .HasForeignKey(transcript => transcript.VideoAssetId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VideoPlaybackSession>(entity =>
        {
            entity.HasKey(session => session.Id);
            entity.Property(session => session.SignedPlaybackReference).HasMaxLength(4096);
            entity.HasIndex(session => new { session.StudentUserId, session.VideoAssetId, session.IssuedAtUtc });
            entity.HasOne(session => session.Student).WithMany()
                .HasForeignKey(session => session.StudentUserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(session => session.VideoAsset).WithMany()
                .HasForeignKey(session => session.VideoAssetId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VideoBookmark>(entity =>
        {
            entity.HasKey(bookmark => bookmark.Id);
            entity.HasIndex(bookmark => new { bookmark.StudentUserId, bookmark.VideoAssetId, bookmark.PositionSeconds });
        });

        builder.Entity<VideoProcessingEvent>(entity =>
        {
            entity.HasKey(processingEvent => processingEvent.Id);
            entity.Property(processingEvent => processingEvent.Provider).HasConversion<string>().HasMaxLength(32);
            entity.Property(processingEvent => processingEvent.ProviderEventId).HasMaxLength(256).IsRequired();
            entity.Property(processingEvent => processingEvent.EventType).HasMaxLength(100).IsRequired();
            entity.Property(processingEvent => processingEvent.ProviderAssetId).HasMaxLength(256);
            entity.Property(processingEvent => processingEvent.ProcessingError).HasMaxLength(4000);
            entity.HasIndex(processingEvent => new { processingEvent.Provider, processingEvent.ProviderEventId }).IsUnique();
        });

        builder.Entity<InstructorApplication>(entity =>
        {
            entity.HasKey(application => application.Id);
            entity.Property(application => application.FirstName).HasMaxLength(100).IsRequired();
            entity.Property(application => application.LastName).HasMaxLength(100).IsRequired();
            entity.Property(application => application.Email).HasMaxLength(256).IsRequired();
            entity.Property(application => application.PhoneNumber).HasMaxLength(50);
            entity.Property(application => application.CredentialsSummary).HasMaxLength(4000).IsRequired();
            entity.Property(application => application.EducationJson).HasMaxLength(4000);
            entity.Property(application => application.ExperienceJson).HasMaxLength(4000);
            entity.Property(application => application.CertificationsJson).HasMaxLength(4000);
            entity.Property(application => application.SpecializationsJson).HasMaxLength(2000);
            entity.Property(application => application.TeachingPhilosophy).HasMaxLength(4000);
            entity.Property(application => application.PortfolioUrl).HasMaxLength(2048);
            entity.Property(application => application.LinkedInUrl).HasMaxLength(2048);
            entity.Property(application => application.ResearchGateUrl).HasMaxLength(2048);
            entity.Property(application => application.GoogleScholarUrl).HasMaxLength(2048);
            entity.Property(application => application.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(application => application.ReviewNotes).HasMaxLength(2000);
            entity.HasIndex(application => application.Email).IsUnique();
            entity.HasIndex(application => new { application.Status, application.CreatedAtUtc });
            entity.HasOne(application => application.User).WithMany().HasForeignKey(application => application.UserId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(application => application.ReviewedBy).WithMany()
                .HasForeignKey(application => application.ReviewedByUserId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<PasswordHistory>(entity =>
        {
            entity.HasKey(history => history.Id);
            entity.Property(history => history.PasswordHash).HasMaxLength(256).IsRequired();
            entity.HasIndex(history => new { history.UserId, history.CreatedAtUtc });
            entity.HasOne(history => history.User).WithMany().HasForeignKey(history => history.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SecurityAuditEvent>(entity =>
        {
            entity.HasKey(auditEvent => auditEvent.Id);
            entity.Property(auditEvent => auditEvent.EventType).HasMaxLength(100).IsRequired();
            entity.Property(auditEvent => auditEvent.Email).HasMaxLength(256);
            entity.Property(auditEvent => auditEvent.IpAddress).HasMaxLength(64);
            entity.Property(auditEvent => auditEvent.UserAgent).HasMaxLength(512);
            entity.Property(auditEvent => auditEvent.Detail).HasMaxLength(2000);
            entity.HasIndex(auditEvent => new { auditEvent.UserId, auditEvent.CreatedAtUtc });
            entity.HasIndex(auditEvent => new { auditEvent.EventType, auditEvent.CreatedAtUtc });
        });

        builder.Entity<EmailChangeRequest>(entity =>
        {
            entity.HasKey(request => request.Id);
            entity.Property(request => request.NewEmail).HasMaxLength(256).IsRequired();
            entity.Property(request => request.TokenHash).HasMaxLength(64).IsRequired();
            entity.HasIndex(request => request.TokenHash).IsUnique();
            entity.HasIndex(request => new { request.UserId, request.ExpiresAtUtc });
            entity.HasOne(request => request.User).WithMany().HasForeignKey(request => request.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(token => token.Id);
            entity.Property(token => token.TokenHash).HasMaxLength(64).IsRequired();
            entity.Property(token => token.ReplacedByTokenHash).HasMaxLength(64);
            entity.Property(token => token.RowVersion).IsRowVersion();
            entity.HasIndex(token => token.TokenHash).IsUnique();
            entity.HasIndex(token => new { token.UserId, token.ExpiresAtUtc });
            entity.HasOne(token => token.User)
                .WithMany()
                .HasForeignKey(token => token.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ContentPage>(entity =>
        {
            entity.HasKey(page => page.Id);
            entity.Property(page => page.Slug).HasMaxLength(160).IsRequired();
            entity.Property(page => page.Title).HasMaxLength(200).IsRequired();
            entity.Property(page => page.Subtitle).HasMaxLength(400);
            entity.Property(page => page.Body).HasMaxLength(40000);
            entity.Property(page => page.HeroImageUrl).HasMaxLength(2048);
            entity.Property(page => page.MetaTitle).HasMaxLength(200);
            entity.Property(page => page.MetaDescription).HasMaxLength(400);
            entity.HasIndex(page => page.Slug).IsUnique();
            entity.HasIndex(page => new { page.IsPublished, page.SortOrder });
        });

        builder.Entity<BlogPost>(entity =>
        {
            entity.HasKey(post => post.Id);
            entity.Property(post => post.Slug).HasMaxLength(200).IsRequired();
            entity.Property(post => post.Title).HasMaxLength(220).IsRequired();
            entity.Property(post => post.Excerpt).HasMaxLength(600).IsRequired();
            entity.Property(post => post.Body).HasMaxLength(60000).IsRequired();
            entity.Property(post => post.CoverImageUrl).HasMaxLength(2048);
            entity.Property(post => post.AuthorName).HasMaxLength(160).IsRequired();
            entity.Property(post => post.Category).HasMaxLength(80).IsRequired();
            entity.Property(post => post.MetaTitle).HasMaxLength(200);
            entity.Property(post => post.MetaDescription).HasMaxLength(400);
            entity.HasIndex(post => post.Slug).IsUnique();
            entity.HasIndex(post => new { post.IsPublished, post.PublishedAtUtc });
            entity.HasIndex(post => new { post.Category, post.IsPublished });
        });

        builder.Entity<Testimonial>(entity =>
        {
            entity.HasKey(testimonial => testimonial.Id);
            entity.Property(testimonial => testimonial.StudentName).HasMaxLength(160).IsRequired();
            entity.Property(testimonial => testimonial.Role).HasMaxLength(200).IsRequired();
            entity.Property(testimonial => testimonial.Quote).HasMaxLength(1000).IsRequired();
            entity.Property(testimonial => testimonial.AvatarUrl).HasMaxLength(2048);
            entity.HasIndex(testimonial => new { testimonial.IsPublished, testimonial.SortOrder });
        });

        builder.Entity<MembershipPlan>(entity =>
        {
            entity.HasKey(plan => plan.Id);
            entity.Property(plan => plan.Name).HasMaxLength(120).IsRequired();
            entity.Property(plan => plan.Slug).HasMaxLength(140).IsRequired();
            entity.Property(plan => plan.Tagline).HasMaxLength(400);
            entity.Property(plan => plan.Description).HasMaxLength(2000);
            entity.Property(plan => plan.Currency).HasMaxLength(10).IsRequired();
            entity.Property(plan => plan.MonthlyPrice).HasPrecision(10, 2);
            entity.Property(plan => plan.YearlyPrice).HasPrecision(10, 2);
            entity.Property(plan => plan.FeaturesJson).HasMaxLength(4000);
            entity.Property(plan => plan.LearningResourcesJson).HasMaxLength(4000);
            entity.Property(plan => plan.CtaLabel).HasMaxLength(80);
            entity.HasIndex(plan => plan.Slug).IsUnique();
            entity.HasIndex(plan => new { plan.IsActive, plan.SortOrder });
        });

        builder.Entity<InstructorProfile>(entity =>
        {
            entity.HasKey(instructor => instructor.Id);
            entity.Property(instructor => instructor.Name).HasMaxLength(200).IsRequired();
            entity.Property(instructor => instructor.Slug).HasMaxLength(200).IsRequired();
            entity.Property(instructor => instructor.Headline).HasMaxLength(300).IsRequired();
            entity.Property(instructor => instructor.Bio).HasMaxLength(4000).IsRequired();
            entity.Property(instructor => instructor.AvatarUrl).HasMaxLength(2048);
            entity.Property(instructor => instructor.Department).HasMaxLength(100).IsRequired();
            entity.Property(instructor => instructor.SpecialtiesJson).HasMaxLength(2000);
            entity.Property(instructor => instructor.EducationJson).HasMaxLength(4000);
            entity.Property(instructor => instructor.ExperienceJson).HasMaxLength(4000);
            entity.Property(instructor => instructor.CertificationsJson).HasMaxLength(4000);
            entity.Property(instructor => instructor.TeachingPhilosophy).HasMaxLength(4000);
            entity.Property(instructor => instructor.PortfolioUrl).HasMaxLength(2048);
            entity.Property(instructor => instructor.LinkedInUrl).HasMaxLength(2048);
            entity.Property(instructor => instructor.ResearchGateUrl).HasMaxLength(2048);
            entity.Property(instructor => instructor.GoogleScholarUrl).HasMaxLength(2048);
            entity.Property(instructor => instructor.WebsiteUrl).HasMaxLength(2048);
            entity.Property(instructor => instructor.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(instructor => instructor.RevenueShareType).HasConversion<string>().HasMaxLength(24);
            entity.Property(instructor => instructor.RevenueShareValue).HasPrecision(10, 2);
            entity.Property(instructor => instructor.RevenueShareCurrency).HasMaxLength(3).IsRequired();
            entity.HasIndex(instructor => instructor.UserId).IsUnique().HasFilter("[UserId] <> '00000000-0000-0000-0000-000000000000'");
            entity.HasIndex(instructor => instructor.Slug).IsUnique();
            entity.HasIndex(instructor => instructor.Status);
            entity.HasOne(instructor => instructor.User).WithMany()
                .HasForeignKey(instructor => instructor.UserId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<FaqItem>(entity =>
        {
            entity.HasKey(faq => faq.Id);
            entity.Property(faq => faq.Question).HasMaxLength(400).IsRequired();
            entity.Property(faq => faq.Answer).HasMaxLength(4000).IsRequired();
            entity.Property(faq => faq.Category).HasMaxLength(80).IsRequired();
            entity.HasIndex(faq => new { faq.IsPublished, faq.Category, faq.SortOrder });
        });

        builder.Entity<SiteStat>(entity =>
        {
            entity.HasKey(stat => stat.Id);
            entity.Property(stat => stat.Label).HasMaxLength(120).IsRequired();
            entity.Property(stat => stat.Value).HasMaxLength(40).IsRequired();
            entity.HasIndex(stat => stat.SortOrder);
        });

        builder.Entity<LearningBenefit>(entity =>
        {
            entity.HasKey(benefit => benefit.Id);
            entity.Property(benefit => benefit.Title).HasMaxLength(160).IsRequired();
            entity.Property(benefit => benefit.Description).HasMaxLength(600).IsRequired();
            entity.Property(benefit => benefit.Icon).HasMaxLength(16);
            entity.HasIndex(benefit => benefit.SortOrder);
        });

        builder.Entity<HowItWorksStep>(entity =>
        {
            entity.HasKey(step => step.Id);
            entity.Property(step => step.Title).HasMaxLength(160).IsRequired();
            entity.Property(step => step.Description).HasMaxLength(600).IsRequired();
            entity.HasIndex(step => step.SortOrder);
        });

        builder.Entity<NewsletterSubscription>(entity =>
        {
            entity.HasKey(subscription => subscription.Id);
            entity.Property(subscription => subscription.Email).HasMaxLength(256).IsRequired();
            entity.HasIndex(subscription => subscription.Email).IsUnique();
            entity.HasIndex(subscription => subscription.CreatedAtUtc);
        });

        builder.Entity<ContactMessage>(entity =>
        {
            entity.HasKey(message => message.Id);
            entity.Property(message => message.Name).HasMaxLength(160).IsRequired();
            entity.Property(message => message.Email).HasMaxLength(256).IsRequired();
            entity.Property(message => message.Subject).HasMaxLength(200).IsRequired();
            entity.Property(message => message.Message).HasMaxLength(5000).IsRequired();
            entity.HasIndex(message => message.CreatedAtUtc);
        });

        builder.Entity<LessonContentRevision>(entity =>
        {
            entity.HasKey(revision => revision.Id);
            entity.Property(revision => revision.Title).HasMaxLength(180).IsRequired();
            entity.Property(revision => revision.Description).HasMaxLength(2000).IsRequired();
            entity.Property(revision => revision.ContentHtml).HasMaxLength(100000).IsRequired();
            entity.Property(revision => revision.ContentHtmlSanitized).HasMaxLength(100000).IsRequired();
            entity.Property(revision => revision.SourceReference).HasMaxLength(500);
            entity.Property(revision => revision.MedicalDisclaimer).HasMaxLength(2000);
            entity.Property(revision => revision.ChangeSummary).HasMaxLength(1000);
            entity.HasIndex(revision => new { revision.LessonId, revision.RevisionNumber }).IsUnique();
            entity.HasOne(revision => revision.Lesson).WithMany(lesson => lesson.ContentRevisions)
                .HasForeignKey(revision => revision.LessonId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(revision => revision.ChangedBy).WithMany()
                .HasForeignKey(revision => revision.ChangedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<LessonReview>(entity =>
        {
            entity.HasKey(review => review.Id);
            entity.Property(review => review.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(review => review.ReviewerNotes).HasMaxLength(4000);
            entity.Property(review => review.MedicalAccuracyNotes).HasMaxLength(4000);
            entity.HasIndex(review => new { review.LessonId, review.Status });
            entity.HasOne(review => review.Lesson).WithMany(lesson => lesson.Reviews)
                .HasForeignKey(review => review.LessonId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(review => review.ReviewedBy).WithMany()
                .HasForeignKey(review => review.ReviewedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<EducationalResource>(entity =>
        {
            entity.HasKey(resource => resource.Id);
            entity.Property(resource => resource.Title).HasMaxLength(200).IsRequired();
            entity.Property(resource => resource.Description).HasMaxLength(2000).IsRequired();
            entity.Property(resource => resource.FilePath).HasMaxLength(2048);
            entity.Property(resource => resource.StorageKey).HasMaxLength(500);
            entity.Property(resource => resource.OriginalFileName).HasMaxLength(500);
            entity.Property(resource => resource.ContentType).HasMaxLength(100);
            entity.Property(resource => resource.ExternalUrl).HasMaxLength(2048);
            entity.Property(resource => resource.SourceReference).HasMaxLength(500);
            entity.Property(resource => resource.Citation).HasMaxLength(1000);
            entity.Property(resource => resource.Authors).HasMaxLength(500);
            entity.Property(resource => resource.PublicationYear).HasMaxLength(10);
            entity.Property(resource => resource.Doi).HasMaxLength(200);
            entity.Property(resource => resource.Isbn).HasMaxLength(20);
            entity.Property(resource => resource.Version).HasMaxLength(20);
            entity.Property(resource => resource.Caption).HasMaxLength(500);
            entity.Property(resource => resource.AltText).HasMaxLength(500);
            entity.Property(resource => resource.ContentLanguage).HasMaxLength(10);
            entity.Property(resource => resource.Transcript).HasMaxLength(50000);
            entity.Property(resource => resource.ResourceType).HasConversion<string>().HasMaxLength(30);
            entity.Property(resource => resource.AccessLevel).HasConversion<string>().HasMaxLength(30);
            entity.HasIndex(resource => resource.LessonId);
            entity.HasIndex(resource => resource.ResourceType);
            entity.HasIndex(resource => resource.StorageKey);
            entity.HasOne(resource => resource.Lesson).WithMany(lesson => lesson.EducationalResources)
                .HasForeignKey(resource => resource.LessonId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(resource => resource.PreviousVersion).WithMany(resource => resource.NextVersions)
                .HasForeignKey(resource => resource.PreviousVersionId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<LessonCompletion>(entity =>
        {
            entity.HasKey(lc => lc.Id);
            entity.HasIndex(lc => new { lc.StudentUserId, lc.LessonId }).IsUnique();
            entity.HasOne(lc => lc.Lesson).WithMany()
                .HasForeignKey(lc => lc.LessonId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(lc => lc.Student).WithMany()
                .HasForeignKey(lc => lc.StudentUserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<LessonReference>(entity =>
        {
            entity.HasKey(lr => lr.Id);
            entity.Property(lr => lr.Title).HasMaxLength(300).IsRequired();
            entity.Property(lr => lr.Authors).HasMaxLength(500);
            entity.Property(lr => lr.PublicationYear).HasMaxLength(10);
            entity.Property(lr => lr.JournalOrPublisher).HasMaxLength(300);
            entity.Property(lr => lr.Doi).HasMaxLength(200);
            entity.Property(lr => lr.Url).HasMaxLength(2048);
            entity.Property(lr => lr.Citation).HasMaxLength(1000);
            entity.Property(lr => lr.Type).HasConversion<string>().HasMaxLength(30);
            entity.HasIndex(lr => lr.LessonId);
            entity.HasOne(lr => lr.Lesson).WithMany(lesson => lesson.LessonReferences)
                .HasForeignKey(lr => lr.LessonId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ResourceAudit>(entity =>
        {
            entity.HasKey(ra => ra.Id);
            entity.Property(ra => ra.Action).HasMaxLength(100).IsRequired();
            entity.Property(ra => ra.UserName).HasMaxLength(200);
            entity.Property(ra => ra.OldValuesJson).HasMaxLength(10000);
            entity.Property(ra => ra.NewValuesJson).HasMaxLength(10000);
            entity.Property(ra => ra.IpAddress).HasMaxLength(64);
            entity.Property(ra => ra.UserAgent).HasMaxLength(512);
            entity.HasIndex(ra => ra.ResourceId);
            entity.HasIndex(ra => ra.CreatedAtUtc);
            entity.HasOne(ra => ra.Resource).WithMany()
                .HasForeignKey(ra => ra.ResourceId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(ra => ra.User).WithMany()
                .HasForeignKey(ra => ra.UserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<ExternalLinkValidation>(entity =>
        {
            entity.HasKey(elv => elv.Id);
            entity.Property(elv => elv.Url).HasMaxLength(2048).IsRequired();
            entity.Property(elv => elv.ErrorMessage).HasMaxLength(1000);
            entity.Property(elv => elv.FinalUrl).HasMaxLength(2048);
            entity.HasIndex(elv => elv.LessonId);
            entity.HasIndex(elv => elv.CheckedAtUtc);
            entity.HasOne(elv => elv.Lesson).WithMany()
                .HasForeignKey(elv => elv.LessonId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ContentAccessRule>(entity =>
        {
            entity.HasKey(rule => rule.Id);
            entity.Property(rule => rule.Role).HasMaxLength(100);
            entity.Property(rule => rule.DepartmentId).HasMaxLength(100);
            entity.HasIndex(rule => rule.LessonId);
            entity.HasOne(rule => rule.Lesson).WithMany(lesson => lesson.AccessRules)
                .HasForeignKey(rule => rule.LessonId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<MedicalContentSource>(entity =>
        {
            entity.HasKey(source => source.Id);
            entity.Property(source => source.SourceName).HasMaxLength(200).IsRequired();
            entity.Property(source => source.SourceType).HasMaxLength(100);
            entity.Property(source => source.SourceUrl).HasMaxLength(2048);
            entity.Property(source => source.Author).HasMaxLength(200);
            entity.Property(source => source.Citation).HasMaxLength(1000);
            entity.HasIndex(source => source.LessonId);
            entity.HasOne(source => source.Lesson).WithMany(lesson => lesson.MedicalSources)
                .HasForeignKey(source => source.LessonId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<LessonNote>(entity =>
        {
            entity.HasKey(note => note.Id);
            entity.Property(note => note.Content).HasMaxLength(10000).IsRequired();
            entity.HasIndex(note => new { note.StudentUserId, note.LessonId }).IsUnique();
            entity.HasOne(note => note.Student).WithMany()
                .HasForeignKey(note => note.StudentUserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(note => note.Lesson).WithMany()
                .HasForeignKey(note => note.LessonId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<LessonBookmark>(entity =>
        {
            entity.HasKey(bookmark => bookmark.Id);
            entity.Property(bookmark => bookmark.ResourceId).HasMaxLength(128);
            entity.Property(bookmark => bookmark.Note).HasMaxLength(500);
            entity.Property(bookmark => bookmark.Type).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(bookmark => new { bookmark.StudentUserId, bookmark.LessonId, bookmark.Type, bookmark.ResourceId }).IsUnique();
            entity.HasOne(bookmark => bookmark.Student).WithMany()
                .HasForeignKey(bookmark => bookmark.StudentUserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(bookmark => bookmark.Lesson).WithMany()
                .HasForeignKey(bookmark => bookmark.LessonId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Achievement>(entity =>
        {
            entity.HasKey(achievement => achievement.Id);
            entity.Property(achievement => achievement.Code).HasMaxLength(64).IsRequired();
            entity.HasIndex(achievement => achievement.Code).IsUnique();
            entity.Property(achievement => achievement.Title).HasMaxLength(128).IsRequired();
            entity.Property(achievement => achievement.Description).HasMaxLength(500).IsRequired();
            entity.Property(achievement => achievement.IconUrl).HasMaxLength(512);
            entity.Property(achievement => achievement.Category).HasConversion<string>().HasMaxLength(24);
            entity.Property(achievement => achievement.Trigger).HasConversion<string>().HasMaxLength(32);
            entity.Property(achievement => achievement.TriggerMetadata).HasMaxLength(512);
            entity.HasIndex(achievement => achievement.IsActive);
        });

builder.Entity<StudentAchievement>(entity =>
        {
            entity.HasKey(sa => sa.Id);
            entity.HasIndex(sa => new { sa.StudentUserId, sa.AchievementId }).IsUnique();
            entity.HasOne(sa => sa.Student).WithMany()
                .HasForeignKey(sa => sa.StudentUserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(sa => sa.Achievement).WithMany(achievement => achievement.StudentAchievements)
                .HasForeignKey(sa => sa.AchievementId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Quiz>(entity =>
        {
            entity.HasKey(quiz => quiz.Id);
            entity.Property(quiz => quiz.Title).HasMaxLength(200).IsRequired();
            entity.Property(quiz => quiz.Description).HasMaxLength(2000);
            entity.Property(quiz => quiz.Instructions).HasMaxLength(5000);
            entity.Property(quiz => quiz.GradingMode).HasConversion<string>().HasMaxLength(24);
            entity.Property(quiz => quiz.ResultVisibility).HasConversion<string>().HasMaxLength(24);
            entity.Property(quiz => quiz.NegativeMarkPenaltyPercent).HasPrecision(5, 2);
            entity.HasIndex(quiz => new { quiz.CourseId, quiz.Title });
            entity.HasIndex(quiz => new { quiz.CourseId, quiz.SectionId, quiz.LessonId });
            entity.HasOne(quiz => quiz.Course).WithMany()
                .HasForeignKey(quiz => quiz.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(quiz => quiz.Section).WithMany()
                .HasForeignKey(quiz => quiz.SectionId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(quiz => quiz.Lesson).WithMany()
                .HasForeignKey(quiz => quiz.LessonId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(quiz => quiz.CreatedBy).WithMany()
                .HasForeignKey(quiz => quiz.CreatedByUserId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<QuizQuestion>(entity =>
        {
            entity.HasKey(qq => qq.Id);
            entity.Property(qq => qq.Marks).HasPrecision(10, 2);
            entity.Property(qq => qq.NegativeMarks).HasPrecision(10, 2);
            entity.HasIndex(qq => new { qq.QuizId, qq.Position }).IsUnique();
            entity.HasOne(qq => qq.Quiz).WithMany(quiz => quiz.QuizQuestions)
                .HasForeignKey(qq => qq.QuizId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(qq => qq.QuestionBankQuestion).WithMany(q => q.QuizQuestions)
                .HasForeignKey(qq => qq.QuestionBankQuestionId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<QuizAttempt>(entity =>
        {
            entity.HasKey(qa => qa.Id);
            entity.Property(qa => qa.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(qa => qa.TotalMarksObtained).HasPrecision(10, 2);
            entity.Property(qa => qa.TotalMarksAvailable).HasPrecision(10, 2);
            entity.HasIndex(qa => new { qa.QuizId, qa.StudentUserId, qa.AttemptNumber });
            entity.HasOne(qa => qa.Quiz).WithMany(quiz => quiz.Attempts)
                .HasForeignKey(qa => qa.QuizId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(qa => qa.Student).WithMany()
                .HasForeignKey(qa => qa.StudentUserId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(qa => qa.GradedBy).WithMany()
                .HasForeignKey(qa => qa.GradedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<QuizAnswer>(entity =>
        {
            entity.HasKey(qa => qa.Id);
            entity.Property(qa => qa.TextAnswer).HasMaxLength(5000);
            entity.Property(qa => qa.TextResponse).HasMaxLength(10000);
            entity.Property(qa => qa.MatchingPairsJson).HasMaxLength(5000);
            entity.Property(qa => qa.OrderingJson).HasMaxLength(5000);
            entity.Property(qa => qa.CaseResponseJson).HasMaxLength(10000);
            entity.Property(qa => qa.MarksObtained).HasPrecision(10, 2);
            entity.Property(qa => qa.NegativeMarksApplied).HasPrecision(10, 2);
            entity.HasIndex(qa => new { qa.AttemptId, qa.QuizQuestionId }).IsUnique();
            entity.HasOne(qa => qa.Attempt).WithMany(a => a.Answers)
                .HasForeignKey(qa => qa.AttemptId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(qa => qa.QuizQuestion).WithMany()
                .HasForeignKey(qa => qa.QuizQuestionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(qa => qa.QuestionBankQuestion).WithMany()
                .HasForeignKey(qa => qa.QuestionBankQuestionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(qa => qa.GradedBy).WithMany()
                .HasForeignKey(qa => qa.GradedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        // Exam entities
        builder.Entity<Exam>(entity =>
        {
            entity.HasKey(exam => exam.Id);
            entity.Property(exam => exam.Title).HasMaxLength(200).IsRequired();
            entity.Property(exam => exam.Description).HasMaxLength(2000);
            entity.Property(exam => exam.Instructions).HasMaxLength(5000);
            entity.Property(exam => exam.ResultVisibility).HasConversion<string>().HasMaxLength(24);
            entity.Property(exam => exam.NegativeMarkPenaltyPercent).HasPrecision(5, 2);
            entity.Property(exam => exam.ProctoringConfigJson).HasMaxLength(5000);
            entity.Property(exam => exam.Status).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(exam => new { exam.CourseId, exam.Title });
            entity.HasIndex(exam => new { exam.CourseId, exam.SectionId, exam.LessonId });
            entity.HasIndex(exam => new { exam.AvailableFromUtc, exam.AvailableUntilUtc });
            entity.HasOne(exam => exam.Course).WithMany()
                .HasForeignKey(exam => exam.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(exam => exam.Section).WithMany()
                .HasForeignKey(exam => exam.SectionId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(exam => exam.Lesson).WithMany()
                .HasForeignKey(exam => exam.LessonId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(exam => exam.CreatedBy).WithMany()
                .HasForeignKey(exam => exam.CreatedByUserId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<ExamQuestion>(entity =>
        {
            entity.HasKey(eq => eq.Id);
            entity.Property(eq => eq.Marks).HasPrecision(10, 2);
            entity.Property(eq => eq.NegativeMarks).HasPrecision(10, 2);
            entity.HasIndex(eq => new { eq.ExamId, eq.Position }).IsUnique();
            entity.HasOne(eq => eq.Exam).WithMany(exam => exam.ExamQuestions)
                .HasForeignKey(eq => eq.ExamId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(eq => eq.QuestionBankQuestion).WithMany()
                .HasForeignKey(eq => eq.QuestionBankQuestionId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ExamAttempt>(entity =>
        {
            entity.HasKey(ea => ea.Id);
            entity.Property(ea => ea.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(ea => ea.TotalMarksObtained).HasPrecision(10, 2);
            entity.Property(ea => ea.TotalMarksAvailable).HasPrecision(10, 2);
            entity.HasIndex(ea => new { ea.ExamId, ea.StudentUserId, ea.AttemptNumber });
            entity.HasOne(ea => ea.Exam).WithMany(exam => exam.Attempts)
                .HasForeignKey(ea => ea.ExamId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(ea => ea.Student).WithMany()
                .HasForeignKey(ea => ea.StudentUserId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(ea => ea.GradedBy).WithMany()
                .HasForeignKey(ea => ea.GradedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<ExamAnswer>(entity =>
        {
            entity.HasKey(ea => ea.Id);
            entity.Property(ea => ea.Type).HasConversion<string>().HasMaxLength(24);
            entity.Property(ea => ea.TextAnswer).HasMaxLength(5000);
            entity.Property(ea => ea.TextResponse).HasMaxLength(10000);
            entity.Property(ea => ea.MatchingPairsJson).HasMaxLength(5000);
            entity.Property(ea => ea.OrderingJson).HasMaxLength(5000);
            entity.Property(ea => ea.CaseResponseJson).HasMaxLength(10000);
            entity.Property(ea => ea.MarksObtained).HasPrecision(10, 2);
            entity.Property(ea => ea.NegativeMarksApplied).HasPrecision(10, 2);
            entity.HasIndex(ea => new { ea.AttemptId, ea.ExamQuestionId }).IsUnique();
            entity.HasOne(ea => ea.Attempt).WithMany(a => a.Answers)
                .HasForeignKey(ea => ea.AttemptId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(ea => ea.ExamQuestion).WithMany()
                .HasForeignKey(ea => ea.ExamQuestionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(ea => ea.QuestionBankQuestion).WithMany()
                .HasForeignKey(ea => ea.QuestionBankQuestionId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(ea => ea.GradedBy).WithMany()
                .HasForeignKey(ea => ea.GradedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<ExamAuditEvent>(entity =>
        {
            entity.HasKey(eae => eae.Id);
            entity.Property(eae => eae.EventType).HasConversion<string>().HasMaxLength(32);
            entity.Property(eae => eae.DetailsJson).HasMaxLength(5000);
            entity.Property(eae => eae.IpAddress).HasMaxLength(45);
            entity.Property(eae => eae.UserAgent).HasMaxLength(500);
            entity.HasIndex(eae => new { eae.AttemptId, eae.TimestampUtc });
            entity.HasOne(eae => eae.Attempt).WithMany(a => a.AuditEvents)
                .HasForeignKey(eae => eae.AttemptId).OnDelete(DeleteBehavior.Cascade);
        });

        // Question Bank entities
        builder.Entity<QuestionCategory>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).HasMaxLength(100).IsRequired();
            entity.Property(c => c.Description).HasMaxLength(500);
            entity.Property(c => c.IconUrl).HasMaxLength(512);
            entity.HasIndex(c => c.Name).IsUnique();
        });

        builder.Entity<QuestionTopic>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Name).HasMaxLength(100).IsRequired();
            entity.Property(t => t.Description).HasMaxLength(500);
            entity.HasIndex(t => new { t.CategoryId, t.Name }).IsUnique();
            entity.HasOne(t => t.Category).WithMany(c => c.Topics)
                .HasForeignKey(t => t.CategoryId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<QuestionTag>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Name).HasMaxLength(50).IsRequired();
            entity.Property(t => t.Color).HasMaxLength(7);
            entity.HasIndex(t => t.Name).IsUnique();
        });

        builder.Entity<QuestionBankQuestionTag>(entity =>
        {
            entity.HasKey(qt => new { qt.QuestionId, qt.TagId });
            entity.HasOne(qt => qt.Question).WithMany(q => q.Tags)
                .HasForeignKey(qt => qt.QuestionId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(qt => qt.Tag).WithMany(t => t.QuestionTags)
                .HasForeignKey(qt => qt.TagId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<QuestionBankQuestion>(entity =>
        {
            entity.HasKey(q => q.Id);
            entity.Property(q => q.Type).HasConversion<string>().HasMaxLength(24);
            entity.Property(q => q.Difficulty).HasConversion<string>().HasMaxLength(24);
            entity.Property(q => q.Prompt).HasMaxLength(5000).IsRequired();
            entity.Property(q => q.Explanation).HasMaxLength(5000);
            entity.Property(q => q.Reference).HasMaxLength(2048);
            entity.Property(q => q.ImageUrl).HasMaxLength(2048);
            entity.Property(q => q.Marks).HasPrecision(10, 2);
            entity.Property(q => q.NegativeMarks).HasPrecision(10, 2);
            entity.HasIndex(q => new { q.CategoryId, q.TopicId, q.IsActive });
            entity.HasOne(q => q.Category).WithMany(c => c.Questions)
                .HasForeignKey(q => q.CategoryId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(q => q.Topic).WithMany(t => t.Questions)
                .HasForeignKey(q => q.TopicId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(q => q.CreatedBy).WithMany()
                .HasForeignKey(q => q.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(q => q.PreviousVersion).WithMany()
                .HasForeignKey(q => q.PreviousVersionId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<QuestionBankQuestionVersion>(entity =>
        {
            entity.HasKey(v => v.Id);
            entity.Property(v => v.Type).HasConversion<string>().HasMaxLength(24);
            entity.Property(v => v.Prompt).HasMaxLength(5000).IsRequired();
            entity.Property(v => v.Explanation).HasMaxLength(5000);
            entity.Property(v => v.Reference).HasMaxLength(2048);
            entity.Property(v => v.ImageUrl).HasMaxLength(2048);
            entity.Property(v => v.Marks).HasPrecision(10, 2);
            entity.Property(v => v.NegativeMarks).HasPrecision(10, 2);
            entity.HasIndex(v => new { v.QuestionId, v.Version }).IsUnique();
            entity.HasOne(v => v.Question).WithMany(q => q.Versions)
                .HasForeignKey(v => v.QuestionId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(v => v.CreatedBy).WithMany()
                .HasForeignKey(v => v.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<QuestionBankOption>(entity =>
        {
            entity.HasKey(o => o.Id);
            entity.Property(o => o.Text).HasMaxLength(2000).IsRequired();
            entity.Property(o => o.Explanation).HasMaxLength(2000);
            entity.Property(o => o.ImageUrl).HasMaxLength(2048);
            entity.Property(o => o.MatchText).HasMaxLength(500);
            entity.HasIndex(o => new { o.QuestionId, o.Position }).IsUnique();
            entity.HasOne(o => o.Question).WithMany(q => q.Options)
                .HasForeignKey(o => o.QuestionId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<StudentAchievement>(entity =>
        {
            entity.HasKey(sa => sa.Id);
            entity.HasIndex(sa => new { sa.StudentUserId, sa.AchievementId }).IsUnique();
            entity.HasOne(sa => sa.Student).WithMany()
                .HasForeignKey(sa => sa.StudentUserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(sa => sa.Achievement).WithMany(achievement => achievement.StudentAchievements)
                .HasForeignKey(sa => sa.AchievementId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Invoice>(entity =>
        {
            entity.HasKey(invoice => invoice.Id);
            entity.Property(invoice => invoice.InvoiceNumber).HasMaxLength(50).IsRequired();
            entity.Property(invoice => invoice.Currency).HasMaxLength(3).IsRequired();
            entity.Property(invoice => invoice.Notes).HasMaxLength(2000);
            entity.Property(invoice => invoice.Subtotal).HasPrecision(10, 2);
            entity.Property(invoice => invoice.DiscountAmount).HasPrecision(10, 2);
            entity.Property(invoice => invoice.TaxAmount).HasPrecision(10, 2);
            entity.Property(invoice => invoice.TotalAmount).HasPrecision(10, 2);
            entity.Property(invoice => invoice.PaidAmount).HasPrecision(10, 2);
            entity.Property(invoice => invoice.RefundedAmount).HasPrecision(10, 2);
            entity.HasIndex(invoice => invoice.InvoiceNumber).IsUnique();
            entity.HasIndex(invoice => invoice.StudentUserId);
            entity.HasIndex(invoice => invoice.OrganizationId);
            entity.HasIndex(invoice => invoice.Status);
            entity.HasIndex(invoice => invoice.InvoiceDateUtc);
            entity.HasOne(invoice => invoice.Student).WithMany()
                .HasForeignKey(invoice => invoice.StudentUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(invoice => invoice.Organization).WithMany()
                .HasForeignKey(invoice => invoice.OrganizationId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<InvoiceLine>(entity =>
        {
            entity.HasKey(line => line.Id);
            entity.Property(line => line.Description).HasMaxLength(300).IsRequired();
            entity.Property(line => line.UnitPrice).HasPrecision(10, 2);
            entity.Property(line => line.DiscountAmount).HasPrecision(10, 2);
            entity.Property(line => line.LineTotal).HasPrecision(10, 2);
            entity.HasIndex(line => line.InvoiceId);
            entity.HasOne(line => line.Invoice).WithMany(invoice => invoice.Lines)
                .HasForeignKey(line => line.InvoiceId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(line => line.Course).WithMany()
                .HasForeignKey(line => line.CourseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(line => line.MembershipPlan).WithMany()
                .HasForeignKey(line => line.MembershipPlanId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(line => line.Subscription).WithMany()
                .HasForeignKey(line => line.SubscriptionId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Refund>(entity =>
        {
            entity.HasKey(refund => refund.Id);
            entity.Property(refund => refund.Currency).HasMaxLength(3).IsRequired();
            entity.Property(refund => refund.ReasonNotes).HasMaxLength(2000);
            entity.Property(refund => refund.SupportingDocumentsJson).HasMaxLength(8000);
            entity.Property(refund => refund.ReviewNotes).HasMaxLength(2000);
            entity.Property(refund => refund.Amount).HasPrecision(10, 2);
            entity.HasIndex(refund => refund.InvoiceId);
            entity.HasIndex(refund => refund.RequestedByUserId);
            entity.HasIndex(refund => refund.Status);
            entity.HasOne(refund => refund.Invoice).WithMany(invoice => invoice.Refunds)
                .HasForeignKey(refund => refund.InvoiceId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(refund => refund.RequestedBy).WithMany()
                .HasForeignKey(refund => refund.RequestedByUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(refund => refund.ReviewedBy).WithMany()
                .HasForeignKey(refund => refund.ReviewedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<RefundLine>(entity =>
        {
            entity.HasKey(line => line.Id);
            entity.Property(line => line.Amount).HasPrecision(10, 2);
            entity.Property(line => line.Notes).HasMaxLength(500);
            entity.HasIndex(line => line.RefundId);
            entity.HasOne(line => line.Refund).WithMany(refund => refund.Lines)
                .HasForeignKey(line => line.RefundId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(line => line.InvoiceLine).WithMany()
                .HasForeignKey(line => line.InvoiceLineId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<RefundPolicy>(entity =>
        {
            entity.HasKey(policy => policy.Id);
            entity.Property(policy => policy.Name).HasMaxLength(120).IsRequired();
            entity.Property(policy => policy.Description).HasMaxLength(1000);
            entity.HasIndex(policy => policy.IsActive);
        });

builder.Entity<FinancialSettings>(entity =>
        {
            entity.HasKey(settings => settings.Id);
            entity.Property(settings => settings.DefaultCurrency).HasMaxLength(3).IsRequired();
            entity.Property(settings => settings.InvoiceNumberPrefix).HasMaxLength(10).IsRequired();
            entity.Property(settings => settings.CompanyName).HasMaxLength(200).IsRequired();
            entity.Property(settings => settings.CompanyAddress).HasMaxLength(1000);
            entity.Property(settings => settings.CompanyTaxId).HasMaxLength(100);
            entity.Property(settings => settings.ReceiptFooterText).HasMaxLength(1000);
        });

        builder.Entity<InstructorCourseAssignment>(entity =>
        {
            entity.HasKey(assignment => assignment.Id);
            entity.Property(assignment => assignment.Role).HasMaxLength(50).IsRequired();
            entity.HasIndex(assignment => new { assignment.InstructorProfileId, assignment.CourseId }).IsUnique();
            entity.HasOne(assignment => assignment.InstructorProfile).WithMany(p => p.CourseAssignments)
                .HasForeignKey(assignment => assignment.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(assignment => assignment.Course).WithMany()
                .HasForeignKey(assignment => assignment.CourseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(assignment => assignment.AssignedBy).WithMany()
                .HasForeignKey(assignment => assignment.AssignedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<InstructorEarnings>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Currency).HasMaxLength(3).IsRequired();
            entity.Property(e => e.GrossAmount).HasPrecision(10, 2);
            entity.Property(e => e.InstructorShare).HasPrecision(10, 2);
            entity.Property(e => e.PlatformFee).HasPrecision(10, 2);
            entity.HasIndex(e => e.InstructorProfileId);
            entity.HasIndex(e => e.CourseId);
            entity.HasIndex(e => e.PaymentOrderId);
            entity.HasIndex(e => e.PayoutId);
            entity.HasOne(e => e.InstructorProfile).WithMany(p => p.Earnings)
                .HasForeignKey(e => e.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Course).WithMany()
                .HasForeignKey(e => e.CourseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.PaymentOrder).WithMany()
                .HasForeignKey(e => e.PaymentOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.Payout).WithMany(p => p.Earnings)
                .HasForeignKey(e => e.PayoutId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<InstructorPayout>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Currency).HasMaxLength(3).IsRequired();
            entity.Property(p => p.Amount).HasPrecision(10, 2);
            entity.Property(p => p.PaymentReference).HasMaxLength(200);
            entity.Property(p => p.Notes).HasMaxLength(2000);
            entity.HasIndex(p => p.InstructorProfileId);
            entity.HasIndex(p => p.Status);
            entity.HasOne(p => p.InstructorProfile).WithMany(ip => ip.Payouts)
                .HasForeignKey(p => p.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<LiveClass>(entity =>
        {
            entity.HasKey(lc => lc.Id);
            entity.Property(lc => lc.Title).HasMaxLength(200).IsRequired();
            entity.Property(lc => lc.Description).HasMaxLength(2000);
            entity.Property(lc => lc.MeetingUrl).HasMaxLength(2048);
            entity.Property(lc => lc.MeetingPassword).HasMaxLength(200);
            entity.Property(lc => lc.RecordingUrl).HasMaxLength(2048);
            entity.Property(lc => lc.RecordingPassword).HasMaxLength(200);
            entity.Property(lc => lc.TimeZone).HasMaxLength(80).IsRequired();
            entity.Property(lc => lc.ProviderMeetingId).HasMaxLength(200);
            entity.Property(lc => lc.JoinInstructions).HasMaxLength(2000);
            entity.Property(lc => lc.RecurrenceRule).HasMaxLength(200);
            entity.HasIndex(lc => lc.CourseId);
            entity.HasIndex(lc => lc.InstructorProfileId);
            entity.HasIndex(lc => lc.ScheduledAtUtc);
            entity.HasIndex(lc => lc.Status);
            entity.HasOne(lc => lc.Course).WithMany()
                .HasForeignKey(lc => lc.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(lc => lc.Section).WithMany()
                .HasForeignKey(lc => lc.SectionId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(lc => lc.InstructorProfile).WithMany()
                .HasForeignKey(lc => lc.InstructorProfileId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<LiveClassRegistration>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.HasIndex(r => new { r.LiveClassId, r.StudentUserId }).IsUnique();
            entity.HasOne(r => r.LiveClass).WithMany(lc => lc.Registrations)
                .HasForeignKey(r => r.LiveClassId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(r => r.Student).WithMany()
                .HasForeignKey(r => r.StudentUserId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<LiveClassRecording>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Url).HasMaxLength(2048);
            entity.Property(r => r.Password).HasMaxLength(200);
            entity.HasIndex(r => r.LiveClassId);
            entity.HasOne(r => r.LiveClass).WithMany(lc => lc.Recordings)
                .HasForeignKey(r => r.LiveClassId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<LiveClassAttendee>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.HasIndex(a => new { a.LiveClassId, a.StudentUserId }).IsUnique();
            entity.HasOne(a => a.LiveClass).WithMany(lc => lc.Attendees)
                .HasForeignKey(a => a.LiveClassId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(a => a.Student).WithMany()
                .HasForeignKey(a => a.StudentUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<MeetingWebhookEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.Provider, e.EventId }).IsUnique();
            entity.Property(e => e.EventId).HasMaxLength(200).IsRequired();
            entity.Property(e => e.EventType).HasMaxLength(100).IsRequired();
            entity.Property(e => e.MeetingId).HasMaxLength(200);
            entity.Property(e => e.PayloadJson).IsRequired();
        });

        builder.Entity<Announcement>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Title).HasMaxLength(200).IsRequired();
            entity.Property(a => a.Content).HasMaxLength(4000).IsRequired();
            entity.HasIndex(a => a.CourseId);
            entity.HasIndex(a => a.InstructorProfileId);
            entity.HasIndex(a => a.PublishedAtUtc);
            entity.HasOne(a => a.Course).WithMany()
                .HasForeignKey(a => a.CourseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(a => a.Section).WithMany()
                .HasForeignKey(a => a.SectionId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(a => a.InstructorProfile).WithMany()
                .HasForeignKey(a => a.InstructorProfileId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<InstructorResource>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Title).HasMaxLength(200).IsRequired();
            entity.Property(r => r.Description).HasMaxLength(2000);
            entity.Property(r => r.FileUrl).HasMaxLength(2048).IsRequired();
            entity.Property(r => r.ContentType).HasMaxLength(100).IsRequired();
            entity.Property(r => r.FileSizeBytes).HasDefaultValue(0L);
            entity.HasIndex(r => r.InstructorProfileId);
            entity.HasIndex(r => r.CourseId);
            entity.HasOne(r => r.InstructorProfile).WithMany()
                .HasForeignKey(r => r.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(r => r.Course).WithMany()
                .HasForeignKey(r => r.CourseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.Section).WithMany()
                .HasForeignKey(r => r.SectionId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(r => r.Lesson).WithMany()
                .HasForeignKey(r => r.LessonId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<ForumDiscussion>(entity =>
        {
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Title).HasMaxLength(180).IsRequired();
            entity.Property(d => d.Body).HasMaxLength(20000).IsRequired();
            entity.Property(d => d.Tags).HasMaxLength(300);
            entity.Property(d => d.Category).HasConversion<string>().HasMaxLength(32);
            entity.Property(d => d.Status).HasConversion<string>().HasMaxLength(16);
            entity.HasIndex(d => new { d.Status, d.IsPinned, d.LastActivityAtUtc });
            entity.HasIndex(d => d.Category);
            entity.HasIndex(d => d.CourseId);
            entity.HasIndex(d => d.AuthorUserId);
            entity.HasOne(d => d.Author).WithMany()
                .HasForeignKey(d => d.AuthorUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(d => d.Course).WithMany()
                .HasForeignKey(d => d.CourseId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(d => d.Lesson).WithMany()
                .HasForeignKey(d => d.LessonId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<ForumReply>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Body).HasMaxLength(20000).IsRequired();
            entity.Property(r => r.Status).HasConversion<string>().HasMaxLength(16);
            entity.HasIndex(r => new { r.DiscussionId, r.CreatedAtUtc });
            entity.HasIndex(r => r.ParentReplyId);
            entity.HasOne(r => r.Discussion).WithMany(d => d.Replies)
                .HasForeignKey(r => r.DiscussionId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(r => r.ParentReply).WithMany()
                .HasForeignKey(r => r.ParentReplyId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(r => r.Author).WithMany()
                .HasForeignKey(r => r.AuthorUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ForumVote>(entity =>
        {
            entity.HasKey(v => v.Id);
            entity.HasIndex(v => new { v.DiscussionId, v.UserId });
            entity.HasIndex(v => new { v.ReplyId, v.UserId });
            entity.HasOne(v => v.Discussion).WithMany(d => d.Votes)
                .HasForeignKey(v => v.DiscussionId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(v => v.Reply).WithMany(r => r.Votes)
                .HasForeignKey(v => v.ReplyId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(v => v.User).WithMany()
                .HasForeignKey(v => v.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ForumAttachment>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.FileName).HasMaxLength(260).IsRequired();
            entity.Property(a => a.ContentType).HasMaxLength(120).IsRequired();
            entity.Property(a => a.DataUrl).HasMaxLength(4_000_000).IsRequired();
            entity.HasIndex(a => a.DiscussionId);
            entity.HasIndex(a => a.ReplyId);
            entity.HasOne(a => a.Discussion).WithMany(d => d.Attachments)
                .HasForeignKey(a => a.DiscussionId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(a => a.Reply).WithMany(r => r.Attachments)
                .HasForeignKey(a => a.ReplyId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(a => a.Uploader).WithMany()
                .HasForeignKey(a => a.UploaderUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ForumReport>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Details).HasMaxLength(2000);
            entity.Property(r => r.ResolutionNotes).HasMaxLength(2000);
            entity.Property(r => r.Reason).HasConversion<string>().HasMaxLength(32);
            entity.Property(r => r.Status).HasConversion<string>().HasMaxLength(16);
            entity.HasIndex(r => new { r.Status, r.CreatedAtUtc });
            entity.HasIndex(r => r.DiscussionId);
            entity.HasIndex(r => r.ReplyId);
            entity.HasOne(r => r.Reporter).WithMany()
                .HasForeignKey(r => r.ReporterUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.ReviewedBy).WithMany()
                .HasForeignKey(r => r.ReviewedByUserId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(r => r.Discussion).WithMany()
                .HasForeignKey(r => r.DiscussionId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(r => r.Reply).WithMany()
                .HasForeignKey(r => r.ReplyId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<ForumModerationAction>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Reason).HasMaxLength(2000).IsRequired();
            entity.Property(a => a.Action).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(a => a.TargetUserId);
            entity.HasIndex(a => a.DiscussionId);
            entity.HasIndex(a => a.CreatedAtUtc);
            entity.HasOne(a => a.Moderator).WithMany()
                .HasForeignKey(a => a.ModeratorUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(a => a.TargetUser).WithMany()
                .HasForeignKey(a => a.TargetUserId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<ForumPostingSuspension>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Reason).HasMaxLength(2000).IsRequired();
            entity.HasIndex(s => new { s.UserId, s.IsActive });
            entity.HasOne(s => s.User).WithMany()
                .HasForeignKey(s => s.UserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(s => s.IssuedBy).WithMany()
                .HasForeignKey(s => s.IssuedByUserId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<MessageConversation>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Kind).HasConversion<string>().HasMaxLength(16);
            entity.Property(c => c.Subject).HasMaxLength(200);
            entity.HasIndex(c => c.LastMessageAtUtc);
            entity.HasIndex(c => c.CreatedByUserId);
            entity.HasOne(c => c.CreatedBy).WithMany()
                .HasForeignKey(c => c.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<MessageParticipant>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.HasIndex(p => new { p.ConversationId, p.UserId }).IsUnique();
            entity.HasIndex(p => p.UserId);
            entity.HasOne(p => p.Conversation).WithMany(c => c.Participants)
                .HasForeignKey(p => p.ConversationId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(p => p.User).WithMany()
                .HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Message>(entity =>
        {
            entity.HasKey(m => m.Id);
            entity.Property(m => m.Body).HasMaxLength(20000).IsRequired();
            entity.Property(m => m.Status).HasConversion<string>().HasMaxLength(16);
            entity.HasIndex(m => new { m.ConversationId, m.CreatedAtUtc });
            entity.HasIndex(m => m.SenderUserId);
            entity.HasOne(m => m.Conversation).WithMany(c => c.Messages)
                .HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(m => m.Sender).WithMany()
                .HasForeignKey(m => m.SenderUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<MessageAttachment>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.FileName).HasMaxLength(260).IsRequired();
            entity.Property(a => a.ContentType).HasMaxLength(120).IsRequired();
            entity.Property(a => a.DataUrl).HasMaxLength(4_000_000).IsRequired();
            entity.HasIndex(a => a.MessageId);
            entity.HasOne(a => a.Message).WithMany(m => m.Attachments)
                .HasForeignKey(a => a.MessageId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(a => a.Uploader).WithMany()
                .HasForeignKey(a => a.UploaderUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<MessageBlock>(entity =>
        {
            entity.HasKey(b => b.Id);
            entity.HasIndex(b => new { b.BlockerUserId, b.BlockedUserId }).IsUnique();
            entity.HasIndex(b => b.BlockedUserId);
            entity.HasOne(b => b.Blocker).WithMany()
                .HasForeignKey(b => b.BlockerUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(b => b.BlockedUser).WithMany()
                .HasForeignKey(b => b.BlockedUserId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<MessageReport>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Details).HasMaxLength(2000);
            entity.Property(r => r.ResolutionNotes).HasMaxLength(2000);
            entity.Property(r => r.Reason).HasConversion<string>().HasMaxLength(32);
            entity.Property(r => r.Status).HasConversion<string>().HasMaxLength(16);
            entity.HasIndex(r => new { r.Status, r.CreatedAtUtc });
            entity.HasIndex(r => r.ConversationId);
            entity.HasOne(r => r.Reporter).WithMany()
                .HasForeignKey(r => r.ReporterUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(r => r.ReviewedBy).WithMany()
                .HasForeignKey(r => r.ReviewedByUserId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(r => r.Conversation).WithMany()
                .HasForeignKey(r => r.ConversationId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(r => r.Message).WithMany()
                .HasForeignKey(r => r.MessageId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<NotificationDeliveryJob>(entity =>
        {
            entity.HasKey(j => j.Id);
            entity.Property(j => j.Channel).HasConversion<string>().HasMaxLength(16);
            entity.Property(j => j.Status).HasConversion<string>().HasMaxLength(16);
            entity.Property(j => j.LastError).HasMaxLength(2000);
            entity.Property(j => j.ProviderMessageId).HasMaxLength(200);
            entity.HasIndex(j => new { j.Status, j.NextAttemptAtUtc });
            entity.HasIndex(j => j.NotificationId);
            entity.HasOne(j => j.Notification).WithMany(n => n.Deliveries)
                .HasForeignKey(j => j.NotificationId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<NotificationPreference>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Category).HasConversion<string>().HasMaxLength(40);
            entity.HasIndex(p => new { p.UserId, p.Category }).IsUnique();
            entity.HasOne(p => p.User).WithMany()
                .HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<EmailTemplate>(entity =>
        {
            entity.HasKey(t => t.Id);
            entity.Property(t => t.Key).HasMaxLength(80).IsRequired();
            entity.Property(t => t.Culture).HasMaxLength(10).IsRequired();
            entity.Property(t => t.Subject).HasMaxLength(200).IsRequired();
            entity.Property(t => t.BodyHtml).HasMaxLength(20000).IsRequired();
            entity.HasIndex(t => new { t.Key, t.Culture }).IsUnique();
        });

        builder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.ActorEmail).HasMaxLength(256);
            entity.Property(a => a.Action).HasMaxLength(120).IsRequired();
            entity.Property(a => a.EntityType).HasMaxLength(80);
            entity.Property(a => a.EntityId).HasMaxLength(64);
            entity.Property(a => a.Detail).HasMaxLength(4000);
            entity.Property(a => a.IpAddress).HasMaxLength(64);
            entity.HasIndex(a => a.CreatedAtUtc);
            entity.HasIndex(a => new { a.EntityType, a.EntityId });
        });

        builder.Entity<SiteSetting>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Key).HasMaxLength(120).IsRequired();
            entity.Property(s => s.Value).HasMaxLength(8000).IsRequired();
            entity.HasIndex(s => s.Key).IsUnique();
        });

        builder.Entity<NavigationItem>(entity =>
        {
            entity.HasKey(n => n.Id);
            entity.Property(n => n.Label).HasMaxLength(80).IsRequired();
            entity.Property(n => n.Url).HasMaxLength(512).IsRequired();
            entity.Property(n => n.Location).HasMaxLength(16).IsRequired();
            entity.HasIndex(n => new { n.Location, n.SortOrder });
        });

        builder.Entity<SiteAnnouncement>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Title).HasMaxLength(180).IsRequired();
            entity.Property(a => a.Body).HasMaxLength(2000).IsRequired();
            entity.Property(a => a.Link).HasMaxLength(512);
            entity.HasIndex(a => a.PublishAtUtc);
        });

        builder.Entity<AiUsageRecord>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Feature).HasMaxLength(60).IsRequired();
            entity.Property(a => a.Provider).HasMaxLength(40).IsRequired();
            entity.Property(a => a.CostUsd).HasPrecision(18, 6);
            entity.HasIndex(a => new { a.UserId, a.CreatedAtUtc });
            entity.HasIndex(a => a.CreatedAtUtc);
        });

        builder.Entity<EmailTemplateVersion>(entity =>
        {
            entity.HasKey(v => v.Id);
            entity.Property(v => v.Culture).HasMaxLength(10).IsRequired();
            entity.Property(v => v.Subject).HasMaxLength(200).IsRequired();
            entity.Property(v => v.BodyHtml).HasMaxLength(20000).IsRequired();
            entity.Property(v => v.ChangedByUserId).HasMaxLength(64);
            entity.Property(v => v.ChangeReason).HasMaxLength(500);
            entity.HasOne(v => v.EmailTemplate).WithMany(t => t.Versions).HasForeignKey(v => v.EmailTemplateId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(v => new { v.EmailTemplateId, v.Version }).IsUnique();
        });

        builder.Entity<NotificationUnsubscribe>(entity =>
        {
            entity.HasKey(u => u.Id);
            entity.Property(u => u.Reason).HasMaxLength(500);
            entity.HasOne(u => u.User).WithMany().HasForeignKey(u => u.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(u => new { u.UserId, u.Category, u.Channel }).IsUnique();
        });

        builder.Entity<NotificationDigest>(entity =>
        {
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Category).HasMaxLength(40).IsRequired();
            entity.Property(d => d.Title).HasMaxLength(200).IsRequired();
            entity.Property(d => d.Summary).HasMaxLength(4000).IsRequired();
            entity.HasOne(d => d.User).WithMany().HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(d => new { d.UserId, d.ScheduledForUtc });
            entity.HasIndex(d => new { d.IsSent, d.ScheduledForUtc });
        });

        builder.Entity<NotificationConsent>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.ConsentSource).HasMaxLength(100);
            entity.HasOne(c => c.User).WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(c => new { c.UserId, c.Category, c.Channel }).IsUnique();
        });

        builder.Entity<WebhookEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EventType).HasMaxLength(100).IsRequired();
            entity.Property(e => e.EventId).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Payload).HasColumnType("nvarchar(max)");
            entity.Property(e => e.ErrorMessage).HasMaxLength(2000);
            entity.HasIndex(e => new { e.Provider, e.EventId }).IsUnique();
            entity.HasIndex(e => new { e.Status, e.NextRetryAtUtc });
        });

        builder.Entity<FailedJob>(entity =>
        {
            entity.HasKey(j => j.Id);
            entity.Property(j => j.JobId).HasMaxLength(100).IsRequired();
            entity.Property(j => j.JobName).HasMaxLength(200).IsRequired();
            entity.Property(j => j.Payload).HasColumnType("nvarchar(max)");
            entity.Property(j => j.ErrorMessage).HasMaxLength(2000).IsRequired();
            entity.Property(j => j.StackTrace).HasColumnType("nvarchar(max)");
            entity.Property(j => j.ResolvedByUserId).HasMaxLength(64);
            entity.Property(j => j.ResolutionNotes).HasMaxLength(2000);
            entity.HasIndex(j => new { j.JobType, j.Status });
            entity.HasIndex(j => new { j.Status, j.NextRetryAtUtc });
        });

        builder.Entity<ContentProcessingFailure>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.ResourceId).HasMaxLength(100).IsRequired();
            entity.Property(c => c.ResourceType).HasMaxLength(100).IsRequired();
            entity.Property(c => c.InputPath).HasMaxLength(2048).IsRequired();
            entity.Property(c => c.OutputPath).HasMaxLength(2048);
            entity.Property(c => c.ErrorMessage).HasMaxLength(2000).IsRequired();
            entity.Property(c => c.StackTrace).HasColumnType("nvarchar(max)");
            entity.Property(c => c.ResolvedByUserId).HasMaxLength(64);
            entity.Property(c => c.ResolutionNotes).HasMaxLength(2000);
            entity.HasIndex(c => new { c.ProcessingType, c.Status });
            entity.HasIndex(c => new { c.Status, c.NextRetryAtUtc });
        });

        builder.Entity<SystemHealthCheck>(entity =>
        {
            entity.HasKey(h => h.Id);
            entity.Property(h => h.CheckName).HasMaxLength(100).IsRequired();
            entity.Property(h => h.Category).HasMaxLength(50).IsRequired();
            entity.Property(h => h.Description).HasMaxLength(500);
            entity.Property(h => h.DetailsJson).HasColumnType("nvarchar(max)");
            entity.HasIndex(h => new { h.Category, h.CheckedAtUtc });
        });

        builder.Entity<PlatformSetting>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Key).HasMaxLength(120).IsRequired();
            entity.Property(p => p.Value).HasColumnType("nvarchar(max)");
            entity.Property(p => p.Category).HasMaxLength(50).IsRequired();
            entity.Property(p => p.Description).HasMaxLength(500);
            entity.Property(p => p.ValidationRegex).HasMaxLength(500);
            entity.Property(p => p.UpdatedByUserId).HasMaxLength(64);
            entity.HasIndex(p => p.Key).IsUnique();
            entity.HasIndex(p => p.Category);
        });

        builder.Entity<AdminContentPage>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Slug).HasMaxLength(200).IsRequired();
            entity.Property(p => p.Title).HasMaxLength(200).IsRequired();
            entity.Property(p => p.TitleFa).HasMaxLength(200);
            entity.Property(p => p.TitlePs).HasMaxLength(200);
            entity.Property(p => p.Content).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(p => p.ContentFa).HasColumnType("nvarchar(max)");
            entity.Property(p => p.ContentPs).HasColumnType("nvarchar(max)");
            entity.Property(p => p.Summary).HasMaxLength(500);
            entity.Property(p => p.SummaryFa).HasMaxLength(500);
            entity.Property(p => p.SummaryPs).HasMaxLength(500);
            entity.Property(p => p.MetaDescription).HasMaxLength(300);
            entity.Property(p => p.MetaKeywords).HasMaxLength(300);
            entity.Property(p => p.CanonicalUrl).HasMaxLength(500);
            entity.Property(p => p.CreatedByUserId).HasMaxLength(64);
            entity.Property(p => p.UpdatedByUserId).HasMaxLength(64);
            entity.HasIndex(p => p.Slug).IsUnique();
            entity.HasIndex(p => p.Status);
        });

        builder.Entity<AdminContentPageVersion>(entity =>
        {
            entity.HasKey(v => v.Id);
            entity.Property(v => v.Title).HasMaxLength(200).IsRequired();
            entity.Property(v => v.TitleFa).HasMaxLength(200);
            entity.Property(v => v.TitlePs).HasMaxLength(200);
            entity.Property(v => v.Content).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(v => v.ContentFa).HasColumnType("nvarchar(max)");
            entity.Property(v => v.ContentPs).HasColumnType("nvarchar(max)");
            entity.Property(v => v.Summary).HasMaxLength(500);
            entity.Property(v => v.SummaryFa).HasMaxLength(500);
            entity.Property(v => v.SummaryPs).HasMaxLength(500);
            entity.Property(v => v.ChangedByUserId).HasMaxLength(64);
            entity.Property(v => v.ChangeReason).HasMaxLength(500);
            entity.HasOne(v => v.ContentPage).WithMany().HasForeignKey(v => v.ContentPageId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(v => new { v.ContentPageId, v.Version }).IsUnique();
        });
    }
}
