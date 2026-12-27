import { useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { Users, GraduationCap, BookOpen, ClipboardList, Award, BarChart3, Building2, Shield, Settings, ArrowRight, Sparkles, Circle } from 'lucide-react';
import { useAuth } from '../auth/authContext';
import { useTranslation } from '../../i18n/LanguageContext';
import { apiRequest } from '../../services/api';
import '../dashboard/dashboard.css';

interface AdminMetric { key: string; label: string; value: number; unit: string | null; }
interface AdminMetrics {
  generatedAtUtc: string;
  totalUsers: AdminMetric; activeStudents: AdminMetric; totalInstructors: AdminMetric;
  pendingInstructorApprovals: AdminMetric; totalCourses: AdminMetric; publishedCourses: AdminMetric;
  pendingCourseReviews: AdminMetric; totalEnrollments: AdminMetric; courseCompletionRate: AdminMetric;
  totalRevenue: AdminMetric; monthlyRevenue: AdminMetric; pendingPayments: AdminMetric;
  upcomingExaminations: AdminMetric; certificatesIssued: AdminMetric; newRegistrations: AdminMetric;
}
interface CourseItem { id: string; title: string; instructor: string | null; department: string; status: string; createdAtUtc: string; }
interface CourseStats { total: number; published: number; draft: number; pendingReview: number; rejected: number; archived: number; approved: number; }
interface UserItem { id: string; email: string; firstName: string; lastName: string; roles: string[]; createdAtUtc: string; isLockedOut: boolean; }
interface DeptPerfRow { name: string; courses: number; enrollments: number; revenue: string; }
interface HealthCheck { checkName: string; category: string; isHealthy: boolean; description: string | null; checkedAtUtc: string; }
interface SystemHealth { overallHealthy: boolean; byCategory: Record<string, boolean>; checks: HealthCheck[]; }
interface FinancialData { totalRevenue: number; netRevenue: number; totalRefunds: number; pendingPayments: number; failedPaymentsCount: number; courseRevenue: number; }
interface TrendPoint { date: string; count: number; }

type RangeKey = 'today' | '7d' | '30d' | '90d' | 'month' | 'year';

function computeRange(key: RangeKey): { from: string; to: string } {
  const now = new Date();
  const to = now.toISOString();
  let from: Date;
  switch (key) {
    case 'today': { const d = new Date(now); d.setUTCHours(0, 0, 0, 0); from = d; break; }
    case '7d': from = new Date(now.getTime() - 7 * 86400000); break;
    case '30d': from = new Date(now.getTime() - 30 * 86400000); break;
    case '90d': from = new Date(now.getTime() - 90 * 86400000); break;
    case 'month': from = new Date(Date.UTC(now.getUTCFullYear(), now.getUTCMonth(), 1)); break;
    case 'year': from = new Date(Date.UTC(now.getUTCFullYear(), 0, 1)); break;
    default: from = new Date(now.getTime() - 30 * 86400000);
  }
  return { from: from.toISOString(), to };
}
function fmt(n: number | undefined | null): string { if (n == null) return '0'; return new Intl.NumberFormat().format(n); }
function money(n: number | undefined | null): string { if (n == null) return '$0'; return new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', maximumFractionDigits: 0 }).format(n); }
function fmtDate(s: string | null | undefined): string { if (!s) return '—'; try { return new Date(s).toLocaleDateString(); } catch { return s; } }

export function AdminDashboardPage() {
  const { user } = useAuth();
  const { t } = useTranslation();
  const firstName = user?.firstName ?? t('adminDashboard.common.guestName', { defaultValue: 'Administrator' });

    const [rangeKey, setRangeKey] = useState<RangeKey>('30d');
  const { from, to } = useMemo(() => computeRange(rangeKey), [rangeKey]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [retry, setRetry] = useState(0);

  const [metrics, setMetrics] = useState<AdminMetrics | null>(null);
  const [pendingCourses, setPendingCourses] = useState<CourseItem[]>([]);
  const [courseStats, setCourseStats] = useState<CourseStats | null>(null);
  const [recentUsers, setRecentUsers] = useState<UserItem[]>([]);
  const [deptPerf, setDeptPerf] = useState<DeptPerfRow[]>([]);
  const [regTrend, setRegTrend] = useState<TrendPoint[]>([]);
  const [systemHealth, setSystemHealth] = useState<SystemHealth | null>(null);
  const [notifSummary, setNotifSummary] = useState<Record<string, number>>({});
  const [financial, setFinancial] = useState<FinancialData | null>(null);
  const [financialError, setFinancialError] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    setLoading(true); setError(null);
    Promise.all([
      apiRequest<AdminMetrics>('/admin/dashboard').then((r) => { if (active) setMetrics(r); }).catch((e) => { if (active) setError(e?.message ?? 'Failed'); }),
      apiRequest<{ items: CourseItem[] }>('/course-management?status=PendingReview&page=1&pageSize=8').then((r) => { if (active) setPendingCourses(r.items ?? []); }).catch(() => {}),
      apiRequest<CourseStats>('/course-management/statistics').then((r) => { if (active) setCourseStats(r); }).catch(() => {}),
      apiRequest<{ items: UserItem[] }>('/admin/users?page=1&pageSize=8').then((r) => { if (active) setRecentUsers(r.items ?? []); }).catch(() => {}),
      apiRequest<{ rows?: string[][] }>(`/admin/analytics/user-registrations?from=${encodeURIComponent(from)}&to=${encodeURIComponent(to)}`).then((r) => {
        if (!active) return;
        setRegTrend((r?.rows ?? []).map((row) => ({ date: row[0], count: Number(row[1]) || 0 })));
      }).catch(() => {}),
      apiRequest<{ rows?: string[][] }>(`/admin/analytics/department-performance?from=${encodeURIComponent(from)}&to=${encodeURIComponent(to)}`).then((r) => {
        if (!active) return;
        setDeptPerf((r?.rows ?? []).map((row) => ({ name: row[0], courses: Number(row[1]) || 0, enrollments: Number(row[2]) || 0, revenue: row[3] || '0' })));
      }).catch(() => {}),
      apiRequest<SystemHealth>('/admin/system/health').then((r) => { if (active) setSystemHealth(r); }).catch(() => {}),
      apiRequest<{ byStatus?: Record<string, number> }>('/admin/notifications/summary').then((r) => { if (active) setNotifSummary(r?.byStatus ?? {}); }).catch(() => {}),
    ]).then(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, [retry, from, to]);

  useEffect(() => {
    let active = true;
    setFinancialError(null);
    apiRequest<FinancialData>(`/admin/financial/dashboard?from=${encodeURIComponent(from)}&to=${encodeURIComponent(to)}`)
      .then((r) => { if (active) setFinancial(r); })
      .catch((e) => { if (active) setFinancialError(e?.message ?? 'Financial data unavailable'); });
    return () => { active = false; };
  }, [from, to]);

  const needsAttention = useMemo(() => {
    const items: { key: string; title: string; detail: string; to: string; priority: 'high' | 'medium' | 'low' }[] = [];
    if ((metrics?.pendingCourseReviews?.value ?? 0) > 0) {
      items.push({ key: 'pending', title: t('adminDashboard.attention.pendingCourses', { defaultValue: 'Pending course approvals' }), detail: t('adminDashboard.attention.pendingDetail', { defaultValue: '{count} courses awaiting review', count: metrics?.pendingCourseReviews?.value ?? 0 }), to: '/admin/courses?status=PendingReview', priority: 'high' });
    }
    if ((notifSummary['Failed'] || 0) > 0) {
      items.push({ key: 'notif', title: t('adminDashboard.attention.failedNotifications', { defaultValue: 'Failed notification deliveries' }), detail: `${notifSummary['Failed']} failed`, to: '/admin/notifications', priority: 'medium' });
    }
    if (systemHealth && !systemHealth.overallHealthy) {
      items.push({ key: 'health', title: t('adminDashboard.attention.systemIssues', { defaultValue: 'System health issues' }), detail: systemHealth.checks.filter((c) => !c.isHealthy).map((c) => c.checkName).join(', '), to: '/admin/system', priority: 'high' });
    }
    pendingCourses.filter((c) => c.status === 'Rejected').slice(0, 3).forEach((c) => {
      items.push({ key: `rej-${c.id}`, title: t('adminDashboard.attention.rejectedCourse', { defaultValue: 'Rejected course needs revision' }), detail: c.title, to: `/course-management/${c.id}`, priority: 'medium' });
    });
    return items;
  }, [metrics, notifSummary, systemHealth, pendingCourses, t]);

  const quickActions = [
    { label: t('adminDashboard.quick.manageStudents', { defaultValue: 'Manage Students' }), to: '/admin/users', icon: <Users size={16} aria-hidden="true" /> },
    { label: t('adminDashboard.quick.manageInstructors', { defaultValue: 'Manage Instructors' }), to: '/admin/instructors', icon: <GraduationCap size={16} aria-hidden="true" /> },
    { label: t('adminDashboard.quick.manageCourses', { defaultValue: 'Manage Courses' }), to: '/admin/courses', icon: <BookOpen size={16} aria-hidden="true" /> },
    { label: t('adminDashboard.quick.reviewCourses', { defaultValue: 'Review Courses' }), to: '/admin/courses?status=PendingReview', icon: <ClipboardList size={16} aria-hidden="true" /> },
    { label: t('adminDashboard.quick.manageDepartments', { defaultValue: 'Manage Departments' }), to: '/admin/departments/manage', icon: <Building2 size={16} aria-hidden="true" /> },
    { label: t('adminDashboard.quick.viewEnrollments', { defaultValue: 'View Enrollments' }), to: '/admin/enrollments', icon: <GraduationCap size={16} aria-hidden="true" /> },
    { label: t('adminDashboard.quick.manageCertificates', { defaultValue: 'Manage Certificates' }), to: '/admin/certificates', icon: <Award size={16} aria-hidden="true" /> },
    { label: t('adminDashboard.quick.viewReports', { defaultValue: 'View Reports' }), to: '/admin/analytics', icon: <BarChart3 size={16} aria-hidden="true" /> },
    { label: t('adminDashboard.quick.manageAnnouncements', { defaultValue: 'Manage Announcements' }), to: '/admin/content', icon: <ClipboardList size={16} aria-hidden="true" /> },
    { label: t('adminDashboard.quick.platformSettings', { defaultValue: 'Platform Settings' }), to: '/admin/system', icon: <Settings size={16} aria-hidden="true" /> },
  ];

  if (loading && !metrics) {
    return (
      <section className="dashboard-page">
        <div className="eyebrow">{t('adminDashboard.common.adminPortal', { defaultValue: 'Super Administrator' })}</div>
        <h1>{t('adminDashboard.common.loadingDashboard', { defaultValue: 'Loading dashboard…' })}</h1>
        <div className="catalog-loading" role="status">{t('adminDashboard.common.loadingDashboard', { defaultValue: 'Loading dashboard…' })}</div>
      </section>
    );
  }
  if (error && !metrics) {
    return (
      <section className="dashboard-page">
        <div className="eyebrow">{t('adminDashboard.common.adminPortal', { defaultValue: 'Super Administrator' })}</div>
        <h1>{t('adminDashboard.hero.title', { defaultValue: 'Super Administrator Dashboard' })}</h1>
        <div className="catalog-error catalog-error-panel" role="alert">
          <strong>{t('adminDashboard.common.dashboardLoadError', { defaultValue: 'Dashboard could not be loaded.' })}</strong>
          <span>{error}</span>
          <button className="text-link" onClick={() => setRetry((c) => c + 1)} type="button">{t('adminDashboard.common.tryAgain', { defaultValue: 'Try again' })} <ArrowRight size={14} aria-hidden="true" /></button>
        </div>
      </section>
    );
  }

  return (
    <div className="student-dashboard-shell">
      <div className="student-dashboard-main">
        <section className="dashboard-hero" aria-labelledby="admin-hero-title">
          <div className="dashboard-hero-copy">
            <span className="eyebrow">{t('adminDashboard.common.adminPortal', { defaultValue: 'Super Administrator' })}</span>
            <h1 id="admin-hero-title">{t('adminDashboard.hero.greeting', { defaultValue: 'Good day, {name}!', name: firstName })}</h1>
            <p>{t('adminDashboard.hero.subtitle', { defaultValue: 'Manage your academy, monitor academic operations and oversee platform performance.' })}</p>
            <div className="dashboard-hero-meta">
              <span>{new Date().toLocaleDateString()}</span>
              <span>{metrics?.generatedAtUtc ? `${t('adminDashboard.hero.lastUpdated', { defaultValue: 'Last updated' })} ${new Date(metrics.generatedAtUtc).toLocaleTimeString()}` : ''}</span>
              {systemHealth && (
                <span style={{ color: systemHealth.overallHealthy ? 'var(--teal)' : 'var(--color-status-error)', display: 'inline-flex', alignItems: 'center', gap: 4 }}>
                  <Circle size={8} fill="currentColor" aria-hidden="true" /> {systemHealth.overallHealthy ? t('adminDashboard.hero.systemHealthy', { defaultValue: 'System healthy' }) : t('adminDashboard.hero.systemIssues', { defaultValue: 'System issues' })}
                </span>
              )}
            </div>
            <div className="dashboard-hero-actions">
              <button className="button button-primary" type="button" onClick={() => setRetry((c) => c + 1)}>{t('adminDashboard.hero.refresh', { defaultValue: 'Refresh' })}</button>
              <Link className="button button-outline" to="/admin/system">{t('adminDashboard.hero.settings', { defaultValue: 'Settings' })}</Link>
            </div>
          </div>
          <div className="dashboard-hero-art" aria-hidden="true">
            <div className="dashboard-hero-orb" />
            <div className="dashboard-hero-card">
              <strong>{fmt(metrics?.pendingCourseReviews?.value ?? 0)}</strong>
              <small>{t('adminDashboard.hero.pendingReviews', { defaultValue: 'Pending reviews' })}</small>
            </div>
          </div>
        </section>

        <section className="dashboard-kpi-grid" aria-label={t('adminDashboard.kpi.label', { defaultValue: 'Key metrics' })}>
          <Link className="dashboard-kpi-card" to="/admin/users">
            <span className="dashboard-kpi-icon"><Users size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{fmt(metrics?.activeStudents?.value)}</span>
            <span className="dashboard-kpi-label">{t('adminDashboard.kpi.students', { defaultValue: 'Total Students' })}</span>
            <span className="dashboard-kpi-supporting">{t('adminDashboard.kpi.studentsSupporting', { defaultValue: 'Registered student accounts' })}</span>
          </Link>
          <Link className="dashboard-kpi-card" to="/admin/instructors">
            <span className="dashboard-kpi-icon"><GraduationCap size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{fmt(metrics?.totalInstructors?.value)}</span>
            <span className="dashboard-kpi-label">{t('adminDashboard.kpi.instructors', { defaultValue: 'Total Instructors' })}</span>
            <span className="dashboard-kpi-supporting">{t('adminDashboard.kpi.instructorsSupporting', { defaultValue: 'Registered instructor accounts' })}</span>
          </Link>
          <Link className="dashboard-kpi-card" to="/admin/courses">
            <span className="dashboard-kpi-icon"><BookOpen size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{fmt(metrics?.totalCourses?.value)}</span>
            <span className="dashboard-kpi-label">{t('adminDashboard.kpi.courses', { defaultValue: 'Total Courses' })}</span>
            <span className="dashboard-kpi-supporting">{t('adminDashboard.kpi.coursesSupporting', { defaultValue: '{published} published', published: fmt(metrics?.publishedCourses?.value) })}</span>
          </Link>
          <Link className="dashboard-kpi-card" to="/admin/courses?status=PendingReview">
            <span className="dashboard-kpi-icon" style={{ color: 'var(--gold)' }}><ClipboardList size={18} aria-hidden="true" /></span>
            <span className="dashboard-kpi-value">{fmt(metrics?.pendingCourseReviews?.value)}</span>
            <span className="dashboard-kpi-label">{t('adminDashboard.kpi.pendingReviews', { defaultValue: 'Pending Approvals' })}</span>
            <span className="dashboard-kpi-supporting">{t('adminDashboard.kpi.pendingSupporting', { defaultValue: 'Courses awaiting review' })}</span>
          </Link>
        </section>

        <section className="quick-access-section" aria-labelledby="quick-actions-title">
          <div className="dashboard-section-head">
            <h2 id="quick-actions-title">{t('adminDashboard.quick.title', { defaultValue: 'Quick Actions' })}</h2>
          </div>
          <div className="quick-access-grid">
            {quickActions.map((action) => (
              <Link key={action.to} className="quick-access-card" to={action.to}>
                <span className="quick-access-icon">{action.icon}</span>
                <span className="quick-access-copy"><strong>{action.label}</strong></span>
              </Link>
            ))}
          </div>
        </section>

        <section className="dashboard-section" aria-labelledby="attention-title">
          <div className="dashboard-section-head">
            <h2 id="attention-title">{t('adminDashboard.attention.title', { defaultValue: 'Requires Your Attention' })}</h2>
            <span className="dashboard-section-count">{needsAttention.length}</span>
          </div>
          {needsAttention.length === 0 ? (
            <div className="alert-empty">
              <span className="alert-empty-icon"><Sparkles size={18} aria-hidden="true" /></span>
              <p>{t('adminDashboard.attention.empty', { defaultValue: 'No pending administrative tasks.' })}</p>
            </div>
          ) : (
            <ul className="learning-alert-list">
              {needsAttention.map((item) => (
                <li key={item.key} className={`learning-alert priority-${item.priority}`}>
                  <span className="learning-alert-icon">
                    {item.priority === 'high' ? <ClipboardList size={16} aria-hidden="true" /> : <BookOpen size={16} aria-hidden="true" />}
                  </span>
                  <div className="learning-alert-body">
                    <div className="learning-alert-head">
                      <strong>{item.title}</strong>
                      <span className={`learning-alert-priority priority-${item.priority}`}>{item.priority}</span>
                    </div>
                    <p>{item.detail}</p>
                    <div className="learning-alert-foot">
                      <Link className="text-link" to={item.to}>{t('adminDashboard.common.open', { defaultValue: 'Open' })} <ArrowRight size={12} aria-hidden="true" /></Link>
                    </div>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </section>

        <section className="dashboard-section" aria-labelledby="course-approval-title">
          <div className="dashboard-section-head">
            <h2 id="course-approval-title">{t('adminDashboard.courseApproval.title', { defaultValue: 'Pending Course Approvals' })}</h2>
            <Link className="dashboard-side-link" to="/admin/courses">{t('adminDashboard.common.viewAll', { defaultValue: 'View all' })} <ArrowRight size={12} aria-hidden="true" /></Link>
          </div>
          {courseStats && (
            <div className="performance-stat-grid" style={{ marginBottom: 14 }}>
              <div className="performance-stat"><strong>{courseStats.pendingReview}</strong><span>{t('adminDashboard.courseStatus.pending', { defaultValue: 'Pending' })}</span></div>
              <div className="performance-stat"><strong>{courseStats.approved}</strong><span>{t('adminDashboard.courseStatus.approved', { defaultValue: 'Approved' })}</span></div>
              <div className="performance-stat"><strong>{courseStats.published}</strong><span>{t('adminDashboard.courseStatus.published', { defaultValue: 'Published' })}</span></div>
              <div className="performance-stat"><strong>{courseStats.draft}</strong><span>{t('adminDashboard.courseStatus.draft', { defaultValue: 'Draft' })}</span></div>
              <div className="performance-stat"><strong>{courseStats.rejected}</strong><span>{t('adminDashboard.courseStatus.rejected', { defaultValue: 'Rejected' })}</span></div>
            </div>
          )}
          {pendingCourses.length === 0 ? (
            <div className="dashboard-empty-inline">
              <h3>{t('adminDashboard.courseApproval.emptyTitle', { defaultValue: 'No pending courses' })}</h3>
              <p>{t('adminDashboard.courseApproval.emptyBody', { defaultValue: 'All submitted courses have been reviewed.' })}</p>
            </div>
          ) : (
            <ul className="dashboard-simple-list">
              {pendingCourses.map((c) => (
                <li key={c.id}>
                  <div>
                    <strong>{c.title}</strong>
                    <small>{c.instructor ?? '—'} · {c.department} · {fmtDate(c.createdAtUtc)}</small>
                  </div>
                  <Link className="text-link" to={`/course-management/${c.id}`}>{t('adminDashboard.common.review', { defaultValue: 'Review' })}</Link>
                </li>
              ))}
            </ul>
          )}
        </section>



        <section className="dashboard-section" aria-labelledby="departments-title">
          <div className="dashboard-section-head">
            <h2 id="departments-title">{t('adminDashboard.departments.title', { defaultValue: 'Department Performance' })}</h2>
            <Link className="dashboard-side-link" to="/admin/departments/manage">{t('adminDashboard.common.viewAll', { defaultValue: 'View all' })} <ArrowRight size={12} aria-hidden="true" /></Link>
          </div>
          {deptPerf.length === 0 ? (
            <div className="dashboard-empty-inline"><h3>{t('adminDashboard.departments.emptyTitle', { defaultValue: 'No department data' })}</h3></div>
          ) : (
            <ul className="dashboard-simple-list">
              {deptPerf.map((d, i) => (
                <li key={i}>
                  <div>
                    <strong>{d.name}</strong>
                    <small>{fmt(d.courses)} {t('adminDashboard.departments.courses', { defaultValue: 'courses' })} · {fmt(d.enrollments)} {t('adminDashboard.departments.enrollments', { defaultValue: 'enrollments' })}</small>
                  </div>
                  <span className="dashboard-deadline-date">{d.revenue && d.revenue !== '0' ? money(Number(d.revenue)) : '—'}</span>
                </li>
              ))}
            </ul>
          )}
        </section>

        <section className="dashboard-section" aria-labelledby="growth-title">
          <div className="dashboard-section-head">
            <h2 id="growth-title">{t('adminDashboard.growth.title', { defaultValue: 'Platform Growth' })}</h2>
            <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
              {(['7d', '30d', '90d'] as RangeKey[]).map((k) => (
                <button key={k} type="button" className="calendar-nav-button" onClick={() => setRangeKey(k)} style={{ width: 'auto', padding: '2px 8px', fontSize: 10 }}>{k}</button>
              ))}
            </div>
          </div>
          {regTrend.length === 0 ? (
            <div className="dashboard-empty-inline"><h3>{t('adminDashboard.growth.emptyTitle', { defaultValue: 'No registration data' })}</h3></div>
          ) : (
            <div className="study-minutes-chart" role="img" aria-label={t('adminDashboard.growth.chartLabel', { defaultValue: 'Registrations' })}>
              {regTrend.slice(-14).map((item) => {
                const max = Math.max(...regTrend.map((e) => e.count), 1);
                const height = Math.max(2, (item.count / max) * 100);
                return (
                  <div key={item.date} className="study-minutes-column">
                    <span className="study-minutes-value">{item.count}</span>
                    <div className="study-minutes-bar-wrap"><div className="study-minutes-bar" style={{ height: `${height}%` }} /></div>
                    <span className="study-minutes-label">{new Date(item.date).toLocaleDateString(undefined, { month: 'short', day: 'numeric' })}</span>
                  </div>
                );
              })}
            </div>
          )}
        </section>

        <section className="dashboard-section" aria-labelledby="academic-title">
          <div className="dashboard-section-head">
            <h2 id="academic-title">{t('adminDashboard.academic.title', { defaultValue: 'Academic & Assessments' })}</h2>
          </div>
          <div className="assessment-summary-grid">
            <div className="assessment-summary-card">
              <span className="assessment-summary-icon"><ClipboardList size={16} aria-hidden="true" /></span>
              <strong>{fmt(metrics?.upcomingExaminations?.value)}</strong>
              <span>{t('adminDashboard.academic.upcomingExams', { defaultValue: 'Upcoming Exams' })}</span>
            </div>
            <div className="assessment-summary-card">
              <span className="assessment-summary-icon"><Award size={16} aria-hidden="true" /></span>
              <strong>{fmt(metrics?.certificatesIssued?.value)}</strong>
              <span>{t('adminDashboard.academic.certificates', { defaultValue: 'Certificates' })}</span>
            </div>
            <div className="assessment-summary-card">
              <span className="assessment-summary-icon"><BarChart3 size={16} aria-hidden="true" /></span>
              <strong>{metrics?.courseCompletionRate?.value.toFixed(1)}%</strong>
              <span>{t('adminDashboard.academic.completionRate', { defaultValue: 'Completion Rate' })}</span>
            </div>
            <div className="assessment-summary-card">
              <span className="assessment-summary-icon"><BookOpen size={16} aria-hidden="true" /></span>
              <strong>{fmt(metrics?.totalEnrollments?.value)}</strong>
              <span>{t('adminDashboard.academic.enrollments', { defaultValue: 'Enrollments' })}</span>
            </div>
          </div>
        </section>

        <section className="dashboard-section" aria-labelledby="financial-title">
          <div className="dashboard-section-head">
            <h2 id="financial-title">{t('adminDashboard.financial.title', { defaultValue: 'Financial Overview' })}</h2>
            <Link className="dashboard-side-link" to="/admin/financial/dashboard">{t('adminDashboard.common.viewAll', { defaultValue: 'View all' })} <ArrowRight size={12} aria-hidden="true" /></Link>
          </div>
          {financialError ? (
            <div className="dashboard-empty-inline"><h3>{t('adminDashboard.financial.unavailable', { defaultValue: 'Financial data unavailable' })}</h3><p>{financialError}</p></div>
          ) : financial ? (
            <div className="performance-stat-grid">
              <div className="performance-stat"><strong>{money(financial.totalRevenue)}</strong><span>{t('adminDashboard.financial.totalRevenue', { defaultValue: 'Total Revenue' })}</span></div>
              <div className="performance-stat"><strong>{money(financial.netRevenue)}</strong><span>{t('adminDashboard.financial.netRevenue', { defaultValue: 'Net Revenue' })}</span></div>
              <div className="performance-stat"><strong>{money(financial.totalRefunds)}</strong><span>{t('adminDashboard.financial.refunds', { defaultValue: 'Refunds' })}</span></div>
              <div className="performance-stat"><strong>{money(financial.pendingPayments)}</strong><span>{t('adminDashboard.financial.pending', { defaultValue: 'Pending' })}</span></div>
              <div className="performance-stat"><strong>{financial.failedPaymentsCount}</strong><span>{t('adminDashboard.financial.failed', { defaultValue: 'Failed' })}</span></div>
              <div className="performance-stat"><strong>{money(financial.courseRevenue)}</strong><span>{t('adminDashboard.financial.courseRevenue', { defaultValue: 'Course Revenue' })}</span></div>
            </div>
          ) : (
            <div className="catalog-loading" role="status">{t('adminDashboard.common.loading', { defaultValue: 'Loading…' })}</div>
          )}
        </section>

      </div>

      <aside className="student-dashboard-side" aria-label={t('adminDashboard.asideAria', { defaultValue: 'Admin shortcuts' })}>
        <section className="dashboard-side-card" aria-labelledby="profile-title">
          <h3 id="profile-title">{t('adminDashboard.profile.title', { defaultValue: 'Profile' })}</h3>
          <Link className="profile-summary-card" to="/admin/users">
            <span className="profile-summary-avatar profile-summary-avatar-empty" aria-hidden="true">{(user?.firstName?.charAt(0) ?? 'A') + (user?.lastName?.charAt(0) ?? '')}</span>
            <div className="profile-summary-main">
              <strong>{user?.firstName} {user?.lastName}</strong>
              <small>{user?.email}</small>
              <div className="profile-summary-chips">
                <span className="profile-chip is-active">{t('adminDashboard.common.adminPortal', { defaultValue: 'Super Administrator' })}</span>
              </div>
            </div>
            <span className="profile-summary-action">{t('adminDashboard.common.manage', { defaultValue: 'Manage' })} <ArrowRight size={12} aria-hidden="true" /></span>
          </Link>
        </section>

        <section className="dashboard-side-card" aria-labelledby="calendar-title">
          <h3 id="calendar-title">{t('adminDashboard.calendar.title', { defaultValue: 'Calendar' })}</h3>
          <div className="dashboard-calendar-month">{new Date().toLocaleDateString(undefined, { month: 'long', year: 'numeric' })}</div>
          <div className="mini-calendar-grid">
            {['S', 'M', 'T', 'W', 'T', 'F', 'S'].map((w, i) => (
              <span key={`${w}-${i}`} className="mini-calendar-weekday">{w}</span>
            ))}
            {Array.from({ length: new Date(new Date().getFullYear(), new Date().getMonth() + 1, 0).getDate() }, (_, i) => i + 1).map((day) => {
              const isToday = day === new Date().getDate();
              return (
                <button key={day} type="button" className={`mini-calendar-cell ${isToday ? 'is-today' : ''}`} aria-pressed={isToday}>
                  {day}
                </button>
              );
            })}
          </div>
        </section>

        <section className="dashboard-side-card" aria-labelledby="health-title">
          <h3 id="health-title">{t('adminDashboard.system.title', { defaultValue: 'System Health' })}</h3>
          {systemHealth ? (
            <>
              <div className={`alert-empty ${systemHealth.overallHealthy ? '' : 'is-danger'}`} style={{ marginBottom: 10 }}>
                <span className="alert-empty-icon" style={{ color: systemHealth.overallHealthy ? 'var(--teal)' : 'var(--color-status-error)' }}>
                  <Shield size={16} aria-hidden="true" />
                </span>
                <p>{systemHealth.overallHealthy ? t('adminDashboard.system.healthy', { defaultValue: 'All systems operational.' }) : t('adminDashboard.system.unhealthy', { defaultValue: 'Some systems need attention.' })}</p>
              </div>
              <ul className="dashboard-simple-list">
                {systemHealth.checks.slice(0, 6).map((c, i) => (
                  <li key={i}>
                    <div><strong>{c.checkName}</strong><small>{c.category}</small></div>
                    <span className={`assessment-status ${c.isHealthy ? '' : 'tone-overdue'}`}>{c.isHealthy ? t('adminDashboard.status.healthy', { defaultValue: 'Healthy' }) : t('adminDashboard.status.unhealthy', { defaultValue: 'Unhealthy' })}</span>
                  </li>
                ))}
              </ul>
              <Link className="dashboard-side-link" to="/admin/system" style={{ marginTop: 8, display: 'inline-flex' }}>{t('adminDashboard.common.viewAll', { defaultValue: 'View all' })} <ArrowRight size={12} aria-hidden="true" /></Link>
            </>
          ) : (
            <div className="catalog-loading" role="status">{t('adminDashboard.common.loading', { defaultValue: 'Loading…' })}</div>
          )}
        </section>

        <section className="dashboard-side-card" aria-labelledby="notifications-title">
          <h3 id="notifications-title">{t('adminDashboard.notifications.title', { defaultValue: 'Notifications' })}</h3>
          {Object.keys(notifSummary).length === 0 ? (
            <div className="schedule-empty"><span className="schedule-empty-icon"><Sparkles size={16} aria-hidden="true" /></span><p>{t('adminDashboard.notifications.empty', { defaultValue: 'No notifications.' })}</p></div>
          ) : (
            <ul className="dashboard-simple-list">
              {Object.entries(notifSummary).map(([status, count]) => (
                <li key={status}>
                  <div><strong>{status}</strong><small>{t('adminDashboard.notifications.deliveries', { defaultValue: 'deliveries' })}</small></div>
                  <span className="dashboard-side-count">{count}</span>
                </li>
              ))}
            </ul>
          )}
          <Link className="dashboard-side-link" to="/admin/notifications" style={{ marginTop: 8, display: 'inline-flex' }}>{t('adminDashboard.common.viewAll', { defaultValue: 'View all' })} <ArrowRight size={12} aria-hidden="true" /></Link>
        </section>

        <section className="dashboard-side-card" aria-labelledby="users-side-title">
          <h3 id="users-side-title">{t('adminDashboard.users.title', { defaultValue: 'User Overview' })}</h3>
          <div className="performance-stat-grid" style={{ marginBottom: 10 }}>
            <div className="performance-stat"><strong>{fmt(metrics?.totalUsers?.value)}</strong><span>{t('adminDashboard.users.totalUsers', { defaultValue: 'Total Users' })}</span></div>
            <div className="performance-stat"><strong>{fmt(metrics?.activeStudents?.value)}</strong><span>{t('adminDashboard.users.activeStudents', { defaultValue: 'Active Students' })}</span></div>
            <div className="performance-stat"><strong>{fmt(metrics?.totalInstructors?.value)}</strong><span>{t('adminDashboard.users.totalInstructors', { defaultValue: 'Total Instructors' })}</span></div>
            <div className="performance-stat"><strong>{fmt(metrics?.newRegistrations?.value)}</strong><span>{t('adminDashboard.users.newRegistrations', { defaultValue: 'New (30d)' })}</span></div>
          </div>
          {recentUsers.length === 0 ? (
            <div className="dashboard-empty-inline"><h3>{t('adminDashboard.users.emptyTitle', { defaultValue: 'No recent registrations' })}</h3></div>
          ) : (
            <ul className="dashboard-simple-list">
              {recentUsers.map((u) => (
                <li key={u.id}>
                  <div>
                    <strong>{u.firstName} {u.lastName}</strong>
                    <small>{u.email} · {u.roles?.join(', ')} · {fmtDate(u.createdAtUtc)}</small>
                  </div>
                  <span className={`assessment-status ${u.isLockedOut ? 'tone-overdue' : ''}`}>{u.isLockedOut ? t('adminDashboard.status.suspended', { defaultValue: 'Suspended' }) : t('adminDashboard.status.active', { defaultValue: 'Active' })}</span>
                </li>
              ))}
            </ul>
          )}
          <Link className="dashboard-side-link" to="/admin/users" style={{ marginTop: 8, display: 'inline-flex' }}>{t('adminDashboard.common.viewAll', { defaultValue: 'View all' })} <ArrowRight size={12} aria-hidden="true" /></Link>
        </section>


        <section className="dashboard-side-card" aria-labelledby="activity-side-title">
          <h3 id="activity-side-title">{t('adminDashboard.activity.title', { defaultValue: 'Recent Platform Activity' })}</h3>
          {recentUsers.length === 0 && pendingCourses.length === 0 ? (
            <div className="dashboard-empty-inline"><h3>{t('adminDashboard.activity.emptyTitle', { defaultValue: 'No recent activity' })}</h3></div>
          ) : (
            <ul className="dashboard-simple-list">
              {recentUsers.slice(0, 5).map((u) => (
                <li key={`u-${u.id}`}>
                  <div>
                    <strong>{t('adminDashboard.activity.userRegistered', { defaultValue: 'User registered' })}</strong>
                    <small>{u.firstName} {u.lastName} · {u.roles?.join(', ')} · {fmtDate(u.createdAtUtc)}</small>
                  </div>
                </li>
              ))}
              {pendingCourses.slice(0, 5).map((c) => (
                <li key={`c-${c.id}`}>
                  <div>
                    <strong>{t('adminDashboard.activity.courseSubmitted', { defaultValue: 'Course submitted for review' })}</strong>
                    <small>{c.title} · {fmtDate(c.createdAtUtc)}</small>
                  </div>
                  <Link className="text-link" to={`/course-management/${c.id}`}>{t('adminDashboard.common.open', { defaultValue: 'Open' })}</Link>
                </li>
              ))}
            </ul>
          )}
        </section>
      </aside>
    </div>
  );
}
