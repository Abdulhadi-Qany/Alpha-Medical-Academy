import { useEffect, useState, type FormEvent } from 'react';
import { useTranslation } from 'react-i18next';
import { Save, Loader2, AlertCircle, CheckCircle, Globe, Clock, ArrowRight, Check } from 'lucide-react';
import { getLocalizationPreferences, updateLocalizationPreferences, type InstructorLocalizationPreference } from '../services/settingsApi';
import { SUPPORTED_LOCALES, LOCALE_INFO, setLanguage } from '../../../../i18n';
import { getTimeZones } from '../../../../utils/timezones';
import { PageHeader } from '../../../../components/ui';
import './LanguageSettingsPage.css';

const weekStartOptions = [
  { value: 'Sunday', label: 'Sunday' },
  { value: 'Monday', label: 'Monday' },
  { value: 'Saturday', label: 'Saturday' },
];

const timeFormatOptions = [
  { value: 'Hour12', label: '12-hour (e.g., 2:30 PM)' },
  { value: 'Hour24', label: '24-hour (e.g., 14:30)' },
];

const dateFormatOptions = [
  { value: 'MM/dd/yyyy', label: 'MM/DD/YYYY (12/31/2024)' },
  { value: 'dd/MM/yyyy', label: 'DD/MM/YYYY (31/12/2024)' },
  { value: 'yyyy-MM-dd', label: 'YYYY-MM-DD (2024-12-31)' },
  { value: 'MMM d, yyyy', label: 'MMM D, YYYY (Dec 31, 2024)' },
  { value: 'd MMM yyyy', label: 'D MMM YYYY (31 Dec 2024)' },
];

const languageCodes: Record<string, string> = {
  en: 'EN',
  fa: 'FA',
  ps: 'PS',
};

const languageEnglishNames: Record<string, string> = {
  en: 'English',
  fa: 'Dari',
  ps: 'Pashto',
};

export function LanguageSettingsPage() {
  const { i18n } = useTranslation();
  const [prefs, setPrefs] = useState<InstructorLocalizationPreference | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [timeZones, setTimeZones] = useState<string[]>([]);

  useEffect(() => {
    let active = true;
    Promise.all([
      getLocalizationPreferences(),
      getTimeZones(),
    ])
      .then(([data, tz]) => {
        if (active) {
          setPrefs(data);
          setTimeZones(tz);
        }
      })
      .catch((err) => { if (active) setError(err instanceof Error ? err.message : 'Failed to load settings'); })
      .finally(() => { if (active) setLoading(false); });
    return () => { active = false; };
  }, []);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    if (!prefs) return;
    setSaving(true);
    setError(null);
    setSuccess(null);
    try {
      await updateLocalizationPreferences(prefs);
      if (prefs.preferredLanguage !== i18n.language) {
        await setLanguage(prefs.preferredLanguage as 'en' | 'fa' | 'ps');
      }
      setSuccess('Language and localization settings saved successfully');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save settings');
    } finally {
      setSaving(false);
    }
  }

  function handleLanguageChange(lang: 'en' | 'fa' | 'ps') {
    setPrefs(prev => prev ? { ...prev, preferredLanguage: lang } : null);
  }

  function handleChange<K extends keyof InstructorLocalizationPreference>(key: K, value: InstructorLocalizationPreference[K]) {
    setPrefs(prev => prev ? { ...prev, [key]: value } : null);
  }

  const currentLocale = LOCALE_INFO[i18n.language as keyof typeof LOCALE_INFO] ?? LOCALE_INFO.en;

  if (loading) {
    return (
      <div className="settings-page language-settings-page">
        <PageHeader title="Language & Localization" subtitle="Configure interface language, date/time formats, and RTL support" />
        <div className="settings-loading" role="status"><div className="spinner" /><p>Loading settings…</p></div>
      </div>
    );
  }

  if (!prefs) {
    return (
      <div className="settings-page language-settings-page">
        <PageHeader title="Language & Localization" />
        <div className="alert alert-error" role="alert"><AlertCircle size={16} /> Failed to load settings</div>
      </div>
    );
  }

  const sampleDate = new Date('2024-12-31T14:30:00');
  const sampleNumber = 1234567.89;
  const formattedDate = sampleDate.toLocaleDateString(prefs.numberFormat, {
    year: 'numeric', month: prefs.dateFormat.includes('MMM') ? 'short' : '2-digit', day: '2-digit'
  });
  const formattedTime = sampleDate.toLocaleTimeString(prefs.numberFormat, {
    hour: '2-digit', minute: '2-digit', hour12: prefs.timeFormat === 'Hour12'
  });
  const formattedNumber = sampleNumber.toLocaleString(prefs.numberFormat);

  return (
    <div className="settings-page language-settings-page">
      <PageHeader
        title="Language & Localization"
        subtitle="Configure interface language, date/time formats, and RTL support"
        breadcrumbs={[
          { label: 'Instructor', href: '/instructor/dashboard' },
          { label: 'Settings', href: '/instructor/settings' },
          { label: 'Language & Localization' },
        ]}
      />

      {error && <div className="alert alert-error" role="alert"><AlertCircle size={16} /> {error}</div>}
      {success && <div className="alert alert-success" role="status"><CheckCircle size={16} /> {success}</div>}

      <form className="language-form" onSubmit={handleSubmit}>
        <section className="form-section">
          <h2>Interface Language</h2>
          <p className="section-description">Choose the language for the instructor portal interface. RTL languages will automatically adjust layout direction.</p>
          <div className="language-options">
            {SUPPORTED_LOCALES.map((lang) => {
              const info = LOCALE_INFO[lang];
              const isCurrent = prefs.preferredLanguage === lang;
              return (
                <button
                  key={lang}
                  type="button"
                  className={`language-option ${isCurrent ? 'selected' : ''}`}
                  onClick={() => handleLanguageChange(lang)}
                >
                  <div className="language-option-flag" aria-hidden="true"><Globe size={20} /><span>{languageCodes[lang]}</span></div>
                  <div className="language-option-content">
                    <span className="language-option-name">{info.nativeName}</span>
                    <span className="language-option-english">{languageEnglishNames[lang]}</span>
                    <span className="language-option-direction">{info.dir === 'rtl' ? 'RTL' : 'LTR'}</span>
                  </div>
                  {isCurrent && <span className="language-option-check" aria-hidden="true"><Check size={18} /></span>}
                </button>
              );
            })}
          </div>
          <div className="current-language-notice">
            <Globe size={16} /> Current session language: <strong>{currentLocale.nativeName}</strong> ({currentLocale.dir === 'rtl' ? 'RTL' : 'LTR'})
          </div>
        </section>

        <section className="form-section">
          <h2>Date & Time Format</h2>
          <p className="section-description">Customize how dates and times are displayed throughout the portal</p>
          <div className="form-grid">
            <Field label="Date Format">
              <select value={prefs.dateFormat} onChange={(e) => handleChange('dateFormat', e.target.value)}>
                {dateFormatOptions.map((opt) => <option key={opt.value} value={opt.value}>{opt.label}</option>)}
              </select>
            </Field>
            <Field label="Time Format">
              <select value={prefs.timeFormat} onChange={(e) => handleChange('timeFormat', e.target.value as 'Hour12' | 'Hour24')}>
                {timeFormatOptions.map((opt) => <option key={opt.value} value={opt.value}>{opt.label}</option>)}
              </select>
            </Field>
            <Field label="Week Starts On">
              <select value={prefs.weekStartsOn} onChange={(e) => handleChange('weekStartsOn', e.target.value as 'Sunday' | 'Monday' | 'Saturday')}>
                {weekStartOptions.map((opt) => <option key={opt.value} value={opt.value}>{opt.label}</option>)}
              </select>
            </Field>
            <Field label="Use 24-hour Clock" wide>
              <label className="toggle-switch">
                <input
                  type="checkbox"
                  checked={prefs.use24HourClock}
                  onChange={(e) => handleChange('use24HourClock', e.target.checked)}
                />
                <span className="toggle-slider" />
                <span className="toggle-label">Force 24-hour format regardless of locale</span>
              </label>
            </Field>
          </div>
          <div className="format-preview">
            <h3>Preview</h3>
            <div className="preview-grid">
              <div className="preview-item">
                <span className="preview-label">Date:</span>
                <span className="preview-value">{formattedDate}</span>
              </div>
              <div className="preview-item">
                <span className="preview-label">Time:</span>
                <span className="preview-value">{formattedTime}</span>
              </div>
              <div className="preview-item">
                <span className="preview-label">Number:</span>
                <span className="preview-value">{formattedNumber}</span>
              </div>
            </div>
          </div>
        </section>

        <section className="form-section">
          <h2>Timezone</h2>
          <p className="section-description">Your timezone is used for scheduling live classes, deadlines, and calendar events</p>
          <div className="form-grid">
            <Field label="Timezone" wide>
              <select value={prefs.timeZone} onChange={(e) => handleChange('timeZone', e.target.value)}>
                {timeZones.map((tz) => <option key={tz} value={tz}>{tz}</option>)}
              </select>
            </Field>
          </div>
          <div className="timezone-hint">
            <Clock size={16} /> Detected browser timezone: <strong>{Intl.DateTimeFormat().resolvedOptions().timeZone}</strong>
          </div>
        </section>

        <section className="form-section">
          <h2>Number Format</h2>
          <p className="section-description">Choose the locale for number formatting (decimal separators, grouping, etc.)</p>
          <div className="form-grid">
            <Field label="Number Locale" wide>
              <select value={prefs.numberFormat} onChange={(e) => handleChange('numberFormat', e.target.value)}>
                <option value="en-US">English (US) - 1,234.56</option>
                <option value="en-GB">English (UK) - 1,234.56</option>
                <option value="fa-IR">Dari/Persian - ۱٬۲۳۴.۵۶</option>
                <option value="ps-AF">Pashto - ۱٬۲۳۴.۵۶</option>
                <option value="de-DE">German - 1.234,56</option>
                <option value="fr-FR">French - 1 234,56</option>
                <option value="ar-SA">Arabic - ١٬٢٣٤.٥٦</option>
              </select>
            </Field>
          </div>
        </section>

        <section className="form-section">
          <h2>Direction Preview</h2>
          <p className="section-description">See how the interface will look with the selected language direction</p>
          <div className="direction-preview">
            <div className={`preview-box ${prefs.preferredLanguage === 'fa' || prefs.preferredLanguage === 'ps' ? 'rtl' : 'ltr'}`}>
              <div className="preview-header">
                <span className="preview-logo">Alpha Medical Academy</span>
                <span className="preview-nav">
                  <span>Dashboard</span>
                  <span>Courses</span>
                  <span>Students</span>
                  <span>Settings</span>
                </span>
              </div>
              <div className="preview-content">
                <div className="preview-sidebar">
                  <span>Navigation</span>
                  <span>Menu Item 1</span>
                  <span>Menu Item 2</span>
                  <span>Menu Item 3</span>
                </div>
                <div className="preview-main">
                  <h3>Welcome to your dashboard</h3>
                  <p>This is a preview of how the interface will appear in {currentLocale.nativeName} ({prefs.preferredLanguage === 'fa' || prefs.preferredLanguage === 'ps' ? 'RTL' : 'LTR'} direction).</p>
                  <div className="preview-card">
                    <span>Course Card</span>
                    <ArrowRight size={16} aria-hidden="true" />
                  </div>
                </div>
              </div>
            </div>
            <div className="direction-info">
              <div className="info-item">
                <ArrowRight size={16} />
                <span>LTR (Left-to-Right): English</span>
              </div>
              <div className="info-item">
                <ArrowRight size={16} />
                <span>RTL (Right-to-Left): Dari, Pashto, Arabic</span>
              </div>
            </div>
          </div>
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

function Field({ label, wide = false, children }: { label: string; wide?: boolean; children: React.ReactNode }) {
  return (
    <label className={`form-field ${wide ? 'form-field-wide' : ''}`}>
      <span>{label}</span>
      {children}
    </label>
  );
}