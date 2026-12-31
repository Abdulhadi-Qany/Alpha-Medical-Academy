using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using AlphaMedicalAcademy.Server.Data.StudyPlanner;

namespace AlphaMedicalAcademy.Server.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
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

    public DbSet<CourseEditLockRequest> CourseEditLockRequests => Set<CourseEditLockRequest>();

    public DbSet<CourseInstructor> CourseInstructors => Set<CourseInstructor>();

    public DbSet<CourseLearningObjective> CourseLearningObjectives => Set<CourseLearningObjective>();

    public DbSet<CoursePrerequisite> CoursePrerequisites => Set<CoursePrerequisite>();

    public DbSet<CourseWaitlist> CourseWaitlists => Set<CourseWaitlist>();

    public DbSet<CourseReview> CourseReviews => Set<CourseReview>();
    public DbSet<CourseReviewResponse> CourseReviewResponses => Set<CourseReviewResponse>();
    public DbSet<FeedbackCategory> FeedbackCategories => Set<FeedbackCategory>();
    public DbSet<CourseReviewCategoryAssignment> CourseReviewCategoryAssignments => Set<CourseReviewCategoryAssignment>();
    public DbSet<CourseEvaluationSurvey> CourseEvaluationSurveys => Set<CourseEvaluationSurvey>();
    public DbSet<CourseEvaluationQuestion> CourseEvaluationQuestions => Set<CourseEvaluationQuestion>();
    public DbSet<CourseEvaluationResponse> CourseEvaluationResponses => Set<CourseEvaluationResponse>();
    public DbSet<CourseEvaluationAnswer> CourseEvaluationAnswers => Set<CourseEvaluationAnswer>();
    public DbSet<CourseSuggestion> CourseSuggestions => Set<CourseSuggestion>();
    public DbSet<CourseImprovementAction> CourseImprovementActions => Set<CourseImprovementAction>();
    public DbSet<FeedbackAttentionRecord> FeedbackAttentionRecords => Set<FeedbackAttentionRecord>();
    public DbSet<FeedbackSettings> FeedbackSettings => Set<FeedbackSettings>();
    public DbSet<FeedbackAuditLog> FeedbackAuditLogs => Set<FeedbackAuditLog>();

    public DbSet<CourseStatusHistory> CourseStatusHistory => Set<CourseStatusHistory>();

    public DbSet<CourseCompletionSettings> CourseCompletionSettings => Set<CourseCompletionSettings>();

    public DbSet<CourseCurriculumItem> CourseCurriculumItems => Set<CourseCurriculumItem>();

    public DbSet<CourseCurriculumTopic> CourseCurriculumTopics => Set<CourseCurriculumTopic>();

    public DbSet<CourseCurriculumMilestone> CourseCurriculumMilestones => Set<CourseCurriculumMilestone>();

    public DbSet<SearchSynonym> SearchSynonyms => Set<SearchSynonym>();

    public DbSet<CourseFaq> CourseFaqs => Set<CourseFaq>();

    public DbSet<CourseRevision> CourseRevisions => Set<CourseRevision>();
    public DbSet<CourseSubmission> CourseSubmissions => Set<CourseSubmission>();
    public DbSet<CourseReviewComment> CourseReviewComments => Set<CourseReviewComment>();

    public DbSet<Enrollment> Enrollments => Set<Enrollment>();

    public DbSet<EnrollmentStatusHistory> EnrollmentStatusHistories => Set<EnrollmentStatusHistory>();

    public DbSet<StudentAcademicNote> StudentAcademicNotes => Set<StudentAcademicNote>();
    public DbSet<StudentFollowUpTask> StudentFollowUpTasks => Set<StudentFollowUpTask>();
    public DbSet<StudentRiskIndicator> StudentRiskIndicators => Set<StudentRiskIndicator>();
    public DbSet<StudentSupportActivity> StudentSupportActivities => Set<StudentSupportActivity>();
    public DbSet<StudentEnrollmentActionLog> StudentEnrollmentActionLogs => Set<StudentEnrollmentActionLog>();
    public DbSet<StudentCommunicationReference> StudentCommunicationReferences => Set<StudentCommunicationReference>();
    public DbSet<StudentAttendanceCorrection> StudentAttendanceCorrections => Set<StudentAttendanceCorrection>();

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
    public DbSet<AssessmentQuestionPool> AssessmentQuestionPools => Set<AssessmentQuestionPool>();
    public DbSet<AssessmentQuestionPoolItem> AssessmentQuestionPoolItems => Set<AssessmentQuestionPoolItem>();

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
    public DbSet<StudyGoal> StudyGoals => Set<StudyGoal>();

    public DbSet<StudySession> StudySessions => Set<StudySession>();

    public DbSet<StudyPlan> StudyPlans => Set<StudyPlan>();

    public DbSet<QuestionBankItem> QuestionBankItems => Set<QuestionBankItem>();

    public DbSet<QuestionReview> QuestionReviews => Set<QuestionReview>();

    // Dashboard Read Models (mapped to views)
    public DbSet<StudentDashboardSummary> StudentDashboardSummaries => Set<StudentDashboardSummary>();

    public DbSet<StudentCourseProgress> StudentCourseProgresses => Set<StudentCourseProgress>();

    public DbSet<StudentUpcomingActivity> StudentUpcomingActivities => Set<StudentUpcomingActivity>();

    public DbSet<StudentScheduleItem> StudentScheduleItems => Set<StudentScheduleItem>();

    public DbSet<StudentNotificationPreview> StudentNotificationPreviews => Set<StudentNotificationPreview>();

    public DbSet<StudentReminder> StudentReminders => Set<StudentReminder>();

    public DbSet<StudentRecentActivity> StudentRecentActivities => Set<StudentRecentActivity>();

    public DbSet<StudentLearningAnalytics> StudentLearningAnalytics => Set<StudentLearningAnalytics>();

    public DbSet<SpacedRepetitionSettings> SpacedRepetitionSettings => Set<SpacedRepetitionSettings>();

    public DbSet<ClinicalCase> ClinicalCases => Set<ClinicalCase>();

    public DbSet<ClinicalCaseAttachment> ClinicalCaseAttachments => Set<ClinicalCaseAttachment>();

    public DbSet<ClinicalCaseComment> ClinicalCaseComments => Set<ClinicalCaseComment>();

    public DbSet<CompetencyFramework> CompetencyFrameworks => Set<CompetencyFramework>();

    public DbSet<Competency> Competencies => Set<Competency>();

    public DbSet<CompetencyAssessment> CompetencyAssessments => Set<CompetencyAssessment>();

    public DbSet<StudentCompetencyProgress> StudentCompetencyProgress => Set<StudentCompetencyProgress>();

    public DbSet<StudentCompetencyAssessment> StudentCompetencyAssessments => Set<StudentCompetencyAssessment>();

    public DbSet<CompetencyMilestone> CompetencyMilestones => Set<CompetencyMilestone>();

    public DbSet<StudyGroup> StudyGroups => Set<StudyGroup>();

    public DbSet<StudyGroupMember> StudyGroupMembers => Set<StudyGroupMember>();

    public DbSet<StudyGroupPost> StudyGroupPosts => Set<StudyGroupPost>();

    public DbSet<StudyGroupEvent> StudyGroupEvents => Set<StudyGroupEvent>();

    public DbSet<StudyGroupEventAttendee> StudyGroupEventAttendees => Set<StudyGroupEventAttendee>();

    public DbSet<CertificateTemplate> CertificateTemplates => Set<CertificateTemplate>();

    public DbSet<CertificateEligibilityRule> CertificateEligibilityRules => Set<CertificateEligibilityRule>();

    public DbSet<CertificateVerificationLog> CertificateVerificationLogs => Set<CertificateVerificationLog>();

    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();

    public DbSet<CertificateApproval> CertificateApprovals => Set<CertificateApproval>();
    public DbSet<CourseCompletionEvaluation> CourseCompletionEvaluations => Set<CourseCompletionEvaluation>();
    public DbSet<CourseCompletionRuleHistory> CourseCompletionRuleHistories => Set<CourseCompletionRuleHistory>();
    public DbSet<CertificateAuditLog> CertificateAuditLogs => Set<CertificateAuditLog>();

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
    public DbSet<CoursePricingHistory> CoursePricingHistories => Set<CoursePricingHistory>();
    public DbSet<MarketingEvent> MarketingEvents => Set<MarketingEvent>();
    public DbSet<CourseLandingPageMetadata> CourseLandingPageMetadata => Set<CourseLandingPageMetadata>();
    public DbSet<InstructorMarketingPreference> InstructorMarketingPreferences => Set<InstructorMarketingPreference>();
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
    public DbSet<InstructorPayoutMethod> InstructorPayoutMethods => Set<InstructorPayoutMethod>();
    public DbSet<InstructorFinancialLedgerEntry> InstructorFinancialLedgerEntries => Set<InstructorFinancialLedgerEntry>();
    public DbSet<InstructorTaxProfile> InstructorTaxProfiles => Set<InstructorTaxProfile>();
    public DbSet<InstructorFinancialStatement> InstructorFinancialStatements => Set<InstructorFinancialStatement>();
    public DbSet<InstructorFinancialAuditEvent> InstructorFinancialAuditEvents => Set<InstructorFinancialAuditEvent>();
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
    public DbSet<AssignmentTemplate> AssignmentTemplates => Set<AssignmentTemplate>();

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
    public DbSet<CourseCommunitySettings> CourseCommunitySettings => Set<CourseCommunitySettings>();
    public DbSet<CommunityCategory> CommunityCategories => Set<CommunityCategory>();
    public DbSet<DiscussionContentHistory> DiscussionContentHistories => Set<DiscussionContentHistory>();

    public DbSet<MessageConversation> MessageConversations => Set<MessageConversation>();
    public DbSet<MessageParticipant> MessageParticipants => Set<MessageParticipant>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<MessageAttachment> MessageAttachments => Set<MessageAttachment>();
    public DbSet<MessageBlock> MessageBlocks => Set<MessageBlock>();
    public DbSet<MessageReport> MessageReports => Set<MessageReport>();
    public DbSet<InstructorCommunicationSettings> InstructorCommunicationSettings => Set<InstructorCommunicationSettings>();
    public DbSet<InstructorCommunicationAuditEvent> InstructorCommunicationAuditEvents => Set<InstructorCommunicationAuditEvent>();

    public DbSet<NotificationDeliveryJob> NotificationDeliveryJobs => Set<NotificationDeliveryJob>();
    public DbSet<NotificationPreference> NotificationPreferences => Set<NotificationPreference>();
    public DbSet<EmailTemplate> EmailTemplates => Set<EmailTemplate>();
    public DbSet<EmailTemplateVersion> EmailTemplateVersions => Set<EmailTemplateVersion>();
    public DbSet<NotificationUnsubscribe> NotificationUnsubscribes => Set<NotificationUnsubscribe>();
    public DbSet<NotificationDigest> NotificationDigests => Set<NotificationDigest>();
    public DbSet<NotificationConsent> NotificationConsents => Set<NotificationConsent>();

    public DbSet<InstructorAccountPreference> InstructorAccountPreferences => Set<InstructorAccountPreference>();
    public DbSet<InstructorAppearancePreference> InstructorAppearancePreferences => Set<InstructorAppearancePreference>();
    public DbSet<InstructorLocalizationPreference> InstructorLocalizationPreferences => Set<InstructorLocalizationPreference>();
    public DbSet<InstructorTeachingPreference> InstructorTeachingPreferences => Set<InstructorTeachingPreference>();
    public DbSet<InstructorWorkspacePreference> InstructorWorkspacePreferences => Set<InstructorWorkspacePreference>();
    public DbSet<InstructorCalendarPreference> InstructorCalendarPreferences => Set<InstructorCalendarPreference>();
    public DbSet<InstructorCommunicationConsent> InstructorCommunicationConsents => Set<InstructorCommunicationConsent>();
    public DbSet<InstructorSavedView> InstructorSavedViews => Set<InstructorSavedView>();
    public DbSet<InstructorSettingsAuditLog> InstructorSettingsAuditLogs => Set<InstructorSettingsAuditLog>();
    public DbSet<AccountDataExportRequest> AccountDataExportRequests => Set<AccountDataExportRequest>();
    public DbSet<AccountLifecycleRequest> AccountLifecycleRequests => Set<AccountLifecycleRequest>();
    public DbSet<SupportRequest> SupportRequests => Set<SupportRequest>();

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
    public DbSet<InstructorApplicationDocument> InstructorApplicationDocuments => Set<InstructorApplicationDocument>();
    public DbSet<InstructorApplicationCredential> InstructorApplicationCredentials => Set<InstructorApplicationCredential>();
    public DbSet<InstructorApplicationReviewAction> InstructorApplicationReviewActions => Set<InstructorApplicationReviewAction>();
    public DbSet<InstructorApplicationRevision> InstructorApplicationRevisions => Set<InstructorApplicationRevision>();
    public DbSet<ApplicationConsentRecord> ApplicationConsentRecords => Set<ApplicationConsentRecord>();
    public DbSet<InstructorOnboarding> InstructorOnboardings => Set<InstructorOnboarding>();
    public DbSet<InstructorOnboardingTask> InstructorOnboardingTasks => Set<InstructorOnboardingTask>();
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
    public DbSet<InstructorResearchInterest> InstructorResearchInterests => Set<InstructorResearchInterest>();
    public DbSet<InstructorPublication> InstructorPublications => Set<InstructorPublication>();
    public DbSet<InstructorAchievement> InstructorAchievements => Set<InstructorAchievement>();
    public DbSet<InstructorTeachingExperience> InstructorTeachingExperiences => Set<InstructorTeachingExperience>();
    public DbSet<InstructorLanguage> InstructorLanguages => Set<InstructorLanguage>();
    public DbSet<InstructorExternalLink> InstructorExternalLinks => Set<InstructorExternalLink>();
    public DbSet<InstructorProfileRevision> InstructorProfileRevisions => Set<InstructorProfileRevision>();
    public DbSet<InstructorProfileAnalytics> InstructorProfileAnalytics => Set<InstructorProfileAnalytics>();
    public DbSet<InstructorEducation> InstructorEducations => Set<InstructorEducation>();
    public DbSet<InstructorExperience> InstructorExperiences => Set<InstructorExperience>();
    public DbSet<InstructorCertification> InstructorCertifications => Set<InstructorCertification>();
    public DbSet<Specialization> Specializations => Set<Specialization>();
    public DbSet<InstructorSpecialization> InstructorSpecializations => Set<InstructorSpecialization>();
    public DbSet<InstructorProfileVerification> InstructorProfileVerifications => Set<InstructorProfileVerification>();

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
            entity.Property(course => course.LearningHours).HasPrecision(10, 2);
            entity.Property(course => course.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(course => course.IsEditLocked).HasDefaultValue(false);
            entity.Property(course => course.Difficulty).HasConversion<string>().HasMaxLength(24);
            entity.HasCheckConstraint("CK_Course_Price_NonNegative", "[Price] >= 0");
            entity.HasCheckConstraint("CK_Course_DiscountPrice_NonNegative", "[DiscountPrice] IS NULL OR [DiscountPrice] >= 0");
            entity.HasCheckConstraint("CK_Course_LearningHours_NonNegative", "[LearningHours] >= 0");
            entity.HasIndex(course => course.Slug).IsUnique();
            entity.HasIndex(course => new { course.Status, course.CreatedAtUtc });
            entity.HasIndex(course => new { course.DepartmentId, course.Status });
            entity.HasIndex(course => new { course.CategoryId, course.Status });
            entity.HasIndex(course => new { course.Status, course.DiscountPrice });
            entity.HasIndex(course => new { course.Status, course.DurationMinutes });
            entity.HasIndex(course => new { course.Status, course.InstructorUserId });
            entity.HasIndex(course => new { course.Status, course.IsFeatured });
            entity.HasIndex(course => new { course.Status, course.PublishedAtUtc, course.Id });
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

        builder.Entity<CourseEditLockRequest>(entity =>
        {
            entity.HasKey(request => request.Id);
            entity.Property(request => request.Status).HasMaxLength(24).IsRequired();
            entity.Property(request => request.Reason).HasMaxLength(2000);
            entity.Property(request => request.ReviewComment).HasMaxLength(4000);
            entity.HasIndex(request => new { request.CourseId, request.Status, request.RequestedAtUtc });
            entity.HasOne(request => request.Course).WithMany()
                .HasForeignKey(request => request.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(request => request.RequestedBy).WithMany()
                .HasForeignKey(request => request.RequestedByUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(request => request.ReviewedBy).WithMany()
                .HasForeignKey(request => request.ReviewedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<CourseSubcategory>(entity =>
        {
            entity.HasKey(subcategory => subcategory.Id);
            entity.Property(subcategory => subcategory.Name).HasMaxLength(100).IsRequired();
            entity.Property(subcategory => subcategory.NameFa).HasMaxLength(100);
            entity.Property(subcategory => subcategory.NamePs).HasMaxLength(100);
            entity.Property(subcategory => subcategory.Slug).HasMaxLength(120).IsRequired();
            entity.Property(subcategory => subcategory.Description).HasMaxLength(1000).IsRequired();
            entity.Property(subcategory => subcategory.DescriptionFa).HasMaxLength(1000);
            entity.Property(subcategory => subcategory.DescriptionPs).HasMaxLength(1000);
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
            entity.Property(review => review.Status).HasConversion<string>().HasMaxLength(24);
            entity.HasOne(review => review.Course).WithMany(course => course.Reviews)
                .HasForeignKey(review => review.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(review => review.Student).WithMany()
                .HasForeignKey(review => review.StudentUserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CourseReviewResponse>(entity =>
        {
            entity.HasKey(response => response.Id);
            entity.Property(response => response.Content).HasMaxLength(8000).IsRequired();
            entity.Property(response => response.Visibility).HasConversion<string>().HasMaxLength(24);
            entity.Property(response => response.Status).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(response => new { response.ReviewId, response.CreatedAtUtc });
            entity.HasOne(response => response.Review).WithMany()
                .HasForeignKey(response => response.ReviewId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(response => response.Instructor).WithMany()
                .HasForeignKey(response => response.InstructorUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<FeedbackCategory>(entity =>
        {
            entity.HasKey(category => category.Id);
            entity.Property(category => category.Name).HasMaxLength(100).IsRequired();
            entity.Property(category => category.Description).HasMaxLength(1000);
            entity.HasIndex(category => new { category.CourseId, category.Name });
            entity.HasOne(category => category.Course).WithMany()
                .HasForeignKey(category => category.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CourseReviewCategoryAssignment>(entity =>
        {
            entity.HasKey(assignment => assignment.Id);
            entity.Property(assignment => assignment.ClassificationSource).HasMaxLength(24);
            entity.HasIndex(assignment => new { assignment.ReviewId, assignment.CategoryId }).IsUnique();
            entity.HasOne(assignment => assignment.Review).WithMany()
                .HasForeignKey(assignment => assignment.ReviewId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(assignment => assignment.Category).WithMany()
                .HasForeignKey(assignment => assignment.CategoryId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CourseEvaluationSurvey>(entity =>
        {
            entity.HasKey(survey => survey.Id);
            entity.Property(survey => survey.Title).HasMaxLength(200).IsRequired();
            entity.Property(survey => survey.Description).HasMaxLength(5000);
            entity.Property(survey => survey.Status).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(survey => new { survey.CourseId, survey.Status, survey.CreatedAtUtc });
            entity.HasOne(survey => survey.Course).WithMany()
                .HasForeignKey(survey => survey.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(survey => survey.CreatedByInstructor).WithMany()
                .HasForeignKey(survey => survey.CreatedByInstructorUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CourseEvaluationQuestion>(entity =>
        {
            entity.HasKey(question => question.Id);
            entity.Property(question => question.QuestionText).HasMaxLength(1000).IsRequired();
            entity.Property(question => question.QuestionType).HasConversion<string>().HasMaxLength(24);
            entity.Property(question => question.ConfigurationJson).HasMaxLength(8000);
            entity.HasIndex(question => new { question.SurveyId, question.DisplayOrder });
            entity.HasOne(question => question.Survey).WithMany(survey => survey.Questions)
                .HasForeignKey(question => question.SurveyId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CourseEvaluationResponse>(entity =>
        {
            entity.HasKey(response => response.Id);
            entity.HasIndex(response => new { response.SurveyId, response.SubmittedAtUtc });
            entity.HasOne(response => response.Survey).WithMany(survey => survey.Responses)
                .HasForeignKey(response => response.SurveyId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(response => response.Student).WithMany()
                .HasForeignKey(response => response.StudentUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CourseEvaluationAnswer>(entity =>
        {
            entity.HasKey(answer => answer.Id);
            entity.Property(answer => answer.AnswerValue).HasMaxLength(20000).IsRequired();
            entity.HasIndex(answer => new { answer.ResponseId, answer.QuestionId }).IsUnique();
            entity.HasOne(answer => answer.Response).WithMany(response => response.Answers)
                .HasForeignKey(answer => answer.ResponseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(answer => answer.Question).WithMany()
                .HasForeignKey(answer => answer.QuestionId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CourseSuggestion>(entity =>
        {
            entity.HasKey(suggestion => suggestion.Id);
            entity.Property(suggestion => suggestion.Title).HasMaxLength(200).IsRequired();
            entity.Property(suggestion => suggestion.Description).HasMaxLength(5000).IsRequired();
            entity.Property(suggestion => suggestion.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(suggestion => suggestion.InternalNote).HasMaxLength(5000);
            entity.HasIndex(suggestion => new { suggestion.CourseId, suggestion.Status, suggestion.CreatedAtUtc });
        });

        builder.Entity<CourseImprovementAction>(entity =>
        {
            entity.HasKey(action => action.Id);
            entity.Property(action => action.Title).HasMaxLength(200).IsRequired();
            entity.Property(action => action.Description).HasMaxLength(5000).IsRequired();
            entity.Property(action => action.Priority).HasConversion<string>().HasMaxLength(24);
            entity.Property(action => action.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(action => action.ResolutionReason).HasMaxLength(2000);
            entity.HasIndex(action => new { action.CourseId, action.Status, action.DueAtUtc });
        });

        builder.Entity<FeedbackAttentionRecord>(entity =>
        {
            entity.HasKey(record => record.Id);
            entity.Property(record => record.FeedbackType).HasMaxLength(32).IsRequired();
            entity.Property(record => record.Priority).HasConversion<string>().HasMaxLength(24);
            entity.Property(record => record.Status).HasConversion<string>().HasMaxLength(24);
            entity.Property(record => record.EscalationReason).HasMaxLength(2000);
            entity.Property(record => record.ResolutionNote).HasMaxLength(2000);
            entity.HasIndex(record => new { record.CourseId, record.Status, record.CreatedAtUtc });
        });

        builder.Entity<FeedbackSettings>(entity =>
        {
            entity.HasKey(settings => settings.Id);
            entity.HasIndex(settings => settings.CourseId).IsUnique();
        });

        builder.Entity<FeedbackAuditLog>(entity =>
        {
            entity.HasKey(log => log.Id);
            entity.Property(log => log.EntityType).HasMaxLength(64).IsRequired();
            entity.Property(log => log.ActionType).HasMaxLength(64).IsRequired();
            entity.Property(log => log.PreviousState).HasMaxLength(2000);
            entity.Property(log => log.NewState).HasMaxLength(2000);
            entity.HasIndex(log => new { log.EntityType, log.EntityId, log.CreatedAtUtc });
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

        builder.Entity<CourseSubmission>(entity =>
        {
            entity.HasKey(submission => submission.Id);
            entity.Property(submission => submission.RevisionSummary).HasMaxLength(1000);
            entity.Property(submission => submission.ReviewDecision).HasMaxLength(1000);
            entity.Property(submission => submission.ReviewerComments).HasMaxLength(4000);
            entity.Property(submission => submission.Status).HasConversion<string>().HasMaxLength(30);
            entity.HasIndex(submission => new { submission.CourseId, submission.VersionNumber }).IsUnique();
            entity.HasIndex(submission => new { submission.Status, submission.SubmittedAtUtc });
            entity.HasOne(submission => submission.Course).WithMany(course => course.Submissions)
                .HasForeignKey(submission => submission.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(submission => submission.SubmittedBy).WithMany()
                .HasForeignKey(submission => submission.SubmittedByInstructorId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(submission => submission.Reviewer).WithMany()
                .HasForeignKey(submission => submission.ReviewerId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<CourseReviewComment>(entity =>
        {
            entity.HasKey(comment => comment.Id);
            entity.Property(comment => comment.CourseField).HasMaxLength(200);
            entity.Property(comment => comment.Comment).HasMaxLength(4000).IsRequired();
            entity.Property(comment => comment.RequestedAction).HasMaxLength(100).IsRequired();
            entity.HasIndex(comment => new { comment.CourseSubmissionId, comment.CreatedAtUtc });
            entity.HasOne(comment => comment.CourseSubmission).WithMany(submission => submission.ReviewComments)
                .HasForeignKey(comment => comment.CourseSubmissionId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(comment => comment.Reviewer).WithMany()
                .HasForeignKey(comment => comment.ReviewerId).OnDelete(DeleteBehavior.Restrict);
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
            entity.HasCheckConstraint("CK_LessonProgress_Position_NonNegative", "[LastPositionSeconds] >= 0");
            entity.HasCheckConstraint("CK_LessonProgress_WatchedPercent_Range", "[WatchedPercent] >= 0 AND [WatchedPercent] <= 100");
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

        builder.Entity<CourseCompletionEvaluation>(entity =>
        {
            entity.HasKey(evaluation => evaluation.Id);
            entity.Property(evaluation => evaluation.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(evaluation => evaluation.OutstandingRequirementsJson).HasMaxLength(8000);
            entity.Property(evaluation => evaluation.SourceDataJson).HasMaxLength(8000);
            entity.HasIndex(evaluation => new { evaluation.EnrollmentId, evaluation.EvaluatedAtUtc });
            entity.HasOne(evaluation => evaluation.Enrollment).WithMany()
                .HasForeignKey(evaluation => evaluation.EnrollmentId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CourseCompletionRuleHistory>(entity =>
        {
            entity.HasKey(history => history.Id);
            entity.Property(history => history.RequirementType).HasMaxLength(64).IsRequired();
            entity.Property(history => history.Threshold).HasPrecision(10, 2);
            entity.Property(history => history.ChangeReason).HasMaxLength(1000);
            entity.HasIndex(history => new { history.CourseId, history.ChangedAtUtc });
        });

        builder.Entity<CertificateAuditLog>(entity =>
        {
            entity.HasKey(log => log.Id);
            entity.Property(log => log.Action).HasMaxLength(64).IsRequired();
            entity.Property(log => log.PreviousStatus).HasMaxLength(32);
            entity.Property(log => log.NewStatus).HasMaxLength(32);
            entity.Property(log => log.Reason).HasMaxLength(1000);
            entity.HasIndex(log => new { log.CertificateId, log.OccurredAtUtc });
            entity.HasIndex(log => new { log.EnrollmentId, log.OccurredAtUtc });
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
            entity.Property(order => order.SubtotalAmount).HasPrecision(18, 2);
            entity.Property(order => order.DiscountAmount).HasPrecision(18, 2);
            entity.Property(order => order.TaxAmount).HasPrecision(18, 2);
            entity.Property(order => order.TotalAmount).HasPrecision(18, 2);
            entity.HasIndex(order => order.OrderNumber).IsUnique();
            entity.HasIndex(order => order.StudentUserId);
            entity.HasIndex(order => order.Status);
            entity.HasIndex(order => order.SubscriptionId);
            entity.HasCheckConstraint("CK_PaymentOrder_Subtotal_NonNegative", "[SubtotalAmount] >= 0");
            entity.HasCheckConstraint("CK_PaymentOrder_Discount_NonNegative", "[DiscountAmount] >= 0");
            entity.HasCheckConstraint("CK_PaymentOrder_Tax_NonNegative", "[TaxAmount] >= 0");
            entity.HasCheckConstraint("CK_PaymentOrder_Total_NonNegative", "[TotalAmount] >= 0");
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
            entity.Property(transaction => transaction.Amount).HasPrecision(18, 2);
            entity.Property(transaction => transaction.RefundedAmount).HasPrecision(18, 2);
            entity.HasIndex(transaction => transaction.TransactionNumber).IsUnique();
            entity.HasIndex(transaction => transaction.OrderId);
            entity.HasIndex(transaction => transaction.Status);
            entity.HasIndex(transaction => new { transaction.Status, transaction.CreatedAtUtc });
            entity.HasIndex(transaction => new { transaction.Provider, transaction.IdempotencyKey }).IsUnique();
            entity.HasCheckConstraint("CK_PaymentTransaction_Amount_NonNegative", "[Amount] >= 0");
            entity.HasCheckConstraint("CK_PaymentTransaction_Refunded_NonNegative", "[RefundedAmount] >= 0");
            entity.HasOne(transaction => transaction.Order).WithMany(order => order.Transactions)
                .HasForeignKey(transaction => transaction.OrderId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PaymentRefund>(entity =>
        {
            entity.HasKey(refund => refund.Id);
            entity.Property(refund => refund.Currency).HasMaxLength(3).IsRequired();
            entity.Property(refund => refund.Reason).HasMaxLength(1000);
            entity.HasIndex(refund => refund.TransactionId);
            entity.Property(refund => refund.Amount).HasPrecision(10, 2);
            entity.HasCheckConstraint("CK_PaymentRefund_Amount_NonNegative", "[Amount] >= 0");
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
            entity.HasCheckConstraint("CK_Subscription_Price_NonNegative", "[Price] >= 0");
            entity.HasCheckConstraint("CK_Subscription_Period_Valid", "[CurrentPeriodEndUtc] >= [CurrentPeriodStartUtc]");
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
            entity.HasCheckConstraint("CK_SubscriptionInvoice_Amount_NonNegative", "[Amount] >= 0");
            entity.HasCheckConstraint("CK_SubscriptionInvoice_Period_Valid", "[BillingPeriodEndUtc] >= [BillingPeriodStartUtc]");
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
            entity.Property(coupon => coupon.Name).HasMaxLength(200);
            entity.Property(coupon => coupon.InternalNotes).HasMaxLength(2000);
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

        builder.Entity<CoursePricingHistory>(entity =>
        {
            entity.HasKey(history => history.Id);
            entity.Property(history => history.Currency).HasMaxLength(3).IsRequired();
            entity.Property(history => history.PreviousPrice).HasPrecision(10, 2);
            entity.Property(history => history.NewPrice).HasPrecision(10, 2);
            entity.Property(history => history.PreviousDiscountPrice).HasPrecision(10, 2);
            entity.Property(history => history.NewDiscountPrice).HasPrecision(10, 2);
            entity.Property(history => history.Reason).HasMaxLength(2000).IsRequired();
            entity.Property(history => history.ApprovalStatus).HasMaxLength(32);
            entity.HasIndex(history => new { history.CourseId, history.ChangedAtUtc });
            entity.HasOne(history => history.Course).WithMany()
                .HasForeignKey(history => history.CourseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(history => history.ChangedBy).WithMany()
                .HasForeignKey(history => history.ChangedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<MarketingEvent>(entity =>
        {
            entity.HasKey(marketingEvent => marketingEvent.Id);
            entity.Property(marketingEvent => marketingEvent.EventType).HasConversion<string>().HasMaxLength(32);
            entity.Property(marketingEvent => marketingEvent.AttributionSource).HasConversion<string>().HasMaxLength(24);
            entity.Property(marketingEvent => marketingEvent.SourceParameter).HasMaxLength(500);
            entity.HasIndex(marketingEvent => new { marketingEvent.CourseId, marketingEvent.OccurredAtUtc });
            entity.HasIndex(marketingEvent => new { marketingEvent.CampaignId, marketingEvent.OccurredAtUtc });
            entity.HasIndex(marketingEvent => new { marketingEvent.CouponId, marketingEvent.OccurredAtUtc });
            entity.HasOne(marketingEvent => marketingEvent.Course).WithMany()
                .HasForeignKey(marketingEvent => marketingEvent.CourseId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(marketingEvent => marketingEvent.Campaign).WithMany()
                .HasForeignKey(marketingEvent => marketingEvent.CampaignId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(marketingEvent => marketingEvent.Coupon).WithMany()
                .HasForeignKey(marketingEvent => marketingEvent.CouponId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(marketingEvent => marketingEvent.Student).WithMany()
                .HasForeignKey(marketingEvent => marketingEvent.StudentUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<CourseLandingPageMetadata>(entity =>
        {
            entity.HasKey(metadata => metadata.Id);
            entity.Property(metadata => metadata.SeoTitle).HasMaxLength(180);
            entity.Property(metadata => metadata.MetaDescription).HasMaxLength(500);
            entity.Property(metadata => metadata.CanonicalUrl).HasMaxLength(2048);
            entity.Property(metadata => metadata.SearchKeywords).HasMaxLength(1000);
            entity.Property(metadata => metadata.SocialTitle).HasMaxLength(180);
            entity.Property(metadata => metadata.SocialDescription).HasMaxLength(500);
            entity.Property(metadata => metadata.SocialPreviewImageUrl).HasMaxLength(2048);
            entity.Property(metadata => metadata.Status).HasMaxLength(32);
            entity.HasIndex(metadata => metadata.CourseId).IsUnique();
            entity.HasOne(metadata => metadata.Course).WithMany()
                .HasForeignKey(metadata => metadata.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstructorMarketingPreference>(entity =>
        {
            entity.HasKey(preference => preference.Id);
            entity.Property(preference => preference.DefaultTimezone).HasMaxLength(64).IsRequired();
            entity.Property(preference => preference.DefaultCurrency).HasMaxLength(3).IsRequired();
            entity.Property(preference => preference.DefaultTrackingParameters).HasMaxLength(2000);
            entity.HasIndex(preference => preference.InstructorProfileId).IsUnique();
            entity.HasOne(preference => preference.InstructorProfile).WithMany()
                .HasForeignKey(preference => preference.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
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
            entity.HasIndex(notification => new { notification.RecipientUserId, notification.IsArchived, notification.CreatedAtUtc });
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
            entity.Property(assignment => assignment.Status).HasConversion<string>().HasMaxLength(24);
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

        builder.Entity<AssignmentTemplate>(entity =>
        {
            entity.HasKey(template => template.Id);
            entity.Property(template => template.Name).HasMaxLength(180).IsRequired();
            entity.Property(template => template.Description).HasMaxLength(4000);
            entity.Property(template => template.Instructions).HasMaxLength(10000).IsRequired();
            entity.Property(template => template.AssignmentType).HasMaxLength(40).IsRequired();
            entity.Property(template => template.AllowedFileTypes).HasMaxLength(500).IsRequired();
            entity.Property(template => template.ReferenceAttachmentsJson).HasMaxLength(8000);
            entity.Property(template => template.RubricJson).HasMaxLength(8000);
            entity.Property(template => template.GroupMode).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(template => new { template.InstructorUserId, template.IsSystemTemplate });
            entity.HasOne(template => template.Instructor).WithMany()
                .HasForeignKey(template => template.InstructorUserId).OnDelete(DeleteBehavior.Cascade);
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
            entity.Property(config => config.LatePenaltyPercent).HasPrecision(5, 2);
            entity.HasCheckConstraint("CK_CourseGradingConfig_PassingScore_Range", "[PassingScorePercent] >= 0 AND [PassingScorePercent] <= 100");
            entity.HasCheckConstraint("CK_CourseGradingConfig_LatePenalty_Range", "[LatePenaltyPercent] >= 0 AND [LatePenaltyPercent] <= 100");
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
            entity.HasCheckConstraint("CK_GradeCategory_Weight_Range", "[Weight] >= 0 AND [Weight] <= 100");
            entity.HasIndex(category => new { category.CourseId, category.Position });
            entity.HasOne(category => category.Course).WithMany()
                .HasForeignKey(category => category.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ManualAssessment>(entity =>
        {
            entity.HasKey(assessment => assessment.Id);
            entity.Property(assessment => assessment.Title).HasMaxLength(180).IsRequired();
            entity.Property(assessment => assessment.MaxMarks).HasPrecision(10, 2);
            entity.HasCheckConstraint("CK_ManualAssessment_MaxMarks_NonNegative", "[MaxMarks] >= 0");
            entity.HasIndex(assessment => new { assessment.CourseId, assessment.CategoryId });
            entity.HasOne(assessment => assessment.Category).WithMany(category => category.ManualAssessments)
                .HasForeignKey(assessment => assessment.CategoryId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ManualAssessmentScore>(entity =>
        {
            entity.HasKey(score => score.Id);
            entity.Property(score => score.ObtainedMarks).HasPrecision(10, 2);
            entity.Property(score => score.Feedback).HasMaxLength(2000);
            entity.HasCheckConstraint("CK_ManualAssessmentScore_ObtainedMarks_NonNegative", "[ObtainedMarks] IS NULL OR [ObtainedMarks] >= 0");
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
            entity.Property(grade => grade.GpaPoints).HasPrecision(3, 2);
            entity.HasCheckConstraint("CK_StudentCourseGrade_FinalPercentage_Range", "[FinalPercentage] >= 0 AND [FinalPercentage] <= 100");
            entity.HasCheckConstraint("CK_StudentCourseGrade_Gpa_Range", "[GpaPoints] IS NULL OR ([GpaPoints] >= 0 AND [GpaPoints] <= 4)");
            entity.HasCheckConstraint("CK_StudentCourseGrade_Adjustment_Range", "[ManualAdjustmentPercent] >= -100 AND [ManualAdjustmentPercent] <= 100");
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
            entity.HasCheckConstraint("CK_Enrollment_AmountPaid_NonNegative", "[AmountPaid] >= 0");
            entity.Property(enrollment => enrollment.SubscriptionId).HasMaxLength(128);
            entity.Property(enrollment => enrollment.InvitationToken).HasMaxLength(128);
            entity.Property(enrollment => enrollment.ScholarshipReference).HasMaxLength(128);
            entity.HasIndex(enrollment => new { enrollment.StudentUserId, enrollment.CourseId }).IsUnique();
            entity.HasIndex(enrollment => new { enrollment.StudentUserId, enrollment.EnrolledAtUtc });
            entity.HasIndex(enrollment => new { enrollment.Status, enrollment.EnrolledAtUtc });
            entity.HasIndex(enrollment => enrollment.CourseId);
            entity.HasIndex(enrollment => new { enrollment.CourseId, enrollment.Status, enrollment.StudentUserId });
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

        builder.Entity<StudentAcademicNote>(entity =>
        {
            entity.HasKey(note => note.Id);
            entity.Property(note => note.Title).HasMaxLength(200).IsRequired();
            entity.Property(note => note.Subject).HasMaxLength(200);
            entity.Property(note => note.Content).HasMaxLength(10000).IsRequired();
            entity.Property(note => note.Category).HasMaxLength(100).IsRequired();
            entity.Property(note => note.Visibility).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(note => new { note.CourseId, note.StudentUserId, note.CreatedAtUtc });
            entity.HasOne(note => note.Student).WithMany().HasForeignKey(note => note.StudentUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(note => note.Course).WithMany().HasForeignKey(note => note.CourseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(note => note.Instructor).WithMany().HasForeignKey(note => note.InstructorUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StudentFollowUpTask>(entity =>
        {
            entity.HasKey(task => task.Id);
            entity.Property(task => task.Title).HasMaxLength(200).IsRequired();
            entity.Property(task => task.Description).HasMaxLength(5000);
            entity.Property(task => task.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(task => task.Priority).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(task => new { task.CourseId, task.StudentUserId, task.Status, task.DueAtUtc });
            entity.HasOne(task => task.Student).WithMany().HasForeignKey(task => task.StudentUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(task => task.Course).WithMany().HasForeignKey(task => task.CourseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(task => task.Instructor).WithMany().HasForeignKey(task => task.InstructorUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StudentRiskIndicator>(entity =>
        {
            entity.HasKey(indicator => indicator.Id);
            entity.Property(indicator => indicator.RiskLevel).HasConversion<string>().HasMaxLength(32);
            entity.Property(indicator => indicator.ResolutionStatus).HasConversion<string>().HasMaxLength(32);
            entity.Property(indicator => indicator.ReasonsJson).HasMaxLength(8000);
            entity.Property(indicator => indicator.ResolutionNote).HasMaxLength(2000);
            entity.HasIndex(indicator => new { indicator.CourseId, indicator.StudentUserId, indicator.CalculatedAtUtc });
            entity.HasOne(indicator => indicator.Student).WithMany().HasForeignKey(indicator => indicator.StudentUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(indicator => indicator.Course).WithMany().HasForeignKey(indicator => indicator.CourseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(indicator => indicator.ReviewedBy).WithMany().HasForeignKey(indicator => indicator.ReviewedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StudentSupportActivity>(entity =>
        {
            entity.HasKey(activity => activity.Id);
            entity.Property(activity => activity.ActivityType).HasConversion<string>().HasMaxLength(32);
            entity.Property(activity => activity.Summary).HasMaxLength(500).IsRequired();
            entity.Property(activity => activity.Details).HasMaxLength(5000);
            entity.HasIndex(activity => new { activity.CourseId, activity.StudentUserId, activity.CreatedAtUtc });
            entity.HasOne(activity => activity.Student).WithMany().HasForeignKey(activity => activity.StudentUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(activity => activity.Course).WithMany().HasForeignKey(activity => activity.CourseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(activity => activity.Instructor).WithMany().HasForeignKey(activity => activity.InstructorUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StudentEnrollmentActionLog>(entity =>
        {
            entity.HasKey(log => log.Id);
            entity.Property(log => log.Action).HasMaxLength(100).IsRequired();
            entity.Property(log => log.PreviousStatus).HasMaxLength(24);
            entity.Property(log => log.NewStatus).HasMaxLength(24);
            entity.Property(log => log.Note).HasMaxLength(1000);
            entity.HasIndex(log => new { log.EnrollmentId, log.CreatedAtUtc });
            entity.HasOne(log => log.Enrollment).WithMany().HasForeignKey(log => log.EnrollmentId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(log => log.Actor).WithMany().HasForeignKey(log => log.ActorUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StudentCommunicationReference>(entity =>
        {
            entity.HasKey(reference => reference.Id);
            entity.Property(reference => reference.Channel).HasMaxLength(32).IsRequired();
            entity.Property(reference => reference.Subject).HasMaxLength(200).IsRequired();
            entity.Property(reference => reference.Message).HasMaxLength(20000).IsRequired();
            entity.HasIndex(reference => new { reference.CourseId, reference.StudentUserId, reference.SentAtUtc });
            entity.HasOne(reference => reference.Student).WithMany().HasForeignKey(reference => reference.StudentUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(reference => reference.Course).WithMany().HasForeignKey(reference => reference.CourseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(reference => reference.Instructor).WithMany().HasForeignKey(reference => reference.InstructorUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StudentAttendanceCorrection>(entity =>
        {
            entity.HasKey(correction => correction.Id);
            entity.Property(correction => correction.PreviousStatus).HasMaxLength(32).IsRequired();
            entity.Property(correction => correction.NewStatus).HasMaxLength(32).IsRequired();
            entity.Property(correction => correction.Reason).HasMaxLength(1000).IsRequired();
            entity.HasIndex(correction => new { correction.AttendanceId, correction.CorrectedAtUtc });
            entity.HasOne(correction => correction.Attendance).WithMany().HasForeignKey(correction => correction.AttendanceId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(correction => correction.Course).WithMany().HasForeignKey(correction => correction.CourseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(correction => correction.Student).WithMany().HasForeignKey(correction => correction.StudentUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(correction => correction.Instructor).WithMany().HasForeignKey(correction => correction.InstructorUserId).OnDelete(DeleteBehavior.Restrict);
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
            entity.Property(application => application.ApplicationReference).HasMaxLength(40);
            entity.Property(application => application.ReviewStage).HasMaxLength(100);
            entity.Property(application => application.ConcurrencyStamp).HasMaxLength(64);
            entity.Property(application => application.Status).HasConversion<string>().HasMaxLength(40);
            entity.Property(application => application.ReviewNotes).HasMaxLength(2000);
            entity.HasIndex(application => application.Email);
            entity.HasIndex(application => application.ApplicationReference).IsUnique();
            entity.HasIndex(application => application.UserId);
            entity.HasIndex(application => new { application.Status, application.CreatedAtUtc });
            entity.HasOne(application => application.User).WithMany().HasForeignKey(application => application.UserId)
                .OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(application => application.ReviewedBy).WithMany()
                .HasForeignKey(application => application.ReviewedByUserId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(application => application.AssignedReviewer).WithMany()
                .HasForeignKey(application => application.AssignedReviewerUserId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<InstructorApplicationDocument>(entity =>
        {
            entity.HasKey(document => document.Id);
            entity.Property(document => document.DocumentType).HasMaxLength(100).IsRequired();
            entity.Property(document => document.DisplayName).HasMaxLength(200).IsRequired();
            entity.Property(document => document.OriginalFileName).HasMaxLength(255).IsRequired();
            entity.Property(document => document.StorageKey).HasMaxLength(1000).IsRequired();
            entity.Property(document => document.ContentType).HasMaxLength(100).IsRequired();
            entity.Property(document => document.Status).HasConversion<string>().HasMaxLength(30);
            entity.Property(document => document.ReviewComments).HasMaxLength(2000);
            entity.HasIndex(document => new { document.ApplicationId, document.Status });
            entity.HasIndex(document => document.UploadedAtUtc);
            entity.HasOne(document => document.Application).WithMany(application => application.Documents)
                .HasForeignKey(document => document.ApplicationId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(document => document.ReviewedBy).WithMany()
                .HasForeignKey(document => document.ReviewedByUserId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<InstructorApplicationCredential>(entity =>
        {
            entity.HasKey(credential => credential.Id);
            entity.Property(credential => credential.CredentialType).HasMaxLength(100).IsRequired();
            entity.Property(credential => credential.Title).HasMaxLength(200).IsRequired();
            entity.Property(credential => credential.IssuingOrganization).HasMaxLength(200).IsRequired();
            entity.Property(credential => credential.Status).HasConversion<string>().HasMaxLength(30);
            entity.HasIndex(credential => new { credential.ApplicationId, credential.Status });
            entity.HasOne(credential => credential.Application).WithMany(application => application.Credentials)
                .HasForeignKey(credential => credential.ApplicationId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(credential => credential.Document).WithMany()
                .HasForeignKey(credential => credential.DocumentId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(credential => credential.ReviewedBy).WithMany()
                .HasForeignKey(credential => credential.ReviewedByUserId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<InstructorApplicationReviewAction>(entity =>
        {
            entity.HasKey(action => action.Id);
            entity.Property(action => action.ActionType).HasConversion<string>().HasMaxLength(40);
            entity.Property(action => action.Message).HasMaxLength(4000);
            entity.Property(action => action.Target).HasMaxLength(200);
            entity.HasIndex(action => new { action.ApplicationId, action.CreatedAtUtc });
            entity.HasOne(action => action.Application).WithMany(application => application.ReviewActions)
                .HasForeignKey(action => action.ApplicationId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(action => action.Actor).WithMany()
                .HasForeignKey(action => action.ActorUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<InstructorApplicationRevision>(entity =>
        {
            entity.HasKey(revision => revision.Id);
            entity.Property(revision => revision.SnapshotJson).IsRequired();
            entity.HasIndex(revision => new { revision.ApplicationId, revision.RevisionNumber }).IsUnique();
            entity.HasOne(revision => revision.Application).WithMany(application => application.Revisions)
                .HasForeignKey(revision => revision.ApplicationId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(revision => revision.CreatedBy).WithMany()
                .HasForeignKey(revision => revision.CreatedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<ApplicationConsentRecord>(entity =>
        {
            entity.HasKey(consent => consent.Id);
            entity.Property(consent => consent.PolicyType).HasMaxLength(100).IsRequired();
            entity.Property(consent => consent.PolicyVersion).HasMaxLength(100).IsRequired();
            entity.Property(consent => consent.IpAddress).HasMaxLength(64);
            entity.HasIndex(consent => new { consent.ApplicationId, consent.PolicyType, consent.PolicyVersion });
            entity.HasOne(consent => consent.Application).WithMany(application => application.ConsentRecords)
                .HasForeignKey(consent => consent.ApplicationId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstructorOnboarding>(entity =>
        {
            entity.HasKey(onboarding => onboarding.Id);
            entity.HasIndex(onboarding => onboarding.InstructorProfileId).IsUnique();
            entity.HasOne(onboarding => onboarding.InstructorProfile).WithMany()
                .HasForeignKey(onboarding => onboarding.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(onboarding => onboarding.Application).WithMany()
                .HasForeignKey(onboarding => onboarding.ApplicationId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<InstructorOnboardingTask>(entity =>
        {
            entity.HasKey(task => task.Id);
            entity.Property(task => task.TaskKey).HasMaxLength(100).IsRequired();
            entity.Property(task => task.Title).HasMaxLength(200).IsRequired();
            entity.Property(task => task.Description).HasMaxLength(1000);
            entity.HasIndex(task => new { task.OnboardingId, task.TaskKey }).IsUnique();
            entity.HasOne(task => task.Onboarding).WithMany(onboarding => onboarding.Tasks)
                .HasForeignKey(task => task.OnboardingId).OnDelete(DeleteBehavior.Cascade);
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
            entity.HasIndex(token => new { token.UserId, token.FamilyId });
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
            entity.Property(instructor => instructor.PublicationState).HasConversion<string>().HasMaxLength(24);
            entity.Property(instructor => instructor.ProfessionalTitle).HasMaxLength(100);
            entity.Property(instructor => instructor.CurrentAcademicPosition).HasMaxLength(200);
            entity.Property(instructor => instructor.ProfessionalDesignation).HasMaxLength(100);
            entity.Property(instructor => instructor.PrimarySpecialization).HasMaxLength(150);
            entity.Property(instructor => instructor.CurrentInstitution).HasMaxLength(200);
            entity.Property(instructor => instructor.ProfessionalMission).HasMaxLength(4000);
            entity.Property(instructor => instructor.CareerOverview).HasMaxLength(4000);
            entity.Property(instructor => instructor.CountryOfPractice).HasMaxLength(100);
            entity.Property(instructor => instructor.ShortIntroduction).HasMaxLength(1000);
            entity.Property(instructor => instructor.ShortIntroductionFa).HasMaxLength(1000);
            entity.Property(instructor => instructor.ShortIntroductionPs).HasMaxLength(1000);
            entity.Property(instructor => instructor.BioFa).HasMaxLength(4000);
            entity.Property(instructor => instructor.BioPs).HasMaxLength(4000);
            entity.Property(instructor => instructor.SlugRedirectFrom).HasMaxLength(200);
            entity.Property(instructor => instructor.ConcurrencyStamp).HasMaxLength(64);
            entity.HasIndex(instructor => instructor.UserId).IsUnique().HasFilter("[UserId] <> '00000000-0000-0000-0000-000000000000'");
            entity.HasIndex(instructor => instructor.Slug).IsUnique();
            entity.HasIndex(instructor => instructor.Status);
            entity.HasIndex(instructor => new { instructor.PublicationState, instructor.Status, instructor.IsPublished });
            entity.HasOne(instructor => instructor.User).WithMany()
                .HasForeignKey(instructor => instructor.UserId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(instructor => instructor.VerifiedBy).WithMany()
                .HasForeignKey(instructor => instructor.VerifiedByUserId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<InstructorResearchInterest>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Topic).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Description).HasMaxLength(2000);
            entity.Property(item => item.Department).HasMaxLength(100);
            entity.Property(item => item.ResearchFocus).HasMaxLength(500);
            entity.Property(item => item.Status).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(item => new { item.InstructorProfileId, item.Status });
            entity.HasOne(item => item.InstructorProfile).WithMany(profile => profile.ResearchInterests)
                .HasForeignKey(item => item.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstructorPublication>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Title).HasMaxLength(300).IsRequired();
            entity.Property(item => item.PublicationType).HasMaxLength(100).IsRequired();
            entity.Property(item => item.AuthorList).HasMaxLength(1000);
            entity.Property(item => item.JournalOrPublisher).HasMaxLength(300);
            entity.Property(item => item.Doi).HasMaxLength(200);
            entity.Property(item => item.Pmid).HasMaxLength(50);
            entity.Property(item => item.ExternalUrl).HasMaxLength(2048);
            entity.Property(item => item.SupportingDocumentUrl).HasMaxLength(2048);
            entity.Property(item => item.Status).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(item => new { item.InstructorProfileId, item.Status, item.IsPublic });
            entity.HasOne(item => item.InstructorProfile).WithMany(profile => profile.Publications)
                .HasForeignKey(item => item.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(item => item.ReviewedBy).WithMany()
                .HasForeignKey(item => item.ReviewedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<InstructorAchievement>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Title).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Category).HasMaxLength(100);
            entity.Property(item => item.IssuingOrganization).HasMaxLength(200);
            entity.Property(item => item.Status).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(item => new { item.InstructorProfileId, item.Status, item.IsPublic });
            entity.HasOne(item => item.InstructorProfile).WithMany(profile => profile.Achievements)
                .HasForeignKey(item => item.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(item => item.ReviewedBy).WithMany()
                .HasForeignKey(item => item.ReviewedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<InstructorTeachingExperience>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Institution).HasMaxLength(200).IsRequired();
            entity.Property(item => item.Subject).HasMaxLength(200);
            entity.Property(item => item.Position).HasMaxLength(200);
            entity.Property(item => item.TeachingLevel).HasMaxLength(100);
            entity.Property(item => item.Format).HasMaxLength(100);
            entity.Property(item => item.Status).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(item => new { item.InstructorProfileId, item.Status, item.IsPublic });
            entity.HasOne(item => item.InstructorProfile).WithMany(profile => profile.TeachingExperiences)
                .HasForeignKey(item => item.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstructorLanguage>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.LanguageCode).HasMaxLength(10).IsRequired();
            entity.Property(item => item.LanguageName).HasMaxLength(100).IsRequired();
            entity.Property(item => item.Proficiency).HasMaxLength(30).IsRequired();
            entity.HasIndex(item => new { item.InstructorProfileId, item.LanguageCode }).IsUnique();
            entity.HasOne(item => item.InstructorProfile).WithMany(profile => profile.Languages)
                .HasForeignKey(item => item.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstructorExternalLink>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.Category).HasMaxLength(100).IsRequired();
            entity.Property(item => item.Label).HasMaxLength(100).IsRequired();
            entity.Property(item => item.Url).HasMaxLength(2048).IsRequired();
            entity.HasIndex(item => new { item.InstructorProfileId, item.Category });
            entity.HasOne(item => item.InstructorProfile).WithMany(profile => profile.ExternalLinks)
                .HasForeignKey(item => item.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstructorProfileRevision>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.SnapshotJson).IsRequired();
            entity.Property(item => item.ChangeSummary).HasMaxLength(1000).IsRequired();
            entity.HasIndex(item => new { item.InstructorProfileId, item.RevisionNumber }).IsUnique();
            entity.HasOne(item => item.InstructorProfile).WithMany(profile => profile.Revisions)
                .HasForeignKey(item => item.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(item => item.CreatedBy).WithMany()
                .HasForeignKey(item => item.CreatedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<InstructorProfileAnalytics>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.HasIndex(item => new { item.InstructorProfileId, item.DateUtc }).IsUnique();
            entity.HasOne(item => item.InstructorProfile).WithMany(profile => profile.Analytics)
                .HasForeignKey(item => item.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstructorEducation>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Institution).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Degree).HasMaxLength(200).IsRequired();
            entity.Property(e => e.FieldOfStudy).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Department).HasMaxLength(200);
            entity.Property(e => e.Country).HasMaxLength(100);
            entity.Property(e => e.City).HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.SupportingDocumentUrl).HasMaxLength(2048);
            entity.Property(e => e.VerificationStatus).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(e => new { e.InstructorProfileId, e.SortOrder });
            entity.HasOne(e => e.InstructorProfile).WithMany(p => p.Educations)
                .HasForeignKey(e => e.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.VerifiedBy).WithMany()
                .HasForeignKey(e => e.VerifiedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<InstructorExperience>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Organization).HasMaxLength(200).IsRequired();
            entity.Property(e => e.JobTitle).HasMaxLength(200).IsRequired();
            entity.Property(e => e.EmploymentType).HasMaxLength(50);
            entity.Property(e => e.Department).HasMaxLength(200);
            entity.Property(e => e.Location).HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.KeyResponsibilities).HasMaxLength(2000);
            entity.Property(e => e.Achievements).HasMaxLength(2000);
            entity.Property(e => e.SupportingDocumentUrl).HasMaxLength(2048);
            entity.Property(e => e.VerificationStatus).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(e => new { e.InstructorProfileId, e.SortOrder });
            entity.HasOne(e => e.InstructorProfile).WithMany(p => p.Experiences)
                .HasForeignKey(e => e.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.VerifiedBy).WithMany()
                .HasForeignKey(e => e.VerifiedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<InstructorCertification>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).HasMaxLength(200).IsRequired();
            entity.Property(c => c.IssuingOrganization).HasMaxLength(200).IsRequired();
            entity.Property(c => c.CredentialId).HasMaxLength(200);
            entity.Property(c => c.CredentialUrl).HasMaxLength(2048);
            entity.Property(c => c.SupportingDocumentUrl).HasMaxLength(2048);
            entity.Property(c => c.Description).HasMaxLength(2000);
            entity.Property(c => c.VerificationStatus).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(c => new { c.InstructorProfileId, c.SortOrder });
            entity.HasOne(c => c.InstructorProfile).WithMany(p => p.Certifications)
                .HasForeignKey(c => c.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(c => c.VerifiedBy).WithMany()
                .HasForeignKey(c => c.VerifiedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Specialization>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Name).HasMaxLength(200).IsRequired();
            entity.Property(s => s.NameFa).HasMaxLength(200);
            entity.Property(s => s.NamePs).HasMaxLength(200);
            entity.Property(s => s.Slug).HasMaxLength(200).IsRequired();
            entity.Property(s => s.Description).HasMaxLength(2000);
            entity.Property(s => s.DescriptionFa).HasMaxLength(2000);
            entity.Property(s => s.DescriptionPs).HasMaxLength(2000);
            entity.Property(s => s.Category).HasMaxLength(100);
            entity.HasIndex(s => s.Slug).IsUnique();
            entity.HasIndex(s => new { s.Category, s.SortOrder });
        });

        builder.Entity<InstructorSpecialization>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Description).HasMaxLength(2000);
            entity.Property(s => s.EvidenceReference).HasMaxLength(2048);
            entity.Property(s => s.VerificationStatus).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(s => new { s.InstructorProfileId, s.SpecializationId }).IsUnique();
            entity.HasIndex(s => new { s.InstructorProfileId, s.IsPrimary });
            entity.HasOne(s => s.InstructorProfile).WithMany(p => p.Specializations)
                .HasForeignKey(s => s.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(s => s.Specialization).WithMany()
                .HasForeignKey(s => s.SpecializationId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(s => s.VerifiedBy).WithMany()
                .HasForeignKey(s => s.VerifiedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<InstructorProfileVerification>(entity =>
        {
            entity.HasKey(v => v.Id);
            entity.Property(v => v.VerificationCategory).HasMaxLength(100).IsRequired();
            entity.Property(v => v.ClaimedValue).HasMaxLength(2000).IsRequired();
            entity.Property(v => v.SupportingDocumentUrl).HasMaxLength(2048);
            entity.Property(v => v.Notes).HasMaxLength(2000);
            entity.Property(v => v.Status).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(v => new { v.InstructorProfileId, v.VerificationCategory });
            entity.HasOne(v => v.InstructorProfile).WithMany(p => p.Verifications)
                .HasForeignKey(v => v.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(v => v.ReviewedBy).WithMany()
                .HasForeignKey(v => v.ReviewedByUserId).OnDelete(DeleteBehavior.SetNull);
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
            entity.Property(quiz => quiz.Status).HasConversion<string>().HasMaxLength(24);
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

        builder.Entity<AssessmentQuestionPool>(entity =>
        {
            entity.HasKey(pool => pool.Id);
            entity.Property(pool => pool.Kind).HasConversion<string>().HasMaxLength(24);
            entity.Property(pool => pool.Name).HasMaxLength(200).IsRequired();
            entity.Property(pool => pool.Description).HasMaxLength(2000);
            entity.HasIndex(pool => new { pool.Kind, pool.AssessmentId, pool.Position });
        });

        builder.Entity<AssessmentQuestionPoolItem>(entity =>
        {
            entity.HasKey(item => item.Id);
            entity.Property(item => item.MarksOverride).HasPrecision(10, 2);
            entity.HasIndex(item => new { item.PoolId, item.QuestionBankQuestionId }).IsUnique();
            entity.HasOne(item => item.Pool).WithMany(pool => pool.Items)
                .HasForeignKey(item => item.PoolId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(item => item.QuestionBankQuestion).WithMany()
                .HasForeignKey(item => item.QuestionBankQuestionId).OnDelete(DeleteBehavior.Restrict);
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
            entity.Property(p => p.FeeAmount).HasPrecision(10, 2);
            entity.Property(p => p.NetAmount).HasPrecision(10, 2);
            entity.Property(p => p.PaymentReference).HasMaxLength(200);
            entity.Property(p => p.ProviderReference).HasMaxLength(200);
            entity.Property(p => p.Notes).HasMaxLength(2000);
            entity.HasIndex(p => p.InstructorProfileId);
            entity.HasIndex(p => p.Status);
            entity.HasOne(p => p.InstructorProfile).WithMany(ip => ip.Payouts)
                .HasForeignKey(p => p.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstructorPayoutMethod>(entity =>
        {
            entity.HasKey(method => method.Id);
            entity.Property(method => method.Type).HasConversion<string>().HasMaxLength(32);
            entity.Property(method => method.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(method => method.ProviderName).HasMaxLength(100).IsRequired();
            entity.Property(method => method.AccountHolderName).HasMaxLength(200).IsRequired();
            entity.Property(method => method.BankName).HasMaxLength(200);
            entity.Property(method => method.Country).HasMaxLength(64);
            entity.Property(method => method.Currency).HasMaxLength(3).IsRequired();
            entity.Property(method => method.MaskedDestination).HasMaxLength(64).IsRequired();
            entity.Property(method => method.ProviderDestinationToken).HasMaxLength(500);
            entity.HasIndex(method => new { method.InstructorProfileId, method.IsDefault });
            entity.HasOne(method => method.InstructorProfile).WithMany()
                .HasForeignKey(method => method.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstructorFinancialLedgerEntry>(entity =>
        {
            entity.HasKey(entry => entry.Id);
            entity.Property(entry => entry.EntryType).HasConversion<string>().HasMaxLength(32);
            entity.Property(entry => entry.Amount).HasPrecision(10, 2);
            entity.Property(entry => entry.Currency).HasMaxLength(3).IsRequired();
            entity.Property(entry => entry.Reference).HasMaxLength(200).IsRequired();
            entity.Property(entry => entry.Description).HasMaxLength(2000);
            entity.HasIndex(entry => new { entry.InstructorProfileId, entry.RecordedAtUtc });
            entity.HasOne(entry => entry.InstructorProfile).WithMany()
                .HasForeignKey(entry => entry.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(entry => entry.Course).WithMany()
                .HasForeignKey(entry => entry.CourseId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(entry => entry.PaymentOrder).WithMany()
                .HasForeignKey(entry => entry.PaymentOrderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(entry => entry.Payout).WithMany()
                .HasForeignKey(entry => entry.PayoutId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<InstructorTaxProfile>(entity =>
        {
            entity.HasKey(profile => profile.Id);
            entity.Property(profile => profile.CountryCode).HasMaxLength(2).IsRequired();
            entity.Property(profile => profile.TaxResidency).HasMaxLength(100);
            entity.Property(profile => profile.TaxIdentificationMasked).HasMaxLength(64);
            entity.Property(profile => profile.Status).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(profile => profile.InstructorProfileId).IsUnique();
            entity.HasOne(profile => profile.InstructorProfile).WithMany()
                .HasForeignKey(profile => profile.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstructorFinancialStatement>(entity =>
        {
            entity.HasKey(statement => statement.Id);
            entity.Property(statement => statement.Currency).HasMaxLength(3).IsRequired();
            entity.Property(statement => statement.GrossSales).HasPrecision(10, 2);
            entity.Property(statement => statement.Discounts).HasPrecision(10, 2);
            entity.Property(statement => statement.Refunds).HasPrecision(10, 2);
            entity.Property(statement => statement.Fees).HasPrecision(10, 2);
            entity.Property(statement => statement.Commission).HasPrecision(10, 2);
            entity.Property(statement => statement.NetEarnings).HasPrecision(10, 2);
            entity.Property(statement => statement.Payouts).HasPrecision(10, 2);
            entity.Property(statement => statement.ClosingBalance).HasPrecision(10, 2);
            entity.Property(statement => statement.Status).HasMaxLength(32);
            entity.HasIndex(statement => new { statement.InstructorProfileId, statement.PeriodFromUtc, statement.PeriodToUtc });
        });

        builder.Entity<InstructorFinancialAuditEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EventType).HasMaxLength(64).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(2000).IsRequired();
            entity.HasIndex(e => new { e.InstructorProfileId, e.OccurredAtUtc });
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
            entity.Property(a => a.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(a => a.Priority).HasConversion<string>().HasMaxLength(32);
            entity.Property(a => a.TargetAudience).HasMaxLength(64);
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

        builder.Entity<CourseCommunitySettings>(entity =>
        {
            entity.HasKey(settings => settings.Id);
            entity.Property(settings => settings.DiscussionGuidelines).HasMaxLength(10000);
            entity.HasIndex(settings => settings.CourseId).IsUnique();
            entity.HasOne(settings => settings.Course).WithMany()
                .HasForeignKey(settings => settings.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CommunityCategory>(entity =>
        {
            entity.HasKey(category => category.Id);
            entity.Property(category => category.Name).HasMaxLength(100).IsRequired();
            entity.Property(category => category.Description).HasMaxLength(1000);
            entity.Property(category => category.Icon).HasMaxLength(64).IsRequired();
            entity.HasIndex(category => new { category.CourseId, category.DisplayOrder });
            entity.HasOne(category => category.Course).WithMany()
                .HasForeignKey(category => category.CourseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<DiscussionContentHistory>(entity =>
        {
            entity.HasKey(history => history.Id);
            entity.Property(history => history.PreviousContent).HasMaxLength(20000).IsRequired();
            entity.Property(history => history.ChangeReason).HasMaxLength(2000);
            entity.HasIndex(history => new { history.DiscussionId, history.ChangedAtUtc });
            entity.HasIndex(history => new { history.ReplyId, history.ChangedAtUtc });
            entity.HasOne(history => history.Discussion).WithMany()
                .HasForeignKey(history => history.DiscussionId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(history => history.Reply).WithMany()
                .HasForeignKey(history => history.ReplyId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(history => history.ChangedBy).WithMany()
                .HasForeignKey(history => history.ChangedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<MessageConversation>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Kind).HasConversion<string>().HasMaxLength(16);
            entity.Property(c => c.Subject).HasMaxLength(200);
            entity.HasIndex(c => c.LastMessageAtUtc);
            entity.HasIndex(c => c.CreatedByUserId);
            entity.HasIndex(c => c.CourseId);
            entity.HasOne(c => c.CreatedBy).WithMany()
                .HasForeignKey(c => c.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(c => c.Course).WithMany()
                .HasForeignKey(c => c.CourseId).OnDelete(DeleteBehavior.SetNull);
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

        builder.Entity<InstructorCommunicationSettings>(entity =>
        {
            entity.HasKey(settings => settings.Id);
            entity.Property(settings => settings.NotificationFrequency).HasMaxLength(32).IsRequired();
            entity.Property(settings => settings.DefaultAnnouncementTimezone).HasMaxLength(64).IsRequired();
            entity.Property(settings => settings.DefaultAnnouncementPriority).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(settings => settings.InstructorProfileId).IsUnique();
            entity.HasOne(settings => settings.InstructorProfile).WithMany()
                .HasForeignKey(settings => settings.InstructorProfileId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstructorCommunicationAuditEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.EventType).HasMaxLength(64).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(2000).IsRequired();
            entity.HasIndex(e => new { e.InstructorProfileId, e.OccurredAtUtc });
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

        builder.Entity<StudySession>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Title).HasMaxLength(200).IsRequired();
            entity.Property(s => s.Notes).HasMaxLength(5000);
            entity.Property(s => s.Type).HasConversion<string>().HasMaxLength(24);
            entity.Property(s => s.Status).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(s => s.StudentUserId);
            entity.HasIndex(s => s.StartAtUtc);
            entity.HasIndex(s => new { s.StudentUserId, s.StartAtUtc });
            entity.HasOne(s => s.Student).WithMany()
                .HasForeignKey(s => s.StudentUserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(s => s.Course).WithMany()
                .HasForeignKey(s => s.CourseId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<StudyPlan>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Name).HasMaxLength(200).IsRequired();
            entity.Property(p => p.Description).HasMaxLength(2000);
            entity.HasIndex(p => p.StudentUserId);
            entity.HasIndex(p => new { p.StudentUserId, p.StartDate, p.EndDate });
            entity.HasOne(p => p.Student).WithMany()
                .HasForeignKey(p => p.StudentUserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<QuestionBankItem>(entity =>
        {
            entity.HasKey(q => q.Id);
            entity.Property(q => q.Question).HasMaxLength(1000).IsRequired();
            entity.Property(q => q.Answer).HasMaxLength(5000);
            entity.Property(q => q.Explanation).HasMaxLength(1000);
            entity.Property(q => q.Difficulty).HasConversion<string>().HasMaxLength(24);
            entity.Property(q => q.Tags).HasMaxLength(200);
            entity.Property(q => q.Source).HasMaxLength(200);
            entity.HasIndex(q => q.StudentUserId);
            entity.HasIndex(q => q.CourseId);
            entity.HasIndex(q => new { q.StudentUserId, q.CourseId });
            entity.HasOne(q => q.Student).WithMany()
                .HasForeignKey(q => q.StudentUserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(q => q.Course).WithMany()
                .HasForeignKey(q => q.CourseId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<QuestionReview>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.HasIndex(r => r.QuestionBankItemId);
            entity.HasIndex(r => r.NextReviewAtUtc);
            entity.HasIndex(r => new { r.QuestionBankItemId, r.ReviewedAtUtc });
            entity.HasOne(r => r.QuestionBankItem).WithMany(q => q.Reviews)
                .HasForeignKey(r => r.QuestionBankItemId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SpacedRepetitionSettings>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.HasIndex(s => s.StudentUserId).IsUnique();
            entity.HasOne(s => s.Student).WithMany()
                .HasForeignKey(s => s.StudentUserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ClinicalCase>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Title).HasMaxLength(300).IsRequired();
            entity.Property(c => c.PatientInitials).HasMaxLength(200).IsRequired();
            entity.Property(c => c.PatientGender).HasMaxLength(20).IsRequired();
            entity.Property(c => c.ChiefComplaint).HasMaxLength(500);
            entity.Property(c => c.HistoryOfPresentIllness).HasMaxLength(5000);
            entity.Property(c => c.PastMedicalHistory).HasMaxLength(5000);
            entity.Property(c => c.Medications).HasMaxLength(2000);
            entity.Property(c => c.Allergies).HasMaxLength(2000);
            entity.Property(c => c.FamilyHistory).HasMaxLength(2000);
            entity.Property(c => c.SocialHistory).HasMaxLength(2000);
            entity.Property(c => c.ReviewOfSystems).HasMaxLength(5000);
            entity.Property(c => c.PhysicalExamination).HasMaxLength(5000);
            entity.Property(c => c.Assessment).HasMaxLength(5000);
            entity.Property(c => c.DifferentialDiagnosis).HasMaxLength(5000);
            entity.Property(c => c.Plan).HasMaxLength(5000);
            entity.Property(c => c.FollowUp).HasMaxLength(5000);
            entity.Property(c => c.Reflection).HasMaxLength(5000);
            entity.Property(c => c.Tags).HasMaxLength(1000);
            entity.Property(c => c.ReviewerComments).HasMaxLength(2000);
            entity.Property(c => c.Specialty).HasConversion<string>().HasMaxLength(32);
            entity.Property(c => c.Status).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(c => c.StudentUserId);
            entity.HasIndex(c => c.CourseId);
            entity.HasIndex(c => c.Status);
            entity.HasIndex(c => c.Specialty);
            entity.HasIndex(c => c.CreatedAtUtc);
            entity.HasOne(c => c.Student).WithMany()
                .HasForeignKey(c => c.StudentUserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(c => c.Course).WithMany()
                .HasForeignKey(c => c.CourseId).OnDelete(DeleteBehavior.SetNull);
            entity.HasOne(c => c.ReviewedBy).WithMany()
                .HasForeignKey(c => c.ReviewedByUserId).OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<ClinicalCaseAttachment>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.FileName).HasMaxLength(500).IsRequired();
            entity.Property(a => a.ContentType).HasMaxLength(100).IsRequired();
            entity.Property(a => a.StoragePath).HasMaxLength(2048).IsRequired();
            entity.Property(a => a.Description).HasMaxLength(200);
            entity.HasIndex(a => a.ClinicalCaseId);
            entity.HasOne(a => a.ClinicalCase).WithMany(c => c.Attachments)
                .HasForeignKey(a => a.ClinicalCaseId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ClinicalCaseComment>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Content).HasMaxLength(3000).IsRequired();
            entity.HasIndex(c => c.ClinicalCaseId);
            entity.HasIndex(c => c.AuthorUserId);
            entity.HasIndex(c => c.CreatedAtUtc);
            entity.HasOne(c => c.ClinicalCase).WithMany(cc => cc.Comments)
                .HasForeignKey(c => c.ClinicalCaseId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(c => c.Author).WithMany()
                .HasForeignKey(c => c.AuthorUserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<CompetencyFramework>(entity =>
        {
            entity.HasKey(f => f.Id);
            entity.Property(f => f.Name).HasMaxLength(200).IsRequired();
            entity.Property(f => f.Description).HasMaxLength(1000);
            entity.Property(f => f.Version).HasMaxLength(100).IsRequired();
            entity.HasIndex(f => f.IsActive);
            entity.HasMany(f => f.Competencies).WithOne(c => c.Framework)
                .HasForeignKey(c => c.FrameworkId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Competency>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Code).HasMaxLength(300).IsRequired();
            entity.Property(c => c.Title).HasMaxLength(500).IsRequired();
            entity.Property(c => c.Description).HasMaxLength(2000);
            entity.Property(c => c.Domain).HasConversion<string>().HasMaxLength(32);
            entity.HasIndex(c => c.FrameworkId);
            entity.HasIndex(c => c.ParentCompetencyId);
            entity.HasIndex(c => c.Domain);
            entity.HasIndex(c => c.Code).IsUnique();
            entity.HasOne(c => c.Framework).WithMany(f => f.Competencies)
                .HasForeignKey(c => c.FrameworkId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(c => c.ParentCompetency).WithMany(c => c.SubCompetencies)
                .HasForeignKey(c => c.ParentCompetencyId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CompetencyAssessment>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Title).HasMaxLength(300).IsRequired();
            entity.Property(a => a.Description).HasMaxLength(2000);
            entity.Property(a => a.Method).HasConversion<string>().HasMaxLength(32);
            entity.Property(a => a.ExpectedLevel).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(a => a.CompetencyId);
            entity.HasOne(a => a.Competency).WithMany(c => c.Assessments)
                .HasForeignKey(a => a.CompetencyId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<StudentCompetencyProgress>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.CurrentLevel).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(p => p.StudentUserId);
            entity.HasIndex(p => p.CompetencyId);
            entity.HasIndex(p => new { p.StudentUserId, p.CompetencyId }).IsUnique();
            entity.HasOne(p => p.Student).WithMany()
                .HasForeignKey(p => p.StudentUserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(p => p.Competency).WithMany(c => c.StudentProgress)
                .HasForeignKey(p => p.CompetencyId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<StudentCompetencyAssessment>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.AssessedLevel).HasConversion<string>().HasMaxLength(24);
            entity.Property(a => a.Feedback).HasMaxLength(2000);
            entity.Property(a => a.Evidence).HasMaxLength(2000);
            entity.HasIndex(a => a.StudentUserId);
            entity.HasIndex(a => a.CompetencyId);
            entity.HasIndex(a => a.AssessmentId);
            entity.HasIndex(a => a.AssessedByUserId);
            entity.HasOne(a => a.Student).WithMany()
                .HasForeignKey(a => a.StudentUserId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(a => a.Competency).WithMany()
                .HasForeignKey(a => a.CompetencyId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(a => a.Assessment).WithMany(a => a.StudentAssessments)
                .HasForeignKey(a => a.AssessmentId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(a => a.AssessedBy).WithMany()
                .HasForeignKey(a => a.AssessedByUserId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CompetencyMilestone>(entity =>
        {
            entity.HasKey(m => m.Id);
            entity.Property(m => m.Title).HasMaxLength(300).IsRequired();
            entity.Property(m => m.Description).HasMaxLength(2000);
            entity.Property(m => m.Domain).HasConversion<string>().HasMaxLength(32);
            entity.Property(m => m.TargetLevel).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(m => m.StudentUserId);
            entity.HasIndex(m => m.Domain);
            entity.HasOne(m => m.Student).WithMany()
                .HasForeignKey(m => m.StudentUserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<StudyGroup>(entity =>
        {
            entity.HasKey(g => g.Id);
            entity.Property(g => g.Name).HasMaxLength(200).IsRequired();
            entity.Property(g => g.Description).HasMaxLength(2000);
            entity.Property(g => g.Subject).HasMaxLength(100);
            entity.Property(g => g.CourseId).HasMaxLength(100);
            entity.Property(g => g.Status).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(g => g.OwnerUserId);
            entity.HasIndex(g => g.Status);
            entity.HasIndex(g => g.Subject);
            entity.HasOne(g => g.Owner).WithMany()
                .HasForeignKey(g => g.OwnerUserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<StudyGroupMember>(entity =>
        {
            entity.HasKey(m => m.Id);
            entity.Property(m => m.Role).HasConversion<string>().HasMaxLength(24);
            entity.HasIndex(m => m.StudyGroupId);
            entity.HasIndex(m => m.UserId);
            entity.HasIndex(m => new { m.StudyGroupId, m.UserId }).IsUnique();
entity.HasOne(m => m.StudyGroup).WithMany(g => g.Members)
                  .HasForeignKey(m => m.StudyGroupId).OnDelete(DeleteBehavior.NoAction);
              entity.HasOne(m => m.User).WithMany()
                  .HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<StudyGroupPost>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Content).HasMaxLength(5000).IsRequired();
            entity.HasIndex(p => p.StudyGroupId);
            entity.HasIndex(p => p.AuthorUserId);
            entity.HasIndex(p => p.ParentPostId);
entity.HasOne(p => p.StudyGroup).WithMany(g => g.Posts)
                  .HasForeignKey(p => p.StudyGroupId).OnDelete(DeleteBehavior.NoAction);
              entity.HasOne(p => p.Author).WithMany()
                  .HasForeignKey(p => p.AuthorUserId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(p => p.ParentPost).WithMany(p => p.Replies)
                .HasForeignKey(p => p.ParentPostId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<StudyGroupEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).HasMaxLength(300).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.Location).HasMaxLength(500);
            entity.Property(e => e.MeetingUrl).HasMaxLength(500);
            entity.HasIndex(e => e.StudyGroupId);
            entity.HasIndex(e => e.CreatorUserId);
            entity.HasIndex(e => e.StartsAtUtc);
            entity.HasOne(e => e.StudyGroup).WithMany(g => g.Events)
                .HasForeignKey(e => e.StudyGroupId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(e => e.Creator).WithMany()
                .HasForeignKey(e => e.CreatorUserId).OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<StudyGroupEventAttendee>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.HasIndex(a => a.StudyGroupEventId);
            entity.HasIndex(a => a.UserId);
            entity.HasIndex(a => new { a.StudyGroupEventId, a.UserId }).IsUnique();
entity.HasOne(a => a.StudyGroupEvent).WithMany(e => e.Attendees)
                  .HasForeignKey(a => a.StudyGroupEventId).OnDelete(DeleteBehavior.NoAction);
              entity.HasOne(a => a.User).WithMany()
                  .HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.NoAction);
        });

        // Dashboard Read Models (keyless, mapped to SQL views)
        builder.Entity<StudentDashboardSummary>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("StudentDashboardSummary", "dbo");
            entity.Property(e => e.StudentUserId).HasColumnName("StudentUserId");
        });

        builder.Entity<StudentCourseProgress>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("StudentCourseProgress", "dbo");
        });

        builder.Entity<StudentUpcomingActivity>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("StudentUpcomingActivity", "dbo");
        });

        builder.Entity<StudentScheduleItem>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("StudentScheduleItem", "dbo");
        });

        builder.Entity<StudentNotificationPreview>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("StudentNotificationPreview", "dbo");
        });

        builder.Entity<StudentReminder>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("StudentReminder", "dbo");
        });

        builder.Entity<StudentRecentActivity>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("StudentRecentActivity", "dbo");
        });

        builder.Entity<StudentLearningAnalytics>(entity =>
        {
            entity.HasNoKey();
            entity.ToView("StudentLearningAnalytics", "dbo");
        });

        builder.Entity<InstructorAccountPreference>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId).IsUnique();
            entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstructorAppearancePreference>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId).IsUnique();
            entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstructorLocalizationPreference>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId).IsUnique();
            entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstructorTeachingPreference>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId).IsUnique();
            entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstructorWorkspacePreference>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId).IsUnique();
            entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstructorCalendarPreference>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId).IsUnique();
            entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstructorCommunicationConsent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId).IsUnique();
            entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstructorSavedView>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.UserId, e.Module });
            entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<InstructorSettingsAuditLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.CreatedAtUtc);
            entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AccountDataExportRequest>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Status);
            entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AccountLifecycleRequest>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Status);
            entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SupportRequest>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.Category);
            entity.HasOne(e => e.User).WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
