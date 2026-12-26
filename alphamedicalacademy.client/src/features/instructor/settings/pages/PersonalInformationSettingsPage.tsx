import { useEffect, useState, type FormEvent, type ChangeEvent } from 'react';
import { Camera, Save, Loader2, AlertCircle, CheckCircle, Clock } from 'lucide-react';
import { getInstructorProfile, updateInstructorProfile, uploadInstructorProfileImage, removeInstructorProfileImage, type InstructorProfile, type InstructorProfileUpdateRequest } from '../../instructorApi';
import { apiRequest } from '../../../../services/api';
import { PageHeader } from '../../../../components/ui';
import './PersonalInformationSettings.css';

type PersonalInfoForm = {
  firstName: string;
  lastName: string;
  displayName: string;
  email: string;
  phone: string;
  country: string;
  city: string;
  preferredContact: 'email' | 'phone';
};

const initialForm: PersonalInfoForm = {
  firstName: '',
  lastName: '',
  displayName: '',
  email: '',
  phone: '',
  country: '',
  city: '',
  preferredContact: 'email',
};

const countries = [
  { code: 'US', name: 'United States' },
  { code: 'AF', name: 'Afghanistan' },
  { code: 'PK', name: 'Pakistan' },
  { code: 'IN', name: 'India' },
  { code: 'GB', name: 'United Kingdom' },
  { code: 'CA', name: 'Canada' },
  { code: 'AU', name: 'Australia' },
  { code: 'DE', name: 'Germany' },
  { code: 'FR', name: 'France' },
  { code: 'AE', name: 'United Arab Emirates' },
  { code: 'SA', name: 'Saudi Arabia' },
  { code: 'QA', name: 'Qatar' },
  { code: 'KW', name: 'Kuwait' },
  { code: 'BH', name: 'Bahrain' },
  { code: 'OM', name: 'Oman' },
  { code: 'JO', name: 'Jordan' },
  { code: 'LB', name: 'Lebanon' },
  { code: 'EG', name: 'Egypt' },
  { code: 'TR', name: 'Turkey' },
  { code: 'IR', name: 'Iran' },
  { code: 'BD', name: 'Bangladesh' },
  { code: 'CN', name: 'China' },
  { code: 'JP', name: 'Japan' },
  { code: 'KR', name: 'South Korea' },
  { code: 'SG', name: 'Singapore' },
  { code: 'MY', name: 'Malaysia' },
  { code: 'TH', name: 'Thailand' },
  { code: 'VN', name: 'Vietnam' },
  { code: 'ID', name: 'Indonesia' },
  { code: 'PH', name: 'Philippines' },
];

export function PersonalInformationSettingsPage() {
  const [profile, setProfile] = useState<InstructorProfile | null>(null);
  const [form, setForm] = useState<PersonalInfoForm>(initialForm);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [uploading, setUploading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [emailChangePending, setEmailChangePending] = useState(false);

  useEffect(() => {
    let active = true;
    getInstructorProfile()
      .then((data) => {
        if (!active) return;
        setProfile(data);
        setForm({
          firstName: data.name?.split(' ')[0] ?? '',
          lastName: data.name?.split(' ').slice(1).join(' ') ?? '',
          displayName: data.name ?? '',
          email: '', // Will be loaded from user profile
          phone: '',
          country: data.countryOfPractice ?? '',
          city: '',
          preferredContact: 'email',
        });
      })
      .catch((err) => {
        if (active) setError(err instanceof Error ? err.message : 'Failed to load profile');
      })
      .finally(() => {
        if (active) setLoading(false);
      });

    // Load user profile for email/phone
    apiRequest<{ firstName: string; lastName: string; email: string; phoneNumber: string; country: string; city: string; preferredDisplayName: string }>('/auth/profile')
      .then((userData) => {
        if (!active) return;
        setForm(prev => ({
          ...prev,
          firstName: userData.firstName,
          lastName: userData.lastName,
          displayName: userData.preferredDisplayName ?? `${userData.firstName} ${userData.lastName}`,
          email: userData.email,
          phone: userData.phoneNumber ?? '',
          country: userData.country ?? '',
          city: userData.city ?? '',
        }));
      })
      .catch(() => { /* ignore */ });

    return () => { active = false; };
  }, []);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    setSaving(true);
    setError(null);
    setSuccess(null);

    try {
      // Update instructor profile
      const profileUpdate: InstructorProfileUpdateRequest = {
        name: `${form.firstName} ${form.lastName}`.trim(),
        headline: profile?.headline ?? '',
        bio: profile?.bio ?? '',
        shortIntroduction: profile?.shortIntroduction ?? '',
        shortIntroductionFa: profile?.shortIntroductionFa ?? '',
        shortIntroductionPs: profile?.shortIntroductionPs ?? '',
        bioFa: profile?.bioFa ?? '',
        bioPs: profile?.bioPs ?? '',
        avatarUrl: profile?.avatarUrl ?? '',
        department: profile?.department ?? '',
        professionalTitle: profile?.professionalTitle ?? '',
        currentAcademicPosition: profile?.currentAcademicPosition ?? '',
        professionalDesignation: profile?.professionalDesignation ?? '',
        primarySpecialization: profile?.primarySpecialization ?? '',
        secondarySpecializationsJson: profile?.secondarySpecializationsJson ?? '',
        currentInstitution: profile?.currentInstitution ?? '',
        countryOfPractice: form.country,
        yearsOfExperience: profile?.yearsOfExperience ?? null,
        professionalMission: profile?.professionalMission ?? '',
        careerOverview: profile?.careerOverview ?? '',
        teachingPhilosophy: profile?.teachingPhilosophy ?? '',
        clinicalInterestsJson: profile?.clinicalInterestsJson ?? '',
        academicInterestsJson: profile?.academicInterestsJson ?? '',
        researchInterestsJson: profile?.researchInterestsJson ?? '',
        specialtiesJson: profile?.specialtiesJson ?? '',
        educationJson: profile?.educationJson ?? '',
        experienceJson: profile?.experienceJson ?? '',
        certificationsJson: profile?.certificationsJson ?? '',
        languagesJson: profile?.languagesJson ?? '',
        officeHoursJson: profile?.officeHoursJson ?? '',
        portfolioUrl: profile?.portfolioUrl ?? '',
        linkedInUrl: profile?.linkedInUrl ?? '',
        researchGateUrl: profile?.researchGateUrl ?? '',
        googleScholarUrl: profile?.googleScholarUrl ?? '',
        websiteUrl: profile?.websiteUrl ?? '',
        revenueShareValue: profile?.revenueShareValue ?? 0,
      };
      await updateInstructorProfile(profileUpdate);

      // Update user profile (email, phone, etc.)
      await apiRequest('/auth/profile', {
        method: 'PUT',
        body: JSON.stringify({
          firstName: form.firstName,
          lastName: form.lastName,
          preferredDisplayName: form.displayName,
          phoneNumber: form.phone,
          country: form.country,
          city: form.city,
        })
      });

      setSuccess('Personal information updated successfully');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to update personal information');
    } finally {
      setSaving(false);
    }
  }

  async function handleImageUpload(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0];
    event.target.value = '';
    if (!file) return;

    setUploading(true);
    setError(null);
    try {
      const result = await uploadInstructorProfileImage(file);
      setProfile(prev => prev ? { ...prev, avatarUrl: result.avatarUrl } : prev);
      setSuccess('Profile image updated successfully');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to upload image');
    } finally {
      setUploading(false);
    }
  }

  async function handleRemoveImage() {
    setUploading(true);
    setError(null);
    try {
      await removeInstructorProfileImage();
      setProfile(prev => prev ? { ...prev, avatarUrl: null } : prev);
      setSuccess('Profile image removed');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to remove image');
    } finally {
      setUploading(false);
    }
  }

  async function requestEmailChange() {
    if (!form.email) return;
    setSaving(true);
    setError(null);
    try {
      await apiRequest('/auth/email-change/request', {
        method: 'POST',
        body: JSON.stringify({ newEmail: form.email })
      });
      setEmailChangePending(true);
      setSuccess('Verification email sent to the new address. Please check your inbox.');
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to request email change');
    } finally {
      setSaving(false);
    }
  }

  if (loading) {
    return (
      <div className="settings-page personal-info-page">
        <PageHeader title="Personal Information" subtitle="Manage your account-level personal information" />
        <div className="settings-loading" role="status">
          <div className="spinner" />
          <p>Loading personal information…</p>
        </div>
      </div>
    );
  }

  return (
    <div className="settings-page personal-info-page">
      <PageHeader
        title="Personal Information"
        subtitle="Manage your account-level personal information"
        breadcrumbs={[
          { label: 'Instructor', href: '/instructor/dashboard' },
          { label: 'Settings', href: '/instructor/settings' },
          { label: 'Personal Information' },
        ]}
      />

      {error && <div className="alert alert-error" role="alert"><AlertCircle size={16} /> {error}</div>}
      {success && <div className="alert alert-success" role="status"><CheckCircle size={16} /> {success}</div>}

      <form className="personal-info-form" onSubmit={handleSubmit}>
        {/* Profile Photo */}
        <section className="form-section">
          <h2>Profile Photo</h2>
          <div className="photo-upload">
            <div className="photo-preview">
              {profile?.avatarUrl ? (
                <img src={profile.avatarUrl} alt="Profile preview" />
              ) : (
                <div className="photo-placeholder">
                  {(form.firstName?.[0] ?? form.lastName?.[0] ?? 'I').toUpperCase()}
                </div>
              )}
            </div>
            <div className="photo-actions">
              <label className="button button-outline">
                <Camera size={16} /> Choose Photo
                <input type="file" accept="image/*" hidden onChange={handleImageUpload} disabled={uploading} />
              </label>
              {profile?.avatarUrl && (
                <button type="button" className="button button-outline button-danger" onClick={handleRemoveImage} disabled={uploading}>
                  Remove Photo
                </button>
              )}
            </div>
            {uploading && <p className="uploading-text"><Loader2 size={16} className="spin" /> Uploading…</p>}
          </div>
        </section>

        {/* Name Fields */}
        <section className="form-section">
          <h2>Name</h2>
          <div className="form-grid">
            <Field label="First Name" required>
              <input
                type="text"
                value={form.firstName}
                onChange={(e) => setForm({ ...form, firstName: e.target.value })}
                required
                autoComplete="given-name"
              />
            </Field>
            <Field label="Last Name" required>
              <input
                type="text"
                value={form.lastName}
                onChange={(e) => setForm({ ...form, lastName: e.target.value })}
                required
                autoComplete="family-name"
              />
            </Field>
            <Field label="Display Name" wide>
              <input
                type="text"
                value={form.displayName}
                onChange={(e) => setForm({ ...form, displayName: e.target.value })}
                autoComplete="nickname"
              />
            </Field>
          </div>
        </section>

        {/* Contact Information */}
        <section className="form-section">
          <h2>Contact Information</h2>
          <div className="form-grid">
            <Field label="Email Address" required>
              <div className="email-field">
                <input
                  type="email"
                  value={form.email}
                  onChange={(e) => setForm({ ...form, email: e.target.value })}
                  required
                  autoComplete="email"
                  disabled={emailChangePending}
                />
                {emailChangePending && (
                  <span className="field-badge pending">
                    <Clock size={14} /> Verification Pending
                  </span>
                )}
                {!emailChangePending && form.email && (
                  <button type="button" className="button button-quiet button-sm" onClick={requestEmailChange}>
                    Change Email
                  </button>
                )}
              </div>
            </Field>
            <Field label="Phone Number">
              <input
                type="tel"
                value={form.phone}
                onChange={(e) => setForm({ ...form, phone: e.target.value })}
                autoComplete="tel"
                placeholder="+1 (555) 000-0000"
              />
            </Field>
            <Field label="Preferred Contact Method" wide>
              <select
                value={form.preferredContact}
                onChange={(e) => setForm({ ...form, preferredContact: e.target.value as 'email' | 'phone' })}
              >
                <option value="email">Email</option>
                <option value="phone">Phone</option>
              </select>
            </Field>
          </div>
        </section>

        {/* Location */}
        <section className="form-section">
          <h2>Location</h2>
          <div className="form-grid">
            <Field label="Country">
              <select
                value={form.country}
                onChange={(e) => setForm({ ...form, country: e.target.value })}
              >
                <option value="">Select Country</option>
                {countries.map((c) => (
                  <option key={c.code} value={c.code}>{c.name}</option>
                ))}
              </select>
            </Field>
            <Field label="City">
              <input
                type="text"
                value={form.city}
                onChange={(e) => setForm({ ...form, city: e.target.value })}
                placeholder="City"
                autoComplete="address-level2"
              />
            </Field>
          </div>
        </section>

        {/* Save Actions */}
        <footer className="form-actions">
          <button type="submit" className="button button-primary" disabled={saving}>
            {saving ? (
              <>
                <Loader2 size={16} className="spin" /> Saving…
              </>
            ) : (
              <>
                <Save size={16} /> Save Changes
              </>
            )}
          </button>
        </footer>
      </form>
    </div>
  );
}

function Field({ label, required = false, wide = false, children }: {
  label: string;
  required?: boolean;
  wide?: boolean;
  children: React.ReactNode;
}) {
  return (
    <label className={`form-field ${wide ? 'form-field-wide' : ''}`}>
      <span>{label}{required && <span className="required" aria-hidden="true">*</span>}</span>
      {children}
    </label>
  );
}