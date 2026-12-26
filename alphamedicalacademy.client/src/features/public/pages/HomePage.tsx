import { useEffect, useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { ArrowDown, ArrowRight, ArrowUpRight, Search, Sparkles } from 'lucide-react';
import { apiRequest } from '../../../services/api';
import { CourseCard } from '../../catalog/CourseCard';
import type { CourseSummary, Department, PagedResult } from '../../catalog/types';
import {
  getHomeContent,
  getHowItWorksSteps,
  getInstructors,
  getLearningBenefits,
  getMembershipPlans,
  getSiteStats,
  getTestimonials,
  getBlogPosts,
} from '../api';
import { ArticleCard, NewsletterForm, PlanCard, SectionHeading, Stars, StateSection } from '../components';
import { errorMessage } from '../utils';
import { useSeo } from '../useSeo';
import type {
  BlogPostSummary,
  HomeContent,
  HowItWorksStep,
  InstructorSummary,
  LearningBenefit,
  MembershipPlan,
  SiteStat,
  Testimonial,
} from '../types';

interface HomeData {
  home?: HomeContent;
  departments: Department[];
  featured: CourseSummary[];
  popular: CourseSummary[];
  fresh: CourseSummary[];
  instructors: InstructorSummary[];
  stats: SiteStat[];
  benefits: LearningBenefit[];
  steps: HowItWorksStep[];
  testimonials: Testimonial[];
  plans: MembershipPlan[];
  articles: BlogPostSummary[];
}

const emptyData: HomeData = {
  departments: [],
  featured: [],
  popular: [],
  fresh: [],
  instructors: [],
  stats: [],
  benefits: [],
  steps: [],
  testimonials: [],
  plans: [],
  articles: [],
};

export function HomePage() {
  const navigate = useNavigate();
  const [data, setData] = useState<HomeData>(emptyData);
  const [loading, setLoading] = useState(true);
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [reloadKey, setReloadKey] = useState(0);

  useEffect(() => {
    let active = true;

    const safe = <T,>(promise: Promise<T>, key: string): Promise<T | undefined> =>
      promise.catch((error: unknown) => {
        if (active) setErrors((current) => ({ ...current, [key]: errorMessage(error, 'This section could not be loaded.') }));
        return undefined;
      });

    Promise.all([
      safe(getHomeContent(), 'home'),
      safe(apiRequest<Department[]>('/departments'), 'departments'),
      safe(apiRequest<PagedResult<CourseSummary>>('/courses?page=1&pageSize=3&sort=newest'), 'featured'),
      safe(apiRequest<PagedResult<CourseSummary>>('/courses?page=1&pageSize=3&sort=popular'), 'popular'),
      safe(apiRequest<PagedResult<CourseSummary>>('/courses?page=2&pageSize=3&sort=newest'), 'fresh'),
      safe(getInstructors(), 'instructors'),
      safe(getSiteStats(), 'stats'),
      safe(getLearningBenefits(), 'benefits'),
      safe(getHowItWorksSteps(), 'steps'),
      safe(getTestimonials(), 'testimonials'),
      safe(getMembershipPlans(), 'plans'),
      safe(getBlogPosts({ pageSize: 3 }), 'articles'),
    ]).then(([home, departments, featured, popular, fresh, instructors, stats, benefits, steps, testimonials, plans, articles]) => {
      if (!active) return;
      setData({
        home: home ?? undefined,
        departments: departments ?? [],
        featured: featured?.items ?? [],
        popular: popular?.items ?? [],
        fresh: fresh?.items ?? [],
        instructors: instructors ?? [],
        stats: stats ?? [],
        benefits: benefits ?? [],
        steps: steps ?? [],
        testimonials: testimonials ?? [],
        plans: plans ?? [],
        articles: articles?.items ?? [],
      });
      setLoading(false);
    });

    return () => {
      active = false;
    };
  }, [reloadKey]);

  const hero = data.home?.page;
  const title = hero?.metaTitle ?? 'Alpha Medical Academy — Learn Medicine. Advance Knowledge. Transform Healthcare.';
  const description = hero?.metaDescription ?? 'Professional healthcare education from expert educators. Browse courses in medicine, nursing, pharmacy and allied health.';

  useSeo({
    title,
    description,
    canonicalPath: '/',
    jsonLd: {
      '@context': 'https://schema.org',
      '@type': 'EducationalOrganization',
      name: 'Alpha Medical Academy',
      description,
      url: window.location.origin,
    },
  });

  function handleSearch(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const formData = new FormData(event.currentTarget);
    const term = String(formData.get('search') ?? '').trim();
    navigate(term ? `/courses?search=${encodeURIComponent(term)}` : '/courses');
  }

  const retry = () => {
    setLoading(true);
    setErrors({});
    setReloadKey((key) => key + 1);
  };

  return (
    <>
      <section className="hero-section">
        <div className="hero-copy">
          <div className="eyebrow">
            <span className="eyebrow-dot" /> A new standard in medical learning
          </div>
          <h1>{hero?.title ?? 'Knowledge that moves healthcare forward.'}</h1>
          <p className="hero-description">
            {hero?.subtitle ?? 'Learn from expert educators, build practical knowledge, and take the next step in your healthcare journey.'}
          </p>
          <form className="hero-search" onSubmit={handleSearch} role="search">
            <label className="sr-only" htmlFor="hero-course-search">
              Search courses
            </label>
            <span aria-hidden="true"><Search size={18} /></span>
            <input id="hero-course-search" name="search" placeholder="Search courses, topics, and skills" />
            <button className="button button-primary" type="submit">
              Search
            </button>
          </form>
          <div className="hero-actions">
            <Link className="button button-primary button-large" to="/courses">
              Explore courses <span aria-hidden="true"><ArrowRight size={16} /></span>
            </Link>
            <Link className="text-link" to="/about">
              Discover our approach <span aria-hidden="true"><ArrowDown size={16} /></span>
            </Link>
          </div>
          <div className="hero-note">
            <span className="note-icon" aria-hidden="true"><Sparkles size={16} /></span>
            <span>Created for the people who care for people.</span>
          </div>
        </div>
        <div className="hero-art" aria-label="Illustration of a medical learner studying">
          <div className="art-orbit orbit-one" />
          <div className="art-orbit orbit-two" />
          <div className="art-cross" aria-hidden="true">+</div>
          <div className="art-card card-back">
            <span className="art-card-kicker">LEARN WITH PURPOSE</span>
            <span className="art-card-line" />
            <span className="art-card-line short" />
            <span className="art-card-chip">Clinical foundations</span>
          </div>
          <div className="art-person">
            <div className="person-hair" />
            <div className="person-face">
              <span className="person-eye" />
              <span className="person-eye" />
              <span className="person-smile" />
            </div>
            <div className="person-neck" />
            <div className="person-coat">
              <span className="coat-lapel" />
              <span className="coat-pocket" />
              <span className="coat-stethoscope" />
            </div>
          </div>
          <div className="art-card card-front">
            <span className="tiny-seal"><Sparkles size={14} aria-hidden="true" /></span>
            <span>
              <strong>Future-ready</strong>
              <small>Learning, with purpose</small>
            </span>
          </div>
          <div className="art-spark spark-one" aria-hidden="true"><Sparkles size={24} /></div>
          <div className="art-spark spark-two" aria-hidden="true"><Sparkles size={18} /></div>
        </div>
        <div className="hero-bottom-label">
          <span>01</span> EDUCATION FOR EVERY STAGE OF CARE
        </div>
      </section>

      {data.stats.length > 0 && (
        <section className="pub-stats" aria-label="Academy statistics">
          {data.stats.map((stat) => (
            <div className="pub-stat" key={stat.label}>
              <strong>{stat.value}</strong>
              <span>{stat.label}</span>
            </div>
          ))}
        </section>
      )}

      <section className="departments-section" id="programs">
        <SectionHeading
          eyebrow="A world of healthcare knowledge"
          title="Explore your field."
          action={
            <Link className="text-link" to="/departments">
              All departments <span aria-hidden="true"><ArrowRight size={16} /></span>
            </Link>
          }
        />
        {errors.departments ? (
          <StateSection state="error" message={errors.departments} onRetry={retry} />
        ) : loading ? (
          <StateSection state="loading" />
        ) : data.departments.length > 0 ? (
          <div className="department-list">
            {data.departments.slice(0, 6).map((department, index) => (
              <Link
                className="department-item"
                key={department.id}
                to={`/courses?departmentId=${encodeURIComponent(department.id)}`}
              >
                <span className="department-index">{String(index + 1).padStart(2, '0')}</span>
                <span>{department.name}</span>
                <span className="department-count">{department.publishedCourseCount} courses</span>
                <span className="department-arrow" aria-hidden="true"><ArrowUpRight size={18} /></span>
              </Link>
            ))}
          </div>
        ) : (
          <StateSection state="empty">
            <p>Departments from across the healthcare spectrum will appear here.</p>
          </StateSection>
        )}
        <p className="catalog-note">Departments and course counts update from the academy catalog.</p>
      </section>

      <section className="featured-section">
        <SectionHeading
          eyebrow="Learn from the academy"
          title="Featured courses."
          action={
            <Link className="text-link" to="/courses">
              View catalog <span aria-hidden="true"><ArrowRight size={16} /></span>
            </Link>
          }
        />
        {errors.featured ? (
          <StateSection state="error" message={errors.featured} onRetry={retry} />
        ) : loading ? (
          <StateSection state="loading" />
        ) : data.featured.length > 0 ? (
          <div className="course-grid home-course-grid">
            {data.featured.map((course) => (
              <CourseCard course={course} key={course.id} />
            ))}
          </div>
        ) : (
          <StateSection state="empty">
            <p>No courses have been published yet. New courses appear after academic review.</p>
          </StateSection>
        )}
      </section>

      {data.popular.length > 0 && (
        <section className="popular-section">
          <SectionHeading
            eyebrow="Most enrolled"
            title="Popular courses."
            action={
              <Link className="text-link" to="/courses?sort=popular">
                Browse all <span aria-hidden="true"><ArrowRight size={16} /></span>
              </Link>
            }
          />
          {errors.popular ? (
            <StateSection state="error" message={errors.popular} onRetry={retry} />
          ) : (
            <div className="course-grid home-course-grid">
              {data.popular.map((course) => (
                <CourseCard course={course} key={course.id} />
              ))}
            </div>
          )}
        </section>
      )}

      {data.fresh.length > 0 && (
        <section className="new-section">
          <SectionHeading
            eyebrow="Just added"
            title="New courses."
            action={
              <Link className="text-link" to="/courses">
                See what's new <span aria-hidden="true"><ArrowRight size={16} /></span>
              </Link>
            }
          />
          {errors.fresh ? (
            <StateSection state="error" message={errors.fresh} onRetry={retry} />
          ) : (
            <div className="course-grid home-course-grid">
              {data.fresh.map((course) => (
                <CourseCard course={course} key={course.id} />
              ))}
            </div>
          )}
        </section>
      )}

      {data.benefits.length > 0 && (
        <section className="pub-benefits-section">
          <SectionHeading eyebrow="Why learn with us" title="Learning, built around you." />
          <div className="pub-benefit-grid">
            {data.benefits.map((benefit) => (
              <article className="pub-benefit-card" key={benefit.title}>
                <span className="pub-benefit-icon" aria-hidden="true"><Sparkles size={22} /></span>
                <h3>{benefit.title}</h3>
                <p>{benefit.description}</p>
              </article>
            ))}
          </div>
        </section>
      )}

      {data.steps.length > 0 && (
        <section className="pub-steps-section">
          <SectionHeading eyebrow="How it works" title="From sign-up to certificate." />
          <ol className="pub-steps">
            {data.steps.map((step, index) => (
              <li className="pub-step" key={step.title}>
                <span className="pub-step-index">{String(index + 1).padStart(2, '0')}</span>
                <div>
                  <h3>{step.title}</h3>
                  <p>{step.description}</p>
                </div>
              </li>
            ))}
          </ol>
        </section>
      )}

      {data.instructors.length > 0 && (
        <section className="pub-instructors-section">
          <SectionHeading
            eyebrow="Learn from the best"
            title="Top instructors."
            action={
              <Link className="text-link" to="/instructors">
                Meet all educators <span aria-hidden="true"><ArrowRight size={16} /></span>
              </Link>
            }
          />
          {errors.instructors ? (
            <StateSection state="error" message={errors.instructors} onRetry={retry} />
          ) : (
            <div className="pub-instructor-grid">
              {data.instructors.slice(0, 4).map((instructor) => (
                <Link className="pub-instructor-card" key={instructor.slug} to={`/instructors/${encodeURIComponent(instructor.slug)}`}>
                  <span className="pub-instructor-avatar" aria-hidden="true">
                    {instructor.avatarUrl ? <img src={instructor.avatarUrl} alt="" loading="lazy" /> : initials(instructor.name)}
                  </span>
                  <h3>{instructor.name}</h3>
                  <span className="pub-instructor-headline">{instructor.headline}</span>
                  <span className="pub-instructor-dept">{instructor.department}</span>
                </Link>
              ))}
            </div>
          )}
        </section>
      )}

      {data.testimonials.length > 0 && (
        <section className="pub-testimonials-section">
          <SectionHeading eyebrow="Student stories" title="What our learners say." />
          {errors.testimonials ? (
            <StateSection state="error" message={errors.testimonials} onRetry={retry} />
          ) : (
            <div className="pub-testimonial-grid">
              {data.testimonials.slice(0, 3).map((testimonial) => (
                <figure className="pub-testimonial-card" key={testimonial.studentName}>
                  <Stars rating={testimonial.rating} />
                  <blockquote>“{testimonial.quote}”</blockquote>
                  <figcaption>
                    <strong>{testimonial.studentName}</strong>
                    <span>{testimonial.role}</span>
                  </figcaption>
                </figure>
              ))}
            </div>
          )}
        </section>
      )}

      {data.plans.length > 0 && (
        <section className="pub-plans-section">
          <SectionHeading
            eyebrow="Membership"
            title="A plan for every stage."
            action={
              <Link className="text-link" to="/membership">
                Compare plans <span aria-hidden="true"><ArrowRight size={16} /></span>
              </Link>
            }
          />
          {errors.plans ? (
            <StateSection state="error" message={errors.plans} onRetry={retry} />
          ) : (
            <div className="pub-plan-grid">
              {data.plans.map((plan) => (
                <PlanCard key={plan.slug} plan={plan} />
              ))}
            </div>
          )}
        </section>
      )}

      {data.articles.length > 0 && (
        <section className="pub-articles-section">
          <SectionHeading
            eyebrow="From the journal"
            title="Latest articles."
            action={
              <Link className="text-link" to="/blog">
                All articles <span aria-hidden="true"><ArrowRight size={16} /></span>
              </Link>
            }
          />
          {errors.articles ? (
            <StateSection state="error" message={errors.articles} onRetry={retry} />
          ) : (
            <div className="pub-article-grid">
              {data.articles.map((post) => (
                <ArticleCard key={post.slug} post={post} />
              ))}
            </div>
          )}
        </section>
      )}

      <section className="pub-newsletter-section">
        <div className="pub-newsletter-copy">
          <div className="eyebrow">Stay in the know</div>
          <h2>Learning notes, delivered.</h2>
          <p>Join the academy newsletter for new courses, clinical insights, and learning tips. No noise, just the good material.</p>
        </div>
        <NewsletterForm />
      </section>

      <section className="closing-section">
        <div>
          <div className="eyebrow">Your next chapter starts here</div>
          <h2>Make room for what’s next.</h2>
        </div>
        <Link className="button button-light button-large" to="/register">
          Create your account <span aria-hidden="true"><ArrowUpRight size={16} /></span>
        </Link>
      </section>
    </>
  );
}

function initials(name: string): string {
  return name
    .replace(/^Dr\.?\s|^Prof\.?\s|^Sister\s/i, '')
    .split(' ')
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase() ?? '')
    .join('');
}