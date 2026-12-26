import { useEffect, useState } from 'react';
import { Save, Loader2, AlertCircle, CheckCircle, Monitor, Sun, Moon, Contrast, Type, MousePointer, Minimize, Maximize2, Eye, Zap, Check } from 'lucide-react';
import { getAppearancePreferences, updateAppearancePreferences, type InstructorAppearancePreference } from '../services/settingsApi';
import { useTheme } from '../../../../theme/themeContext';
import { PageHeader } from '../../../../components/ui';
import './AppearanceSettingsPage.css';

const themeOptions: { value: 'Light' | 'Dark' | 'System'; label: string; description: string; icon: React.ReactNode }[] = [
  { value: 'Light', label: 'Light', description: 'Clean, bright interface', icon: <Sun size={20} /> },
  { value: 'Dark', label: 'Dark', description: 'Easy on the eyes in low light', icon: <Moon size={20} /> },
  { value: 'System', label: 'System Default', description: 'Match your OS preference', icon: <Monitor size={20} /> },
];

const densityOptions = [
  { value: 'Comfortable', label: 'Comfortable', description: 'Spacious layout with generous padding', icon: <Maximize2 size={20} /> },
  { value: 'Compact', label: 'Compact', description: 'Dense layout for maximum information density', icon: <Minimize size={20} /> },
];

const accessibilityOptions: { key: keyof InstructorAppearancePreference; label: string; description: string; icon: React.ReactNode }[] = [
  { key: 'reducedMotion', label: 'Reduced Motion', description: 'Minimize animations and transitions', icon: <Zap size={18} /> },
  { key: 'highContrast', label: 'High Contrast', description: 'Increase color contrast for better visibility', icon: <Contrast size={18} /> },
  { key: 'largerText', label: 'Larger Text', description: 'Increase base font size across the interface', icon: <Type size={18} /> },
  { key: 'enhancedFocusIndicators', label: 'Enhanced Focus', description: 'More visible focus outlines for keyboard navigation', icon: <MousePointer size={18} /> },
  { key: 'clearerLabels', label: 'Clearer Labels', description: 'Show additional text labels on icon-only buttons', icon: <Eye size={18} /> },
];

export function AppearanceSettingsPage() {
  const { setMode } = useTheme();
  const [prefs, setPrefs] = useState<InstructorAppearancePreference | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    getAppearancePreferences()
      .then((data) => { if (active) { setPrefs(data); } })
      .catch((err) => { if (active) setError(err instanceof Error ? err.message : 'Failed to load preferences'); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  async function handleSubmit(event: React.FormEvent) {
    event.preventDefault();
    if (!prefs) return;
    setSaving(true);
    setError(null);
    setSuccess(null);
    try {
      await updateAppearancePreferences(prefs);
      if (prefs.theme !== 'System') {
        setMode(prefs.theme.toLowerCase() as 'light' | 'dark');
      } else {
        const prefersDark = window.matchMedia('(prefers-color-scheme: dark)').matches;
        setMode(prefersDark ? 'dark' : 'light');
      }
      setSuccess('Appearance settings saved successfully');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save settings');
    } finally {
      setSaving(false);
    }
  }

  function handleThemeChange(theme: 'Light' | 'Dark' | 'System') {
    setPrefs(prev => prev ? { ...prev, theme } : null);
  }

  function handleDensityChange(density: 'Comfortable' | 'Compact') {
    setPrefs(prev => prev ? { ...prev, density } : null);
  }

  function handleAccessibilityChange(key: keyof InstructorAppearancePreference, value: boolean) {
    setPrefs(prev => prev ? { ...prev, [key]: value } : null);
  }

  if (loading) {
    return (
      <div className="settings-page appearance-settings-page">
        <PageHeader title="Appearance & Accessibility" subtitle="Customize theme, density, motion, contrast, and focus settings" />
        <div className="settings-loading" role="status"><div className="spinner" /><p>Loading settings…</p></div>
      </div>
    );
  }

  if (!prefs) {
    return (
      <div className="settings-page appearance-settings-page">
        <PageHeader title="Appearance & Accessibility" />
        <div className="alert alert-error" role="alert"><AlertCircle size={16} /> Failed to load settings</div>
      </div>
    );
  }

  return (
    <div className="settings-page appearance-settings-page">
      <PageHeader
        title="Appearance & Accessibility"
        subtitle="Customize theme, density, motion, contrast, and focus settings"
        breadcrumbs={[
          { label: 'Instructor', href: '/instructor/dashboard' },
          { label: 'Settings', href: '/instructor/settings' },
          { label: 'Appearance & Accessibility' },
        ]}
      />

      {error && <div className="alert alert-error" role="alert"><AlertCircle size={16} /> {error}</div>}
      {success && <div className="alert alert-success" role="status"><CheckCircle size={16} /> {success}</div>}

      <form className="appearance-form" onSubmit={handleSubmit}>
        <section className="form-section">
          <h2>Theme</h2>
          <p className="section-description">Choose your preferred color scheme</p>
          <div className="theme-options">
            {themeOptions.map((opt) => (
              <button
                key={opt.value}
                type="button"
                className={`theme-option ${prefs.theme === opt.value ? 'selected' : ''}`}
                onClick={() => handleThemeChange(opt.value)}
              >
                <span className="theme-option-icon">{opt.icon}</span>
                <div className="theme-option-content">
                  <span className="theme-option-label">{opt.label}</span>
                  <span className="theme-option-description">{opt.description}</span>
                </div>
                {prefs.theme === opt.value && <span className="theme-option-check" aria-hidden="true"><Check size={18} /></span>}
              </button>
            ))}
          </div>
        </section>

        <section className="form-section">
          <h2>Interface Density</h2>
          <p className="section-description">Control the visual density of tables, lists, and forms</p>
          <div className="density-options">
            {densityOptions.map((opt) => (
              <button
                key={opt.value}
                type="button"
                className={`density-option ${prefs.density === opt.value ? 'selected' : ''}`}
                onClick={() => handleDensityChange(opt.value as 'Comfortable' | 'Compact')}
              >
                <span className="density-option-icon">{opt.icon}</span>
                <div className="density-option-content">
                  <span className="density-option-label">{opt.label}</span>
                  <span className="density-option-description">{opt.description}</span>
                </div>
                {prefs.density === opt.value && <span className="density-option-check" aria-hidden="true"><Check size={18} /></span>}
              </button>
            ))}
          </div>
          <div className="density-preview">
            <span className="preview-label">Preview:</span>
            <div className={`preview-table ${prefs.density === 'Compact' ? 'compact' : ''}`}>
              <div className="preview-row header"><span>Course</span><span>Students</span><span>Status</span><span>Actions</span></div>
              <div className="preview-row"><span>Medical Anatomy</span><span>127</span><span>Published</span><span>Edit</span></div>
              <div className="preview-row"><span>Clinical Pharmacology</span><span>89</span><span>Draft</span><span>Edit</span></div>
              <div className="preview-row"><span>Patient Care Ethics</span><span>203</span><span>Published</span><span>Edit</span></div>
            </div>
          </div>
        </section>

        <section className="form-section">
          <h2>Accessibility</h2>
          <p className="section-description">Adjust the interface to better suit your needs</p>
          <div className="accessibility-grid">
            {accessibilityOptions.map((opt) => (
              <label key={opt.key} className="accessibility-option">
                <div className="accessibility-option-icon">{opt.icon}</div>
                <div className="accessibility-option-content">
                  <span className="accessibility-option-label">{opt.label}</span>
                  <span className="accessibility-option-description">{opt.description}</span>
                </div>
                <input
                  type="checkbox"
                  checked={Boolean(prefs[opt.key])}
                  onChange={(e) => handleAccessibilityChange(opt.key, e.target.checked)}
                />
                <span className="accessibility-toggle" />
              </label>
            ))}
          </div>
        </section>

        <section className="form-section">
          <h2>System Preference Detection</h2>
          <p className="section-description">Your system is currently set to <strong>{window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light'}</strong> mode. When "System Default" is selected, the theme will automatically follow this setting.</p>
        </section>

        <footer className="form-actions">
          <button type="submit" className="button button-primary" disabled={saving}>
            {saving ? <> <Loader2 size={16} className="spin" /> Saving… </> : <> <Save size={16} /> Save Changes </>}
          </button>
        </footer>
      </form>
    </div>
  );
}