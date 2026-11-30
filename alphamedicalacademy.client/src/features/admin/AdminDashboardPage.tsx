import { useEffect, useState } from 'react';
import { ApiError, apiRequest } from '../../services/api';

interface AdminMetric {
  key: string;
  label: string;
  value: number;
  unit: string | null;
}

interface AdminMetrics {
  generatedAtUtc: string;
  totalUsers: AdminMetric;
  activeStudents: AdminMetric;
  totalInstructors: AdminMetric;
  pendingInstructorApprovals: AdminMetric;
  totalCourses: AdminMetric;
  publishedCourses: AdminMetric;
  pendingCourseReviews: AdminMetric;
  totalEnrollments: AdminMetric;
  courseCompletionRate: AdminMetric;
  totalRevenue: AdminMetric;
  monthlyRevenue: AdminMetric;
  pendingPayments: AdminMetric;
  upcomingExaminations: AdminMetric;
  certificatesIssued: AdminMetric;
  newRegistrations: AdminMetric;
  widgets: string[];
}

const WIDGET_LABELS: Record<string, string> = {
  overview: 'Overview',
  revenue: 'Revenue',
  academics: 'Academics',
  users: 'Users',
  pendingApprovals: 'Pending approvals'
};

const METRIC_GROUPS: { widget: string; keys: string[] }[] = [
  { widget: 'users', keys: ['totalUsers', 'activeStudents', 'totalInstructors', 'newRegistrations'] },
  { widget: 'academics', keys: ['totalCourses', 'publishedCourses', 'pendingCourseReviews', 'totalEnrollments', 'courseCompletionRate', 'upcomingExaminations', 'certificatesIssued'] },
  { widget: 'revenue', keys: ['totalRevenue', 'monthlyRevenue', 'pendingPayments'] },
  { widget: 'pendingApprovals', keys: ['pendingInstructorApprovals'] }
];

export function AdminDashboardPage() {
  const [data, setData] = useState<AdminMetrics | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [reload, setReload] = useState(0);
  const [editing, setEditing] = useState(false);
  const [widgets, setWidgets] = useState<string[]>([]);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    let active = true;
    apiRequest<AdminMetrics>('/admin/dashboard')
      .then((result) => { if (active) { setData(result); setWidgets(result.widgets); } })
      .catch((requestError: unknown) => { if (active) setError(messageFor(requestError)); });
    return () => { active = false; };
  }, [reload]);

  function toggleWidget(widget: string) {
    setWidgets((current) => current.includes(widget) ? current.filter((w) => w !== widget) : [...current, widget]);
  }

  async function saveWidgets() {
    setSaving(true);
    setError(null);
    try {
      const result = await apiRequest<{ widgets: string[] }>('/admin/dashboard/widgets', {
        method: 'PUT',
        body: JSON.stringify({ widgets })
      });
      setWidgets(result.widgets);
      setEditing(false);
    } catch (requestError) {
      setError(messageFor(requestError));
    } finally {
      setSaving(false);
    }
  }

  const visibleWidgets = editing ? Object.keys(WIDGET_LABELS) : (data?.widgets ?? Object.keys(WIDGET_LABELS));

  return (
    <section className="dashboard-page admin-dashboard-page">
      <div className="notifications-heading">
        <div><div className="eyebrow">Administration</div><h1>Admin dashboard</h1></div>
        <div className="notifications-actions">
          <button className="button button-outline" onClick={() => setEditing((v) => !v)} type="button">
            {editing ? 'Cancel' : 'Customize'}
          </button>
          <button className="button button-outline" onClick={() => setReload((v) => v + 1)} type="button">Refresh</button>
        </div>
      </div>

      {error && <p className="catalog-error" role="alert">{error}</p>}

      {editing && (
        <div className="notification-preferences">
          <h2>Dashboard widgets</h2>
          <div className="admin-widget-picker">
            {Object.entries(WIDGET_LABELS).map(([key, label]) => (
              <label className="admin-widget-option" key={key}>
                <input type="checkbox" checked={widgets.includes(key)} onChange={() => toggleWidget(key)} />
                <span>{label}</span>
              </label>
            ))}
          </div>
          <div className="notification-pref-footer">
            <button className="button button-primary" disabled={saving} onClick={() => void saveWidgets()} type="button">Save layout</button>
          </div>
        </div>
      )}

      {!data && !error && <div className="catalog-loading" role="status">Loading metrics…</div>}

      {data && (
        <div className="admin-metrics">
          {METRIC_GROUPS.filter((group) => visibleWidgets.includes(group.widget)).map((group) => {
            const metrics = group.keys
              .map((key) => (data as unknown as Record<string, AdminMetric>)[key])
              .filter((metric): metric is AdminMetric => Boolean(metric));
            if (metrics.length === 0) return null;
            return (
              <div className="admin-metric-group" key={group.widget}>
                <h2>{WIDGET_LABELS[group.widget] ?? group.widget}</h2>
                <div className="admin-metric-grid">
                  {metrics.map((metric) => (
                    <article className="admin-metric-card" key={metric.key}>
                      <span className="admin-metric-label">{metric.label}</span>
                      <strong className="admin-metric-value">{formatValue(metric)}</strong>
                    </article>
                  ))}
                </div>
              </div>
            );
          })}
          {visibleWidgets.length === 0 && <p className="catalog-loading">No widgets selected. Use Customize to add widgets.</p>}
        </div>
      )}
    </section>
  );
}

function formatValue(metric: AdminMetric): string {
  if (metric.unit === 'currency') {
    return new Intl.NumberFormat(undefined, { style: 'currency', currency: 'USD', maximumFractionDigits: 2 }).format(metric.value);
  }
  if (metric.unit === 'percent') return `${metric.value.toFixed(1)}%`;
  return new Intl.NumberFormat().format(metric.value);
}

function messageFor(error: unknown): string {
  if (error instanceof ApiError) return error.message;
  return error instanceof Error ? error.message : 'Admin metrics could not be loaded.';
}