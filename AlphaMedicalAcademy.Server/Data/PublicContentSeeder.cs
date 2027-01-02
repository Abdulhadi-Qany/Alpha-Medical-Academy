using Microsoft.EntityFrameworkCore;

namespace AlphaMedicalAcademy.Server.Data;

public static class PublicContentSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context, CancellationToken cancellationToken = default)
    {
        await SeedPagesAsync(context, cancellationToken);
        await SeedBlogAsync(context, cancellationToken);
        // Sample testimonials, instructors and stats are intentionally not seeded.
        // Remove any previously seeded sample rows so the sections stay hidden until real content is added.
        await RemoveSampleContentAsync(context, cancellationToken);
        await SeedPlansAsync(context, cancellationToken);
        await SeedPromotionsAsync(context, cancellationToken);
        await SeedFaqAsync(context, cancellationToken);
        await SeedBenefitsAsync(context, cancellationToken);
        await SeedStepsAsync(context, cancellationToken);
    }

    private static async Task SeedPromotionsAsync(ApplicationDbContext context, CancellationToken cancellationToken)
    {
        if (await context.Coupons.AnyAsync(cancellationToken)
            && await context.Campaigns.AnyAsync(cancellationToken)
            && await context.Scholarships.AnyAsync(cancellationToken)) return;

        var now = DateTimeOffset.UtcNow;

        if (!await context.Coupons.AnyAsync(cancellationToken))
        {
            context.Coupons.AddRange(
                new Coupon
                {
                    Id = Guid.NewGuid(),
                    Code = "WELCOME10",
                    Description = "10% off any purchase for new learners.",
                    Type = CouponType.Percentage,
                    Value = 10m,
                    Currency = "USD",
                    Scope = CouponScope.All,
                    PerUserLimit = 1,
                    FirstPurchaseOnly = true,
                    StartsAtUtc = now.AddDays(-1),
                    ExpiresAtUtc = now.AddYears(1),
                    IsActive = true,
                    CreatedAtUtc = now
                },
                new Coupon
                {
                    Id = Guid.NewGuid(),
                    Code = "SAVE25",
                    Description = "Flat $25 off orders of $50 or more.",
                    Type = CouponType.FixedAmount,
                    Value = 25m,
                    Currency = "USD",
                    Scope = CouponScope.All,
                    MinPurchaseAmount = 50m,
                    PerUserLimit = 1,
                    StartsAtUtc = now.AddDays(-1),
                    ExpiresAtUtc = now.AddYears(1),
                    IsActive = true,
                    CreatedAtUtc = now
                });
        }

        if (!await context.Campaigns.AnyAsync(cancellationToken))
        {
            context.Campaigns.Add(new Campaign
            {
                Id = Guid.NewGuid(),
                Name = "Winter Clinical Skills",
                Description = "Seasonal promotion across the whole catalogue.",
                StartsAtUtc = now.AddDays(-1),
                EndsAtUtc = now.AddDays(30),
                Status = CampaignStatus.Active,
                DiscountType = CouponType.Percentage,
                DiscountValue = 20m,
                Currency = "USD",
                CreatedAtUtc = now
            });
        }

        if (!await context.Scholarships.AnyAsync(cancellationToken))
        {
            var courseIds = await context.Courses.AsNoTracking()
                .OrderBy(c => c.CreatedAtUtc)
                .Select(c => c.Id)
                .Take(3)
                .ToListAsync(cancellationToken);

            var merit = new Scholarship
            {
                Id = Guid.NewGuid(),
                Name = "Merit Scholarship",
                Description = "Covers half of the course fee for high-achieving learners.",
                Type = ScholarshipType.Partial,
                CoveragePercent = 50m,
                Currency = "USD",
                EligibilityCriteriaJson = "[\"Enrolled or enrolling student\",\"Statement of purpose\"]",
                DurationMonths = 12,
                StartsAtUtc = now.AddDays(-1),
                EndsAtUtc = now.AddDays(60),
                Status = ScholarshipStatus.Active,
                ApplicationOpen = true,
                CreatedAtUtc = now
            };

            var grant = new Scholarship
            {
                Id = Guid.NewGuid(),
                Name = "Full Access Grant",
                Description = "Full tuition coverage for applicants with demonstrated financial need.",
                Type = ScholarshipType.Full,
                CoveragePercent = 100m,
                Currency = "USD",
                EligibilityCriteriaJson = "[\"Financial need assessment\",\"Supporting documents\"]",
                DurationMonths = 6,
                StartsAtUtc = now.AddDays(-1),
                EndsAtUtc = now.AddDays(45),
                Status = ScholarshipStatus.Active,
                ApplicationOpen = true,
                CreatedAtUtc = now
            };

            context.Scholarships.AddRange(merit, grant);
            foreach (var courseId in courseIds)
            {
                context.ScholarshipCourses.Add(new ScholarshipCourse { Id = Guid.NewGuid(), ScholarshipId = merit.Id, CourseId = courseId });
                context.ScholarshipCourses.Add(new ScholarshipCourse { Id = Guid.NewGuid(), ScholarshipId = grant.Id, CourseId = courseId });
            }
        }

        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task RemoveSampleContentAsync(ApplicationDbContext context, CancellationToken cancellationToken)
    {
        var sampleTestimonialNames = new[] { "Grace Okoro", "Dr. Ibrahim Suleiman", "Mei Lin Chen", "Fatima Al-Hassan" };
        var sampleInstructorSlugs = new[] { "amina-farouk", "daniel-mensah", "grace-okoro", "sofia-alvarez" };
        var sampleStatLabels = new[] { "Active learners", "Expert educators", "Published courses", "Countries reached" };

        var testimonials = await context.Testimonials
            .Where(t => sampleTestimonialNames.Contains(t.StudentName))
            .ToListAsync(cancellationToken);
        if (testimonials.Count > 0) context.Testimonials.RemoveRange(testimonials);

        var instructors = await context.InstructorProfiles
            .Where(i => sampleInstructorSlugs.Contains(i.Slug))
            .ToListAsync(cancellationToken);
        if (instructors.Count > 0) context.InstructorProfiles.RemoveRange(instructors);

        var stats = await context.SiteStats
            .Where(s => sampleStatLabels.Contains(s.Label))
            .ToListAsync(cancellationToken);
        if (stats.Count > 0) context.SiteStats.RemoveRange(stats);

        if (testimonials.Count > 0 || instructors.Count > 0 || stats.Count > 0)
            await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedPagesAsync(ApplicationDbContext context, CancellationToken cancellationToken)
    {
        var existing = await context.ContentPages.Select(page => page.Slug).ToListAsync(cancellationToken);
        var existingSet = existing.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var now = DateTimeOffset.UtcNow;
        var pages = new[]
        {
            new ContentPage
            {
                Slug = "home", Title = "Knowledge that moves healthcare forward.",
                Subtitle = "Learn from expert educators, build practical knowledge, and take the next step in your healthcare journey.",
                Body = "Alpha Medical Academy is a modern learning platform created for the people who care for people. Explore evidence-based courses across medicine, nursing, pharmacy, and the allied health professions, taught by practising clinicians and educators.",
                MetaTitle = "Alpha Medical Academy — Learn Medicine. Advance Knowledge. Transform Healthcare.",
                MetaDescription = "Professional healthcare education from expert educators. Browse accredited courses in medicine, nursing, pharmacy and allied health, and advance your clinical knowledge with Alpha Medical Academy.",
                SortOrder = 0
            },
            new ContentPage
            {
                Slug = "about", Title = "About the academy",
                Subtitle = "A new standard in medical learning, built around the people who deliver care.",
                Body = "Alpha Medical Academy was founded on a simple belief: excellent healthcare begins with well-supported, continually learning professionals. We bring together practising clinicians, academic educators, and instructional designers to create courses that are rigorous, practical, and humane.\n\nOur faculty spans medicine, nursing, pharmacy, dentistry, midwifery, public health, and the diagnostic sciences. Every course is reviewed through our academic quality process before publication, so learners can trust the material in front of them.\n\nWe are building a community of learners who value clarity, evidence, and compassion. Whether you are a student beginning your clinical journey or an experienced practitioner refreshing your knowledge, there is a place for you here.",
                MetaTitle = "About Alpha Medical Academy",
                MetaDescription = "Learn about Alpha Medical Academy's mission, faculty, and academic review process for evidence-based healthcare education.",
                SortOrder = 1
            },
            new ContentPage
            {
                Slug = "privacy", Title = "Privacy policy",
                Subtitle = "How Alpha Medical Academy collects, uses, and protects your information.",
                Body = "This privacy policy explains how Alpha Medical Academy handles personal information when you use our website and learning platform.\n\nInformation we collect: account details you provide at registration, learning activity and progress, assessment attempts, and technical data such as IP address and browser information used to keep the service secure.\n\nHow we use information: to provide and improve the learning experience, to verify certificates, to secure accounts, and to send service-related communications. We do not sell personal information.\n\nYour choices: you may update your profile, request a copy of your data, or request deletion by contacting our support team. We retain information only as long as necessary for the purposes described here or as required by law.\n\nContact: privacy@alphamedicalacademy.example for any privacy question or request.",
                MetaTitle = "Privacy Policy — Alpha Medical Academy",
                MetaDescription = "Read how Alpha Medical Academy collects, uses, and safeguards your personal information.",
                SortOrder = 2
            },
            new ContentPage
            {
                Slug = "terms", Title = "Terms and conditions",
                Subtitle = "The terms that govern your use of Alpha Medical Academy.",
                Body = "By creating an account or enrolling in a course you agree to these terms.\n\nUse of the service: you agree to provide accurate information, to use the platform lawfully, and not to share or redistribute course materials without permission.\n\nIntellectual property: course content remains the property of Alpha Medical Academy and its contributors and is licensed to you for personal learning only.\n\nCertificates: certificates are issued based on completion criteria and may be verified using the certificate number. Misrepresentation of credentials is prohibited.\n\nChanges: we may update these terms as the service evolves. Material changes will be communicated through the platform.",
                MetaTitle = "Terms and Conditions — Alpha Medical Academy",
                MetaDescription = "The terms and conditions governing use of the Alpha Medical Academy learning platform.",
                SortOrder = 3
            },
            new ContentPage
            {
                Slug = "refund", Title = "Refund policy",
                Subtitle = "Our approach to course refunds and cancellations.",
                Body = "We want you to learn with confidence. If a paid course does not meet your expectations, you may request a refund within fourteen days of purchase provided you have completed less than twenty percent of the course material.\n\nTo request a refund, contact our support team with your account email and the course title. Approved refunds are returned to the original payment method within ten business days.\n\nFree courses and promotional enrolments are not eligible for refunds. Where payment processing is not yet available, no charges are made.",
                MetaTitle = "Refund Policy — Alpha Medical Academy",
                MetaDescription = "Alpha Medical Academy's refund and cancellation policy for paid courses.",
                SortOrder = 4
            },
            new ContentPage
            {
                Slug = "accessibility", Title = "Accessibility statement",
                Subtitle = "Our commitment to making Alpha Medical Academy accessible to everyone.",
                Body = "Alpha Medical Academy is committed to ensuring digital accessibility for people with disabilities. We are continually improving the user experience for everyone and applying the relevant accessibility standards.\n\nMeasures to support accessibility: Alpha Medical Academy includes accessibility as part of our mission statement; accessibility is part of our internal policies; accessibility is integrated into our procurement practices; we provide continual accessibility training for our staff.\n\nConformance status: The Web Content Accessibility Guidelines (WCAG) defines requirements for designers and developers to improve accessibility for people with disabilities. It defines three levels of conformance: Level A, Level AA, and Level AAA. Alpha Medical Academy is partially conformant with WCAG 2.1 Level AA. Partially conformant means that some parts of the content do not fully conform to the accessibility standard.\n\nFeedback: We welcome your feedback on the accessibility of Alpha Medical Academy. Please let us know if you encounter accessibility barriers.\n\nPhone: +1 (555) 000-0000\nEmail: accessibility@alphamedicalacademy.example\nWe try to respond to feedback within five business days.\n\nTechnical specifications: Accessibility of Alpha Medical Academy relies on the following technologies: HTML, WAI-ARIA, CSS, JavaScript.\n\nAssessment approach: Alpha Medical Academy assessed the accessibility of the platform by self-evaluation and external evaluation.",
                MetaTitle = "Accessibility Statement — Alpha Medical Academy",
                MetaDescription = "Alpha Medical Academy's commitment to digital accessibility and conformance with WCAG 2.1 Level AA.",
                SortOrder = 5
            },
            new ContentPage
            {
                Slug = "learning-pathways", Title = "Learning pathways",
                Subtitle = "Structured routes to build expertise in your field.",
                Body = "Learning pathways guide you through a curated sequence of courses designed to build deep expertise in a specific clinical or professional area. Each pathway combines foundational knowledge with advanced practice, helping you progress systematically from core concepts to specialised application.\n\nHow pathways work: A pathway consists of three to six courses that build on each other. Complete them in order, or focus on the modules most relevant to your current role. Track your progress, earn certificates for each course, and receive a pathway completion badge when you finish the full sequence.\n\nAvailable pathways:\n\nClinical Foundations — Core medical sciences, clinical reasoning, and diagnostic skills for early-career clinicians.\nNursing Leadership — Ward management, mentorship, quality improvement, and education for nurses advancing into leadership roles.\nPharmacy Practice — Prescribing safety, antimicrobial stewardship, and medicines optimisation for pharmacists and prescribers.\nPublic Health Essentials — Epidemiology, health promotion, evidence translation, and community health for public health practitioners.\nMidwifery & Maternal Health — Antenatal, intrapartum, and postnatal care pathways for midwives and obstetric teams.\nAllied Health Professions — Cross-disciplinary pathways for physiotherapists, radiographers, and allied health professionals.\n\nEach pathway is designed by expert educators and reviewed through our academic quality process. Courses within a pathway can be taken individually, but completing the full pathway demonstrates sustained commitment to a specialty area.",
                MetaTitle = "Learning Pathways — Alpha Medical Academy",
                MetaDescription = "Structured learning pathways for clinical and professional development in healthcare. Build expertise with curated course sequences.",
                SortOrder = 6
            },
            new ContentPage
            {
                Slug = "admissions", Title = "Admissions and how it works",
                Subtitle = "Simple steps to start learning with Alpha Medical Academy.",
                Body = "Getting started with Alpha Medical Academy is straightforward. Whether you are a student, a practising clinician, or an institution, the process is designed to get you learning quickly.\n\nCreate your account — Sign up with your email address and choose a secure password. You will receive a confirmation email to verify your account.\n\nChoose a course or pathway — Browse the catalogue by department, category, or learning pathway. Filter by level, language, duration, and price to find what fits your goals.\n\nEnrol and learn — Free courses are available immediately. Paid courses require a Professional or Institutional membership. Your progress is saved automatically so you can learn at your own pace, on any device.\n\nEarn your certificate — Complete the required lessons and assessments to earn a verifiable completion certificate. Each certificate has a unique number that can be validated on our website.\n\nFor institutions — Team enrolment, cohort reporting, and dedicated support are available through our Institutional membership. Contact our sales team to discuss your organisation's needs.",
                MetaTitle = "Admissions — Alpha Medical Academy",
                MetaDescription = "How to enrol in Alpha Medical Academy courses. Simple steps from account creation to certificate completion.",
                SortOrder = 7
            }
        };

        var missing = pages.Where(page => !existingSet.Contains(page.Slug)).ToArray();
        if (missing.Length > 0)
        {
            foreach (var page in missing)
            {
                page.CreatedAtUtc = now;
                page.UpdatedAtUtc = now;
                page.PublishedAtUtc = now;
            }
            await context.ContentPages.AddRangeAsync(missing, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task SeedBlogAsync(ApplicationDbContext context, CancellationToken cancellationToken)
    {
        var existing = await context.BlogPosts.Select(post => post.Slug).ToListAsync(cancellationToken);
        var existingSet = existing.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var now = DateTimeOffset.UtcNow;
        var posts = new[]
        {
            new BlogPost
            {
                Slug = "building-a-lifelong-learning-habit", Title = "Building a lifelong learning habit in medicine",
                Excerpt = "Small, consistent study routines outperform occasional cramming. Here is how to design a learning habit that survives a busy clinical schedule.",
                Body = "Medicine rewards curiosity, but busy schedules make sustained study difficult. The learners who grow fastest are rarely the ones who study the longest in a single sitting; they are the ones who return to the material often.\n\nStart with a trigger. Attach a short review session to an existing routine, such as the first coffee of the day or the commute home. Ten focused minutes, repeated daily, compound into remarkable retention over a year.\n\nUse retrieval, not rereading. Close the book and recall the key points before checking your notes. The effort of retrieval is what strengthens memory.\n\nFinally, teach what you learn. Explaining a concept to a colleague or writing a short summary forces the kind of clarity that passive review never achieves.",
                CoverImageUrl = null, AuthorName = "Dr. Amina Farouk", Category = "Learning",
                MetaTitle = "Building a lifelong learning habit in medicine",
                MetaDescription = "Practical strategies for building a sustainable medical learning habit around a busy clinical schedule.",
                ReadingMinutes = 6, PublishedAtUtc = now.AddDays(-3)
            },
            new BlogPost
            {
                Slug = "understanding-antimicrobial-stewardship", Title = "Understanding antimicrobial stewardship",
                Excerpt = "A practical introduction to the principles of antimicrobial stewardship and why they matter for every prescriber.",
                Body = "Antimicrobial resistance is one of the defining challenges of modern healthcare. Antimicrobial stewardship is the coordinated effort to use antimicrobials wisely: the right drug, at the right dose, for the right duration, and only when indicated.\n\nStewardship begins with diagnosis. Before prescribing, ask whether an antimicrobial is truly needed and, where possible, obtain cultures to guide targeted therapy.\n\nDe-escalation matters. Once culture results return, narrowing therapy reduces collateral damage to the patient's microbiome and slows resistance.\n\nEvery clinician contributes. Nursing, pharmacy, and laboratory colleagues all play a role in the stewardship effort, and communication across the team is essential.",
                CoverImageUrl = null, AuthorName = "Prof. Daniel Mensah", Category = "Clinical",
                MetaTitle = "Understanding antimicrobial stewardship",
                MetaDescription = "An introduction to antimicrobial stewardship principles for prescribers and the wider clinical team.",
                ReadingMinutes = 8, PublishedAtUtc = now.AddDays(-9)
            },
            new BlogPost
            {
                Slug = "academy-announces-new-nursing-track", Title = "Academy announces new nursing leadership track",
                Excerpt = "A new series of courses supports nurses stepping into leadership and education roles across the health system.",
                Body = "Alpha Medical Academy is pleased to announce a new nursing leadership track designed for nurses moving into charge, management, and education positions.\n\nThe track covers clinical leadership, quality improvement, mentorship, and service management, with case studies drawn from real practice.\n\nEnrolment is open now, and the first cohort begins next month. Visit the course catalogue to explore the available modules.",
                CoverImageUrl = null, AuthorName = "Alpha Newsroom", Category = "News",
                MetaTitle = "New nursing leadership track announced",
                MetaDescription = "Alpha Medical Academy announces a new nursing leadership course track for aspiring nurse leaders.",
                ReadingMinutes = 3, PublishedAtUtc = now.AddDays(-1)
            },
            new BlogPost
            {
                Slug = "evidence-based-practice-at-the-bedside", Title = "Evidence-based practice at the bedside",
                Excerpt = "How to bring current evidence into everyday clinical decisions without slowing down your workflow.",
                Body = "Evidence-based practice integrates the best available research with clinical expertise and patient values. At the bedside, the challenge is doing this efficiently.\n\nBegin with a focused question. A well-formed question about a specific patient and outcome is far more answerable than a broad topic.\n\nUse trusted summaries. Reputable clinical guidelines and evidence summaries save time compared with reading primary studies from scratch.\n\nFinally, close the loop. Reflect on whether the evidence changed your decision and share what you learned with your team.",
                CoverImageUrl = null, AuthorName = "Dr. Sofia Alvarez", Category = "Clinical",
                MetaTitle = "Evidence-based practice at the bedside",
                MetaDescription = "Practical guidance for integrating evidence-based practice into daily clinical decision making.",
                ReadingMinutes = 7, PublishedAtUtc = now.AddDays(-15)
            },
            new BlogPost
            {
                Slug = "certificates-and-continuing-education", Title = "Certificates and continuing education explained",
                Excerpt = "What our completion certificates mean, how verification works, and how to use them for your professional development record.",
                Body = "Completion certificates recognise that you have met the requirements of a course. Each certificate carries a unique number that anyone can verify on our website.\n\nCertificates are not a substitute for formal professional accreditation, but they are a useful record of continuing learning. Many learners include them in professional development portfolios.\n\nTo earn a certificate, complete the required lessons and pass any associated assessments. Your certificate becomes available from the learning dashboard once the criteria are met.",
                CoverImageUrl = null, AuthorName = "Alpha Academy Team", Category = "Academy",
                MetaTitle = "Certificates and continuing education explained",
                MetaDescription = "Understand Alpha Medical Academy completion certificates, verification, and continuing education use.",
                ReadingMinutes = 5, PublishedAtUtc = now.AddDays(-22)
            }
        };

        var missing = posts.Where(post => !existingSet.Contains(post.Slug)).ToArray();
        if (missing.Length > 0)
        {
            foreach (var post in missing)
            {
                post.CreatedAtUtc = now;
                post.UpdatedAtUtc = now;
            }
            await context.BlogPosts.AddRangeAsync(missing, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task SeedTestimonialsAsync(ApplicationDbContext context, CancellationToken cancellationToken)
    {
        if (await context.Testimonials.AnyAsync(cancellationToken)) return;
        var testimonials = new[]
        {
            new Testimonial { StudentName = "Grace Okoro", Role = "Registered Nurse", Quote = "The nursing courses are clear, practical, and respectful of my time. I finished a module between shifts and felt genuinely more confident on the ward.", Rating = 5, SortOrder = 0 },
            new Testimonial { StudentName = "Dr. Ibrahim Suleiman", Role = "General Practitioner", Quote = "Alpha's clinical courses are evidence-based and taught by people who actually practise. It is the most useful continuing education I have found.", Rating = 5, SortOrder = 1 },
            new Testimonial { StudentName = "Mei Lin Chen", Role = "Pharmacy Student", Quote = "The explanations are excellent. Complex pharmacology finally made sense, and the assessments helped it stick.", Rating = 5, SortOrder = 2 },
            new Testimonial { StudentName = "Fatima Al-Hassan", Role = "Midwife", Quote = "A warm, well-designed platform. The maternal health track supported my transition into a new role beautifully.", Rating = 5, SortOrder = 3 }
        };
        await context.Testimonials.AddRangeAsync(testimonials, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedPlansAsync(ApplicationDbContext context, CancellationToken cancellationToken)
    {
        var existingSlugs = (await context.MembershipPlans.Select(plan => plan.Slug).ToListAsync(cancellationToken))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // The five canonical plans. Existing plans are preserved; missing ones are added with full configuration.
        var plans = new[]
        {
            new MembershipPlan { Name = "Free", Slug = "free", Tagline = "Start learning with free courses and community access.", Description = "A no-cost way to explore the academy and build a learning habit.", MonthlyPrice = 0m, YearlyPrice = 0m, Currency = "USD", FeaturesJson = "[\"Selected free courses\",\"Community discussions\",\"Progress tracking\"]", LearningResourcesJson = "[\"Community notes\"]", TrialDays = 0, AccessLimit = 3, CertificateEligible = false, IsFeatured = false, CtaLabel = "Start for free", SortOrder = 0, Status = PlanStatus.Active },
            new MembershipPlan { Name = "Basic", Slug = "basic", Tagline = "Essential courses and progress tracking for focused learners.", Description = "Core clinical courses with progress tracking and community access.", MonthlyPrice = 9m, YearlyPrice = 90m, Currency = "USD", FeaturesJson = "[\"Core course library\",\"Progress tracking\",\"Community discussions\"]", LearningResourcesJson = "[\"Lesson notes\",\"Practice questions\"]", TrialDays = 7, AccessLimit = 10, CertificateEligible = true, IsFeatured = false, CtaLabel = "Choose basic", SortOrder = 1, Status = PlanStatus.Active },
            new MembershipPlan { Name = "Professional", Slug = "professional", Tagline = "Unlimited access to the full course library and certificates.", Description = "Everything in the academy, including completion certificates and priority support.", MonthlyPrice = 29m, YearlyPrice = 290m, Currency = "USD", FeaturesJson = "[\"All courses on demand\",\"Completion certificates\",\"Priority academic support\",\"Offline lesson notes\"]", LearningResourcesJson = "[\"Full resource library\",\"Offline notes\",\"Priority support\"]", TrialDays = 14, AccessLimit = null, CertificateEligible = true, IsFeatured = true, CtaLabel = "Go professional", SortOrder = 2, Status = PlanStatus.Active },
            new MembershipPlan { Name = "Premium", Slug = "premium", Tagline = "Professional plus mentorship, assessments, and early content.", Description = "Adds mentorship, advanced assessments, and early access to new material.", MonthlyPrice = 59m, YearlyPrice = 590m, Currency = "USD", FeaturesJson = "[\"Everything in Professional\",\"Mentorship sessions\",\"Advanced assessments\",\"Early access to new courses\"]", LearningResourcesJson = "[\"Full resource library\",\"Mentor office hours\",\"Assessment library\"]", TrialDays = 14, AccessLimit = null, CertificateEligible = true, IsFeatured = false, CtaLabel = "Go premium", SortOrder = 3, Status = PlanStatus.Active },
            new MembershipPlan { Name = "Institutional", Slug = "institutional", Tagline = "Team learning and reporting for hospitals and schools.", Description = "Team enrolment, cohort reporting, and a dedicated success contact for organisations.", MonthlyPrice = 199m, YearlyPrice = 1990m, Currency = "USD", FeaturesJson = "[\"Everything in Premium\",\"Team enrolment\",\"Cohort reporting\",\"Dedicated success contact\"]", LearningResourcesJson = "[\"Full resource library\",\"Cohort reporting\",\"Dedicated support\"]", TrialDays = 0, AccessLimit = null, CertificateEligible = true, IsFeatured = false, CtaLabel = "Contact sales", SortOrder = 4, Status = PlanStatus.Active }
        };

        foreach (var plan in plans)
        {
            if (existingSlugs.Contains(plan.Slug)) continue;
            context.MembershipPlans.Add(plan);
        }

        // The canonical institutional plan supersedes the legacy "institution" plan.
        if (await context.MembershipPlans.AnyAsync(p => p.Slug == "institutional", cancellationToken))
        {
            var legacy = await context.MembershipPlans.FirstOrDefaultAsync(p => p.Slug == "institution", cancellationToken);
            if (legacy is not null && legacy.Status == PlanStatus.Active)
            {
                legacy.Status = PlanStatus.Archived;
                legacy.IsActive = false;
            }
        }
        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedInstructorsAsync(ApplicationDbContext context, CancellationToken cancellationToken)
    {
        var existing = await context.InstructorProfiles.Select(instructor => instructor.Slug).ToListAsync(cancellationToken);
        var existingSet = existing.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var now = DateTimeOffset.UtcNow;
        var instructors = new[]
        {
            new InstructorProfile { Name = "Dr. Amina Farouk", Slug = "amina-farouk", Headline = "Consultant Physician & Medical Educator", Department = "Medicine", Bio = "Amina is a consultant physician with over fifteen years of bedside experience and a passion for making complex physiology understandable. She leads the academy's internal medicine curriculum.", SpecialtiesJson = "[\"Internal Medicine\",\"Cardiology\",\"Clinical Reasoning\"]", SortOrder = 0, CreatedAtUtc = now, UpdatedAtUtc = now },
            new InstructorProfile { Name = "Prof. Daniel Mensah", Slug = "daniel-mensah", Headline = "Clinical Pharmacologist", Department = "Pharmacy", Bio = "Daniel is a clinical pharmacologist whose work focuses on antimicrobial stewardship and rational prescribing. He brings real prescribing data into every session.", SpecialtiesJson = "[\"Pharmacology\",\"Antimicrobial Stewardship\",\"Prescribing Safety\"]", SortOrder = 1, CreatedAtUtc = now, UpdatedAtUtc = now },
            new InstructorProfile { Name = "Sister Grace Okoro", Slug = "grace-okoro", Headline = "Nursing Lead & Clinical Educator", Department = "Nursing", Bio = "Grace is an experienced ward nurse and educator who designs practical nursing modules grounded in the realities of clinical practice.", SpecialtiesJson = "[\"Nursing Practice\",\"Patient Safety\",\"Mentorship\"]", SortOrder = 2, CreatedAtUtc = now, UpdatedAtUtc = now },
            new InstructorProfile { Name = "Dr. Sofia Alvarez", Slug = "sofia-alvarez", Headline = "Public Health Specialist", Department = "Public Health", Bio = "Sofia is a public health specialist focused on evidence translation and community health. She teaches learners to bring current evidence to the bedside efficiently.", SpecialtiesJson = "[\"Public Health\",\"Epidemiology\",\"Evidence-Based Practice\"]", SortOrder = 3, CreatedAtUtc = now, UpdatedAtUtc = now }
        };
        var missing = instructors.Where(instructor => !existingSet.Contains(instructor.Slug)).ToArray();
        if (missing.Length > 0)
        {
            await context.InstructorProfiles.AddRangeAsync(missing, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }
    }

    private static async Task SeedFaqAsync(ApplicationDbContext context, CancellationToken cancellationToken)
    {
        if (await context.FaqItems.AnyAsync(cancellationToken)) return;
        var faqs = new[]
        {
            new FaqItem { Question = "Who can enrol in courses?", Answer = "Anyone can create an account and enrol. Some courses are free, while others require a Professional or Institution membership. All learners must accept our terms and privacy policy.", Category = "General", SortOrder = 0 },
            new FaqItem { Question = "How do completion certificates work?", Answer = "Complete the required lessons and pass any associated assessments to earn a certificate. Each certificate has a unique number that can be verified publicly on our website.", Category = "Certificates", SortOrder = 1 },
            new FaqItem { Question = "Can I learn on my phone?", Answer = "Yes. The academy works on phones, tablets, and desktops, and your progress is saved to your account so you can continue on any device.", Category = "General", SortOrder = 2 },
            new FaqItem { Question = "What is included in a Professional membership?", Answer = "Professional membership includes unlimited access to the full course library, completion certificates, priority academic support, and offline lesson notes.", Category = "Membership", SortOrder = 3 },
            new FaqItem { Question = "How do I request a refund?", Answer = "Contact our support team within fourteen days of purchase if you have completed less than twenty percent of the course. Approved refunds return to the original payment method within ten business days.", Category = "Payments", SortOrder = 4 },
            new FaqItem { Question = "Are the courses accredited?", Answer = "Our courses are reviewed through an academic quality process before publication. Certificates recognise completion and continuing learning; they are not a substitute for formal professional accreditation.", Category = "Certificates", SortOrder = 5 }
        };
        await context.FaqItems.AddRangeAsync(faqs, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedStatsAsync(ApplicationDbContext context, CancellationToken cancellationToken)
    {
        if (await context.SiteStats.AnyAsync(cancellationToken)) return;
        var stats = new[]
        {
            new SiteStat { Label = "Active learners", Value = "24,000+", SortOrder = 0 },
            new SiteStat { Label = "Expert educators", Value = "180+", SortOrder = 1 },
            new SiteStat { Label = "Published courses", Value = "320+", SortOrder = 2 },
            new SiteStat { Label = "Countries reached", Value = "40+", SortOrder = 3 }
        };
        await context.SiteStats.AddRangeAsync(stats, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedBenefitsAsync(ApplicationDbContext context, CancellationToken cancellationToken)
    {
        if (await context.LearningBenefits.AnyAsync(cancellationToken)) return;
        var benefits = new[]
        {
            new LearningBenefit { Title = "Learn from practitioners", Description = "Courses are taught by clinicians and educators who bring real bedside experience into every lesson.", Icon = "✚", SortOrder = 0 },
            new LearningBenefit { Title = "Evidence-based content", Description = "Every course reflects current evidence and is reviewed through our academic quality process.", Icon = "❖", SortOrder = 1 },
            new LearningBenefit { Title = "Learn at your pace", Description = "Study on any device, with progress saved so you can continue whenever it suits your schedule.", Icon = "◷", SortOrder = 2 },
            new LearningBenefit { Title = "Recognised certificates", Description = "Earn verifiable completion certificates to record your continuing professional learning.", Icon = "✦", SortOrder = 3 }
        };
        await context.LearningBenefits.AddRangeAsync(benefits, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedStepsAsync(ApplicationDbContext context, CancellationToken cancellationToken)
    {
        if (await context.HowItWorksSteps.AnyAsync(cancellationToken)) return;
        var steps = new[]
        {
            new HowItWorksStep { Title = "Create your account", Description = "Sign up in minutes and tell us a little about your learning goals.", SortOrder = 0 },
            new HowItWorksStep { Title = "Choose a course", Description = "Browse departments and categories, or search for the exact topic you need.", SortOrder = 1 },
            new HowItWorksStep { Title = "Learn and practise", Description = "Work through lessons and assessments at your own pace, on any device.", SortOrder = 2 },
            new HowItWorksStep { Title = "Earn your certificate", Description = "Complete the requirements and receive a verifiable completion certificate.", SortOrder = 3 }
        };
        await context.HowItWorksSteps.AddRangeAsync(steps, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
    }
}