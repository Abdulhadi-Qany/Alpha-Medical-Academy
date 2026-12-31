import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { useTranslation } from 'react-i18next';
import { PublicProfileView } from './PublicInstructorProfilePage';
import { useToastHelpers } from '../../components/ui/ToastProvider';
import {
  getInstructorProfile,
  updateInstructorProfile,
  uploadInstructorProfileImage,
  removeInstructorProfileImage,
  uploadInstructorProfileCover,
  removeInstructorProfileCover,
  getInstructorProfileCompletion,
  getInstructorProfileVerifications,
  createInstructorProfileVerification,
  submitInstructorProfileForReview,
  getInstructorProfileVisibility,
  updateInstructorProfileVisibility,
  getMyCourses,
  type PublicInstructorProfile,
  getInstructorProfileRevisions,
  restoreInstructorProfileRevision,
  type InstructorProfileRevisionSummary,
} from './instructorApi';
import type { InstructorProfile, InstructorProfileCompletion, InstructorProfileVerification } from './instructorApi';
import './InstructorProfilePage.css';

const TABS = ['overview', 'experience', 'research', 'courses', 'verification', 'visibility', 'history'] as const;
type Tab = typeof TABS[number];

function safeParseArray(value: string | null | undefined): string[] {
  if (!value) return [];
  try {
    const parsed = JSON.parse(value);
    return Array.isArray(parsed) ? parsed.map((x) => String(x)) : [];
  } catch {
    return [];
  }
}

function isJsonArray(value: string | null | undefined): boolean {
  if (!value) return true;
  try { return Array.isArray(JSON.parse(value)); } catch { return false; }
}

function parseEducation(value: string | null | undefined): EducationItem[] {
  if (!value) return [];
  try {
    const parsed = JSON.parse(value);
    if (!Array.isArray(parsed)) return [];
    return parsed.map((x: any) => ({ degree: String(x?.degree ?? ''), institution: String(x?.institution ?? ''), year: String(x?.year ?? '') }));
  } catch { return []; }
}

function parseExperience(value: string | null | undefined): ExperienceItem[] {
  if (!value) return [];
  try {
    const parsed = JSON.parse(value);
    if (!Array.isArray(parsed)) return [];
    return parsed.map((x: any) => ({ role: String(x?.role ?? ''), institution: String(x?.institution ?? ''), years: String(x?.years ?? '') }));
  } catch { return []; }
}

function parseOfficeHours(value: string | null | undefined): OfficeHourItem[] {
  if (!value) return [];
  try {
    const parsed = JSON.parse(value);
    if (!Array.isArray(parsed)) return [];
    return parsed.map((x: any) => ({ day: String(x?.day ?? ''), start: String(x?.start ?? ''), end: String(x?.end ?? ''), timezone: String(x?.timezone ?? '') }));
  } catch { return []; }
}

interface EducationItem { degree: string; institution: string; year: string; }
interface ExperienceItem { role: string; institution: string; years: string; }
interface OfficeHourItem { day: string; start: string; end: string; timezone: string; }

interface FormState {
  name: string;
  headline: string;
  bio: string;
  shortIntroduction: string;
  shortIntroductionFa: string;
  shortIntroductionPs: string;
  bioFa: string;
  bioPs: string;
  avatarUrl: string;
  department: string;
  professionalTitle: string;
  currentAcademicPosition: string;
  professionalDesignation: string;
  primarySpecialization: string;
  secondarySpecializations: string[];
  currentInstitution: string;
  countryOfPractice: string;
  yearsOfExperience: string;
  professionalMission: string;
  careerOverview: string;
  teachingPhilosophy: string;
  clinicalInterests: string[];
  academicInterests: string[];
  researchInterests: string[];
  specialties: string[];
  education: EducationItem[];
  educationRaw: string | null;
  experience: ExperienceItem[];
  experienceRaw: string | null;
  officeHours: OfficeHourItem[];
  officeHoursRaw: string | null;
  certifications: string[];
  languages: string[];
  portfolioUrl: string;
  linkedInUrl: string;
  researchGateUrl: string;
  googleScholarUrl: string;
  websiteUrl: string;
  acceptsStudents: boolean;
}

function emptyForm(): FormState {
  return {
    name: '', headline: '', bio: '', shortIntroduction: '', shortIntroductionFa: '', shortIntroductionPs: '',
    bioFa: '', bioPs: '', avatarUrl: '', department: '', professionalTitle: '', currentAcademicPosition: '',
    professionalDesignation: '', primarySpecialization: '', secondarySpecializations: [], currentInstitution: '',
    countryOfPractice: '', yearsOfExperience: '', professionalMission: '', careerOverview: '', teachingPhilosophy: '',
    clinicalInterests: [], academicInterests: [], researchInterests: [], specialties: [],   education: [],
  educationRaw: null,
  experience: [],
  experienceRaw: null,
  officeHours: [],
  officeHoursRaw: null,
  certifications: [], languages: [], portfolioUrl: '', linkedInUrl: '',
    researchGateUrl: '', googleScholarUrl: '', websiteUrl: '', acceptsStudents: true,
  };
}

function fromProfile(p: InstructorProfile): FormState {
  return {
    name: p.name || '',
    headline: p.headline || '',
    bio: p.bio || '',
    shortIntroduction: p.shortIntroduction || '',
    shortIntroductionFa: p.shortIntroductionFa || '',
    shortIntroductionPs: p.shortIntroductionPs || '',
    bioFa: p.bioFa || '',
    bioPs: p.bioPs || '',
    avatarUrl: p.avatarUrl || '',
    department: p.department || '',
    professionalTitle: p.professionalTitle || '',
    currentAcademicPosition: p.currentAcademicPosition || '',
    professionalDesignation: p.professionalDesignation || '',
    primarySpecialization: p.primarySpecialization || '',
    secondarySpecializations: safeParseArray(p.secondarySpecializationsJson),
    currentInstitution: p.currentInstitution || '',
    countryOfPractice: p.countryOfPractice || '',
    yearsOfExperience: p.yearsOfExperience != null ? String(p.yearsOfExperience) : '',
    professionalMission: p.professionalMission || '',
    careerOverview: p.careerOverview || '',
    teachingPhilosophy: p.teachingPhilosophy || '',
    clinicalInterests: safeParseArray(p.clinicalInterestsJson),
    academicInterests: safeParseArray(p.academicInterestsJson),
    researchInterests: safeParseArray(p.researchInterestsJson),
    specialties: safeParseArray(p.specialtiesJson),
    education: parseEducation(p.educationJson),
    educationRaw: isJsonArray(p.educationJson) ? null : (p.educationJson || null),
    experience: parseExperience(p.experienceJson),
    experienceRaw: isJsonArray(p.experienceJson) ? null : (p.experienceJson || null),
    certifications: safeParseArray(p.certificationsJson),
    languages: safeParseArray(p.languagesJson),
    officeHours: parseOfficeHours(p.officeHoursJson),
    officeHoursRaw: isJsonArray(p.officeHoursJson) ? null : (p.officeHoursJson || null),
    portfolioUrl: p.portfolioUrl || '',
    linkedInUrl: p.linkedInUrl || '',
    researchGateUrl: p.researchGateUrl || '',
    googleScholarUrl: p.googleScholarUrl || '',
    websiteUrl: p.websiteUrl || '',
    acceptsStudents: p.acceptsStudents,
  };
}

function formToPublicProfile(form: FormState, profile: InstructorProfile): PublicInstructorProfile {
  return {
    slug: profile.slug,
    name: form.name,
    professionalDesignation: form.professionalDesignation || null,
    headline: form.headline,
    shortIntroduction: form.shortIntroduction || null,
    bio: form.bio,
    avatarUrl: form.avatarUrl || null,
    coverImageUrl: profile.coverImageUrl || null,
    department: form.department,
    primarySpecialization: form.primarySpecialization || null,
    professionalMission: form.professionalMission || null,
    careerOverview: form.careerOverview || null,
    teachingPhilosophy: form.teachingPhilosophy || null,
    isVerified: profile.isVerified === true,
    verifiedAtUtc: null,
    specialtiesJson: JSON.stringify(form.specialties),
    educationJson: JSON.stringify(form.education),
    experienceJson: JSON.stringify(form.experience),
    languages: form.languages.map((l) => ({ name: l, proficiency: 'Native', isTeachingLanguage: false, isVerified: false })),
    publicationCount: 0,
    publications: [],
    achievements: [],
    courses: [],
  };
}

async function resizeImageFile(file: File, maxWidth: number, maxHeight: number): Promise<File> {
  return new Promise((resolve) => {
    const img = new Image();
    const url = URL.createObjectURL(file);
    img.onload = () => {
      let { width, height } = img;
      const ratio = Math.min(maxWidth / width, maxHeight / height, 1);
      width = Math.round(width * ratio);
      height = Math.round(height * ratio);
      const canvas = document.createElement('canvas');
      canvas.width = width; canvas.height = height;
      const ctx = canvas.getContext('2d');
      ctx?.drawImage(img, 0, 0, width, height);
      canvas.toBlob((blob) => {
        URL.revokeObjectURL(url);
        if (!blob) { resolve(file); return; }
        resolve(new File([blob], file.name.replace(/\.[^.]+$/, '.jpg'), { type: 'image/jpeg' }));
      }, 'image/jpeg', 0.9);
    };
    img.onerror = () => { URL.revokeObjectURL(url); resolve(file); };
    img.src = url;
  });
}

export function InstructorProfilePage() {
  const { t } = useTranslation();
  const [searchParams, setSearchParams] = useSearchParams();
  const tab = (searchParams.get('tab') as Tab) || 'overview';
  const setTab = (t: Tab) => setSearchParams({ tab: t });

  const [profile, setProfile] = useState<InstructorProfile | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [editingSection, setEditingSection] = useState<string | null>(null);
  const editing = editingSection !== null;
  const [saving, setSaving] = useState(false);
  const [form, setForm] = useState<FormState>(emptyForm());

  useEffect(() => {
    const id = window.setTimeout(() => {
      try { localStorage.setItem('instructorProfileDraft', JSON.stringify(form)); } catch { /* ignore */ }
    }, 800);
    return () => window.clearTimeout(id);
  }, [form]);
  const [completion, setCompletion] = useState<InstructorProfileCompletion | null>(null);
  const [verifications, setVerifications] = useState<InstructorProfileVerification[]>([]);
  const [visibilityJson, setVisibilityJson] = useState<string>('');
  const [courseTitleById, setCourseTitleById] = useState<Record<string, string>>({});
  const [revisions, setRevisions] = useState<InstructorProfileRevisionSummary[]>([]);
  const [draftAvailable, setDraftAvailable] = useState(false);
  const [previewOpen, setPreviewOpen] = useState(false);
  const drawerRef = useRef<HTMLDivElement | null>(null);
  const [drawerSpacerHeight, setDrawerSpacerHeight] = useState(0);
  const toast = useToastHelpers();

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const [p, c, v, vis, courses, revs] = await Promise.all([
        getInstructorProfile(),
        getInstructorProfileCompletion().catch(() => null),
        getInstructorProfileVerifications().catch(() => []),
        getInstructorProfileVisibility().catch(() => null),
        getMyCourses().catch(() => []),
        getInstructorProfileRevisions().catch(() => []),
      ]);
      setProfile(p);
      setForm(fromProfile(p));
      setCompletion(c);
      setVerifications(v);
      setVisibilityJson(vis?.publicVisibilityJson || '');
      const map: Record<string, string> = {};
      try {
        const draft = localStorage.getItem('instructorProfileDraft');
        if (draft) {
          const parsed = JSON.parse(draft);
          if (JSON.stringify(parsed) !== JSON.stringify(fromProfile(p))) setDraftAvailable(true);
        }
      } catch { /* ignore */ }
      (courses || []).forEach((c: any) => { map[String(c.id)] = String(c.title); });
      setCourseTitleById(map);
      setRevisions((revs as any) || []);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load profile');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { void load(); }, [load]);

  const missingForSubmit = useMemo(() => {
    if (!profile) return [];
    const m: string[] = [];
    if (!form.name.trim()) m.push('name');
    if (!form.headline.trim()) m.push('headline');
    if (!form.department.trim()) m.push('department');
    if (!form.bio.trim()) m.push('biography');
    return m;
  }, [form, profile]);

  const handleSave = async () => {
    if (!profile) return;
    setSaving(true);
    setError(null);
    try {
      const updated = await updateInstructorProfile({
        name: form.name,
        headline: form.headline,
        bio: form.bio,
        shortIntroduction: form.shortIntroduction,
        shortIntroductionFa: form.shortIntroductionFa,
        shortIntroductionPs: form.shortIntroductionPs,
        bioFa: form.bioFa,
        bioPs: form.bioPs,
        avatarUrl: form.avatarUrl,
        department: form.department,
        professionalTitle: form.professionalTitle,
        currentAcademicPosition: form.currentAcademicPosition,
        professionalDesignation: form.professionalDesignation,
        primarySpecialization: form.primarySpecialization,
        secondarySpecializationsJson: JSON.stringify(form.secondarySpecializations),
        currentInstitution: form.currentInstitution,
        countryOfPractice: form.countryOfPractice,
        yearsOfExperience: form.yearsOfExperience ? Number(form.yearsOfExperience) : null,
        professionalMission: form.professionalMission,
        careerOverview: form.careerOverview,
        clinicalInterestsJson: JSON.stringify(form.clinicalInterests),
        academicInterestsJson: JSON.stringify(form.academicInterests),
        researchInterestsJson: JSON.stringify(form.researchInterests),
        specialtiesJson: JSON.stringify(form.specialties),
        educationJson: form.educationRaw ?? JSON.stringify(form.education),
        experienceJson: form.experienceRaw ?? JSON.stringify(form.experience),
        certificationsJson: JSON.stringify(form.certifications),
        teachingPhilosophy: form.teachingPhilosophy,
        portfolioUrl: form.portfolioUrl,
        linkedInUrl: form.linkedInUrl,
        researchGateUrl: form.researchGateUrl,
        googleScholarUrl: form.googleScholarUrl,
        websiteUrl: form.websiteUrl,
        languagesJson: JSON.stringify(form.languages),
        officeHoursJson: form.officeHoursRaw ?? JSON.stringify(form.officeHours),
        acceptsStudents: form.acceptsStudents,
      });
      setProfile(updated);
      setForm(fromProfile(updated));
      setEditingSection(null);
      setDrawerSpacerHeight(0);
      localStorage.removeItem('instructorProfileDraft');
      setDraftAvailable(false);
      toast.success('Profile updated');
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Failed to update profile');
    } finally {
      setSaving(false);
    }
  };

  const openDrawer = (section: string) => {
    const el = document.querySelector(`[data-section="${section}"]`) as HTMLElement | null;
    setDrawerSpacerHeight(el?.offsetHeight ?? 0);
    setEditingSection(section);
  };

  const handleCancel = () => {
    if (profile) setForm(fromProfile(profile));
    setEditingSection(null);
    setDrawerSpacerHeight(0);
  };

  const handleImageUpload = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    if (file.size > 10 * 1024 * 1024) { toast.error('Image must be 10 MB or less'); return; }
    try {
      const resized = await resizeImageFile(file, 512, 512);
      const res = await uploadInstructorProfileImage(resized);
      setForm((f) => ({ ...f, avatarUrl: res.avatarUrl }));
      if (profile) setProfile({ ...profile, avatarUrl: res.avatarUrl });
      toast.success('Image uploaded');
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Upload failed');
    }
  };

  const handleCoverUpload = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    if (file.size > 15 * 1024 * 1024) { toast.error('Cover must be 15 MB or less'); return; }
    try {
      const resized = await resizeImageFile(file, 1600, 600);
      const res = await uploadInstructorProfileCover(resized);
      if (!res?.coverImageUrl) throw new Error('Upload response missing cover URL');
      if (profile) setProfile({ ...profile, coverImageUrl: res.coverImageUrl });
      toast.success('Cover uploaded');
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Upload failed');
    }
  };

  const handleSubmitForReview = async () => {
    if (missingForSubmit.length > 0) {
      toast.warning(`Missing: ${missingForSubmit.join(', ')}`);
      return;
    }
    try {
      const updated = await submitInstructorProfileForReview();
      setProfile(updated);
      toast.success('Submitted for review');
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Submit failed');
    }
  };

  const handleSaveVisibility = async () => {
    try {
      await updateInstructorProfileVisibility(visibilityJson);
      toast.success('Visibility saved');
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Save failed');
    }
  };

  const addChip = (field: keyof FormState, value: string) => {
    if (!value.trim()) return;
    setForm((f) => {
      const arr = f[field] as string[];
      if (arr.includes(value.trim())) return f;
      return { ...f, [field]: [...arr, value.trim()] };
    });
  };

  const removeChip = (field: keyof FormState, value: string) => {
    setForm((f) => ({ ...f, [field]: (f[field] as string[]).filter((x) => x !== value) }));
  };

  useEffect(() => {
    if (!editingSection) return;
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        e.preventDefault();
        if (profile) setForm(fromProfile(profile));
        setEditingSection(null);
        setDrawerSpacerHeight(0);
      }
    };
    document.addEventListener('keydown', onKeyDown);
    document.body.classList.add('profile-drawer-open');
    window.setTimeout(() => {
      const drawer = document.querySelector('.profile-drawer-open') as HTMLElement | null;
      drawer?.focus();
      if (drawer && !drawer.hasAttribute('tabindex')) drawer.setAttribute('tabindex', '-1');
    }, 0);
    return () => {
      document.removeEventListener('keydown', onKeyDown);
      document.body.classList.remove('profile-drawer-open');
    };
  }, [editingSection]);

  if (loading) return <div className="profile-page"><div className="profile-loading">{t('instructorProfile.loading', 'Loading…')}</div></div>;
  if (error && !profile) return <div className="profile-page"><div className="profile-error" role="alert">{error}</div></div>;
  if (!profile) return <div className="profile-page"><div className="profile-empty">No profile found.</div></div>;

  const suspended = profile.status === 'Suspended';



  return (
    <div className="profile-page">
      {editingSection && <div ref={drawerRef} className="profile-drawer-backdrop" tabIndex={-1} onClick={handleCancel} aria-modal="true" role="dialog" />}
      {draftAvailable && (
        <div className="profile-banner" role="status">
          <span>A saved draft is available.</span>
          <button type="button" className="button button-outline button-sm" onClick={() => { const d = localStorage.getItem('instructorProfileDraft'); if (d) { setForm(JSON.parse(d)); setDraftAvailable(false); } }}>Restore draft</button>
          <button type="button" className="button button-quiet button-sm" onClick={() => { localStorage.removeItem('instructorProfileDraft'); setDraftAvailable(false); }}>Discard</button>
        </div>
      )}
      <div className="profile-breadcrumb">Instructor / Profile</div>

      <header className="profile-hero-card">
        <div className="profile-cover" style={{ backgroundImage: profile.coverImageUrl ? `url(${profile.coverImageUrl})` : undefined }}>
          {editingSection === 'hero' && (
            <div className="profile-cover-actions">
              <label className="button button-outline button-sm">
                Upload cover
                <input type="file" accept="image/jpeg,image/png,image/webp" hidden onChange={handleCoverUpload} />
              </label>
              {profile.coverImageUrl && (
                <button className="button button-quiet button-sm" type="button" onClick={() => removeInstructorProfileCover().then(() => setProfile({ ...profile, coverImageUrl: null })).catch(() => {})}>Remove</button>
              )}
            </div>
          )}
        </div>
        <div className="profile-hero-body">
          <div className="profile-avatar-wrap">
            {form.avatarUrl ? (
              <img className="profile-avatar-img" src={form.avatarUrl} alt={profile.name} />
            ) : (
              <div className="profile-avatar" aria-hidden="true">{profile.name.slice(0, 2).toUpperCase()}</div>
            )}
            {editingSection === 'hero' && (
              <div className="profile-avatar-actions">
                <label className="button button-outline button-sm">
                  Upload image
                  <input type="file" accept="image/jpeg,image/png,image/webp" hidden onChange={handleImageUpload} />
                </label>
                {form.avatarUrl && (
                  <button className="button button-quiet button-sm" type="button" onClick={() => { removeInstructorProfileImage().then(() => { setForm((f) => ({ ...f, avatarUrl: '' })); if (profile) setProfile({ ...profile, avatarUrl: null }); }).catch(() => {}); }}>Remove</button>
                )}
              </div>
            )}
          </div>
          <div className="profile-hero-text">
            <h1>{profile.name}</h1>
            <p className="profile-professional-title">{profile.professionalTitle || profile.headline}</p>
            <p className="profile-meta">{profile.currentInstitution || profile.department} · {profile.countryOfPractice}</p>
            <div className="profile-badges">
              {profile.isVerified && <span className="badge badge-verified">Verified</span>}
              <span className="badge badge-state">{profile.publicationState}</span>
            </div>
          </div>
          <div className="profile-hero-actions">
            {editing ? (
              <>
                <button className="button button-primary" type="button" onClick={handleSave} disabled={saving}>{saving ? 'Saving…' : 'Save'}</button>
                <button className="button button-outline" type="button" onClick={handleCancel} disabled={saving}>Cancel</button>
              </>
            ) : (
              <>
                <button className="button button-primary" type="button" onClick={() => openDrawer('hero')} disabled={suspended}>Edit hero</button>
                {profile.isPublished && (
                  <a className="button button-outline" href={`/instructors/${profile.slug}`} target="_blank" rel="noreferrer">View public profile</a>
                )}
                <button className="button button-outline" type="button" onClick={() => { navigator.clipboard?.writeText(`${window.location.origin}/instructors/${profile.slug}`); toast.success('Link copied'); }}>Copy link</button>
                <button className="button button-outline" type="button" onClick={() => setPreviewOpen(true)}>Preview</button>
                <button className="button button-outline" type="button" onClick={handleSubmitForReview} disabled={suspended}>Submit for review</button>
              </>
            )}
          </div>
        </div>
        {suspended && <p className="profile-warning">This profile is suspended and cannot be edited.</p>}
        {missingForSubmit.length > 0 && !editing && (
          <p className="profile-hint">Before submitting, complete: {missingForSubmit.join(', ')}.</p>
        )}
      </header>

      <section className="profile-summary-grid">
        <div className="profile-card summary-card">
          <h3>Profile completion</h3>
          <div className="summary-value">{completion?.percentage ?? '—'}%</div>
        </div>
        <div className="profile-card summary-card">
          <h3>Assigned courses</h3>
          <div className="summary-value">{profile.courseAssignments?.length ?? 0}</div>
        </div>
        <div className="profile-card summary-card">
          <h3>Years of experience</h3>
          <div className="summary-value">{profile.yearsOfExperience ?? '—'}</div>
        </div>
        <div className="profile-card summary-card">
          <h3>Verification</h3>
          <div className="summary-value">{profile.isVerified ? 'Verified' : 'Not verified'}</div>
        </div>
      </section>

      {editingSection && (
        <div className="profile-edit-bar" role="toolbar" aria-label="Edit actions">
          <span>Editing {editingSection}</span>
          <button className="button button-primary button-sm" type="button" onClick={handleSave} disabled={saving}>{saving ? 'Saving…' : 'Save'}</button>
          <button className="button button-outline button-sm" type="button" onClick={handleCancel} disabled={saving}>Cancel</button>
        </div>
      )}

      <nav className="profile-tabs" role="tablist" aria-label="Profile sections">
        {TABS.map((t) => (
          <button key={t} role="tab" aria-selected={tab === t} className={`profile-tab ${tab === t ? 'active' : ''}`} onClick={() => setTab(t)}>{t}</button>
        ))}
      </nav>

      <div className="profile-layout">
        <main className="profile-main">
          {editingSection && <div className="profile-drawer-spacer" style={{ height: drawerSpacerHeight }} aria-hidden="true" />}
          {tab === 'overview' && (
            <>
              <section data-section='about' className={`profile-card ${editingSection === 'about' ? 'profile-drawer-open' : ''}`}>
                <h2>About <button type="button" className="button button-quiet button-sm" onClick={() => openDrawer('about')}>Edit</button></h2>
                <label className="field"><span>Short introduction</span>
                  <input value={form.shortIntroduction} onChange={(e) => setForm({ ...form, shortIntroduction: e.target.value })} disabled={editingSection !== 'about'} />
                </label>
                <label className="field"><span>Biography</span>
                  <textarea value={form.bio} onChange={(e) => setForm({ ...form, bio: e.target.value })} disabled={editingSection !== 'about'} rows={5} />
                </label>
                <label className="field"><span>Professional mission</span>
                  <textarea value={form.professionalMission} onChange={(e) => setForm({ ...form, professionalMission: e.target.value })} disabled={editingSection !== 'about'} rows={3} />
                </label>
                <label className="field"><span>Career overview</span>
                  <textarea value={form.careerOverview} onChange={(e) => setForm({ ...form, careerOverview: e.target.value })} disabled={editingSection !== 'expertise'} rows={3} />
                </label>
                <label className="field"><span>Teaching philosophy</span>
                  <textarea value={form.teachingPhilosophy} onChange={(e) => setForm({ ...form, teachingPhilosophy: e.target.value })} disabled={editingSection !== 'expertise'} rows={3} />
                </label>
              </section>
              <section data-section='expertise' className={`profile-card ${editingSection === 'expertise' ? 'profile-drawer-open' : ''}`}>
                <h2>Expertise <button type="button" className="button button-quiet button-sm" onClick={() => openDrawer('expertise')}>Edit</button></h2>
                <label className="field"><span>Primary specialization</span>
                  <input value={form.primarySpecialization} onChange={(e) => setForm({ ...form, primarySpecialization: e.target.value })} disabled={editingSection !== 'interests'} />
                </label>
                <ChipEditor label="Secondary specializations" values={form.secondarySpecializations} onAdd={(v) => addChip('secondarySpecializations', v)} onRemove={(v) => removeChip('secondarySpecializations', v)} disabled={editingSection !== 'expertise'} />
                <ChipEditor label="Specialties" values={form.specialties} onAdd={(v) => addChip('specialties', v)} onRemove={(v) => removeChip('specialties', v)} disabled={editingSection !== 'expertise'} />
              </section>
              <section data-section='interests' className={`profile-card ${editingSection === 'interests' ? 'profile-drawer-open' : ''}`}>
                <h2>Interests <button type="button" className="button button-quiet button-sm" onClick={() => openDrawer('interests')}>Edit</button></h2>
                <ChipEditor label="Clinical" values={form.clinicalInterests} onAdd={(v) => addChip('clinicalInterests', v)} onRemove={(v) => removeChip('clinicalInterests', v)} disabled={editingSection !== 'interests'} />
                <ChipEditor label="Academic" values={form.academicInterests} onAdd={(v) => addChip('academicInterests', v)} onRemove={(v) => removeChip('academicInterests', v)} disabled={editingSection !== 'interests'} />
                <ChipEditor label="Research" values={form.researchInterests} onAdd={(v) => addChip('researchInterests', v)} onRemove={(v) => removeChip('researchInterests', v)} disabled={editingSection !== 'research'} />
              </section>
            </>
          )}

          {tab === 'experience' && (
            <>
              <section data-section='professional' className={`profile-card ${editingSection === 'professional' ? 'profile-drawer-open' : ''}`}>
                <h2>Professional details <button type="button" className="button button-quiet button-sm" onClick={() => openDrawer('professional')}>Edit</button></h2>
                <div className="field-grid">
                  <label className="field"><span>Name</span><input value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} disabled={editingSection !== 'professional'} /></label>
                  <label className="field"><span>Professional title</span><input value={form.professionalTitle} onChange={(e) => setForm({ ...form, professionalTitle: e.target.value })} disabled={editingSection !== 'professional'} /></label>
                  <label className="field"><span>Department</span><input value={form.department} onChange={(e) => setForm({ ...form, department: e.target.value })} disabled={editingSection !== 'professional'} /></label>
                  <label className="field"><span>Current institution</span><input value={form.currentInstitution} onChange={(e) => setForm({ ...form, currentInstitution: e.target.value })} disabled={editingSection !== 'professional'} /></label>
                  <label className="field"><span>Country of practice</span><input value={form.countryOfPractice} onChange={(e) => setForm({ ...form, countryOfPractice: e.target.value })} disabled={editingSection !== 'professional'} /></label>
                  <label className="field"><span>Years of experience</span><input type="number" value={form.yearsOfExperience} onChange={(e) => setForm({ ...form, yearsOfExperience: e.target.value })} disabled={editingSection !== 'professional'} /></label>
                </div>
                <label className="field"><span>Dari short introduction</span><input dir="rtl" value={form.shortIntroductionFa} onChange={(e) => setForm({ ...form, shortIntroductionFa: e.target.value })} disabled={editingSection !== 'about'} /></label>
                <label className="field"><span>Pashto short introduction</span><input dir="rtl" value={form.shortIntroductionPs} onChange={(e) => setForm({ ...form, shortIntroductionPs: e.target.value })} disabled={editingSection !== 'about'} /></label>
                <label className="field"><span>Dari biography</span><textarea dir="rtl" value={form.bioFa} onChange={(e) => setForm({ ...form, bioFa: e.target.value })} disabled={editingSection !== 'about'} rows={4} /></label>
                {form.bioFa.trim() && form.bioFa.trim() !== form.bio.trim() && <p className="muted">Dari text differs from English. Review before publishing.</p>}
                <label className="field"><span>Pashto biography</span><textarea dir="rtl" value={form.bioPs} onChange={(e) => setForm({ ...form, bioPs: e.target.value })} disabled={editingSection !== 'about'} rows={4} /></label>
              </section>
              <section data-section='education' className={`profile-card ${editingSection === 'education' ? 'profile-drawer-open' : ''}`}>
                <h2>Education <button type="button" className="button button-quiet button-sm" onClick={() => openDrawer('education')}>Edit</button></h2>
                {form.educationRaw && <p className="muted">Stored value could not be parsed; it will be preserved.</p>}
                <StructuredList
                  items={form.education}
                  disabled={editingSection !== 'education' || !!form.educationRaw}
                  fields={[{ key: 'degree', label: 'Degree' }, { key: 'institution', label: 'Institution' }, { key: 'year', label: 'Year' }]}
                  onChange={(items) => setForm({ ...form, education: items as any })}
                  onAdd={() => setForm({ ...form, education: [...form.education, { degree: '', institution: '', year: '' }] })}
                  onRemove={(i) => setForm({ ...form, education: form.education.filter((_, idx) => idx !== i) })}
                />
              </section>
              <section data-section='experience' className={`profile-card ${editingSection === 'experience' ? 'profile-drawer-open' : ''}`}>
                <h2>Experience <button type="button" className="button button-quiet button-sm" onClick={() => openDrawer('experience')}>Edit</button></h2>
                {form.experienceRaw && <p className="muted">Stored value could not be parsed; it will be preserved.</p>}
                <StructuredList
                  items={form.experience}
                  disabled={editingSection !== 'experience' || !!form.experienceRaw}
                  fields={[{ key: 'role', label: 'Role' }, { key: 'institution', label: 'Institution' }, { key: 'years', label: 'Years' }]}
                  onChange={(items) => setForm({ ...form, experience: items as any })}
                  onAdd={() => setForm({ ...form, experience: [...form.experience, { role: '', institution: '', years: '' }] })}
                  onRemove={(i) => setForm({ ...form, experience: form.experience.filter((_, idx) => idx !== i) })}
                />
              </section>
              <section data-section='credentials' className={`profile-card ${editingSection === 'credentials' ? 'profile-drawer-open' : ''}`}>
                <h2>Certifications <button type="button" className="button button-quiet button-sm" onClick={() => openDrawer('credentials')}>Edit</button></h2>
                <ChipEditor label="Certifications" values={form.certifications} onAdd={(v) => addChip('certifications', v)} onRemove={(v) => removeChip('certifications', v)} disabled={editingSection !== 'credentials'} />
              </section>
              <section data-section='languages' className={`profile-card ${editingSection === 'languages' ? 'profile-drawer-open' : ''}`}>
                <h2>Languages <button type="button" className="button button-quiet button-sm" onClick={() => openDrawer('languages')}>Edit</button></h2>
                <ChipEditor label="Languages" values={form.languages} onAdd={(v) => addChip('languages', v)} onRemove={(v) => removeChip('languages', v)} disabled={editingSection !== 'languages'} />
              </section>
              <section data-section='officeHours' className={`profile-card ${editingSection === 'officeHours' ? 'profile-drawer-open' : ''}`}>
                <h2>Office hours <button type="button" className="button button-quiet button-sm" onClick={() => openDrawer('officeHours')}>Edit</button></h2>
                {form.officeHoursRaw && <p className="muted">Stored value could not be parsed; it will be preserved.</p>}
                <StructuredList
                  items={form.officeHours}
                  disabled={editingSection !== 'officeHours' || !!form.officeHoursRaw}
                  fields={[{ key: 'day', label: 'Day' }, { key: 'start', label: 'Start' }, { key: 'end', label: 'End' }, { key: 'timezone', label: 'Time zone' }]}
                  onChange={(items) => setForm({ ...form, officeHours: items as any })}
                  onAdd={() => setForm({ ...form, officeHours: [...form.officeHours, { day: '', start: '', end: '', timezone: '' }] })}
                  onRemove={(i) => setForm({ ...form, officeHours: form.officeHours.filter((_, idx) => idx !== i) })}
                />
              </section>
            </>
          )}

          {tab === 'research' && (
            <section data-section='research' className={`profile-card ${editingSection === 'research' ? 'profile-drawer-open' : ''}`}>
              <h2>Research and publications <button type="button" className="button button-quiet button-sm" onClick={() => openDrawer('research')}>Edit</button></h2>
              <p className="muted">Research interests, publications and achievements are managed through their own records.</p>
              <ChipEditor label="Research interests" values={form.researchInterests} onAdd={(v) => addChip('researchInterests', v)} onRemove={(v) => removeChip('researchInterests', v)} disabled={editingSection !== 'interests'} />
            </section>
          )}

          {tab === 'courses' && (
            <section className="profile-card">
              <h2>Assigned courses</h2>
              {profile.courseAssignments?.length ? (
                <ul className="course-list">
                  {profile.courseAssignments.map((c) => (
                    <li key={c.id}>
                      <a href={`/instructor/courses/${c.courseId}`}>{courseTitleById[c.courseId] || c.courseId}</a>
                      <span className="muted"> · {c.role}</span>
                    </li>
                  ))}
                </ul>
              ) : (
                <p className="muted">No courses assigned.</p>
              )}
            </section>
          )}

          {tab === 'verification' && (
            <section className="profile-card">
              <h2>Verification requests</h2>
              <ul className="verification-list">
                {verifications.map((v) => (
                  <li key={v.id}>
                    <strong>{v.verificationCategory}</strong>: {v.claimedValue}
                    <span className="muted"> · {v.status} · {new Date(v.submittedAtUtc).toLocaleDateString()}</span>
                    {v.notes && <div className="muted">{v.notes}</div>}
                  </li>
                ))}
              </ul>
              {editingSection === 'verification' && (
                <VerificationForm onCreated={(v) => setVerifications((prev) => [v, ...prev])} />
              )}
            </section>
          )}

          {tab === 'visibility' && (
            <>
              <section data-section='visibility' className={`profile-card ${editingSection === 'visibility' ? 'profile-drawer-open' : ''}`}>
                <h2>Visibility</h2>
                <label className="field"><span>Visibility JSON</span>
                  <textarea value={visibilityJson} onChange={(e) => setVisibilityJson(e.target.value)} rows={4} />
                </label>
                <button className="button button-primary" type="button" onClick={handleSaveVisibility}>Save visibility</button>
              </section>
              <section className="profile-card">
                <h2>Account (read-only)</h2>
                <div className="field-grid">
                  <div className="field"><span>Status</span><input value={profile.status} readOnly /></div>
                  <div className="field"><span>Published</span><input value={String(profile.isPublished)} readOnly /></div>
                  <div className="field"><span>Revenue share type</span><input value={profile.revenueShareType} readOnly /></div>
                  <div className="field"><span>Revenue share value</span><input value={String(profile.revenueShareValue)} readOnly /></div>
                  <div className="field"><span>Currency</span><input value={profile.revenueShareCurrency} readOnly /></div>
                </div>
              </section>
              <section data-section='contact' className={`profile-card ${editingSection === 'contact' ? 'profile-drawer-open' : ''}`}>
                <h2>Professional links <button type="button" className="button button-quiet button-sm" onClick={() => openDrawer('contact')}>Edit</button></h2>
                <div className="field-grid">
                  <label className="field"><span>Portfolio</span><input value={form.portfolioUrl} onChange={(e) => setForm({ ...form, portfolioUrl: e.target.value })} disabled={editingSection !== 'contact'} /></label>
                  <label className="field"><span>LinkedIn</span><input value={form.linkedInUrl} onChange={(e) => setForm({ ...form, linkedInUrl: e.target.value })} disabled={editingSection !== 'contact'} /></label>
                  <label className="field"><span>ResearchGate</span><input value={form.researchGateUrl} onChange={(e) => setForm({ ...form, researchGateUrl: e.target.value })} disabled={editingSection !== 'contact'} /></label>
                  <label className="field"><span>Google Scholar</span><input value={form.googleScholarUrl} onChange={(e) => setForm({ ...form, googleScholarUrl: e.target.value })} disabled={editingSection !== 'contact'} /></label>
                  <label className="field"><span>Website</span><input value={form.websiteUrl} onChange={(e) => setForm({ ...form, websiteUrl: e.target.value })} disabled={editingSection !== 'contact'} /></label>
                </div>
                <label className="checkbox-field"><input type="checkbox" checked={form.acceptsStudents} onChange={(e) => setForm({ ...form, acceptsStudents: e.target.checked })} disabled={editingSection !== 'contact'} /> Accepts students</label>
              </section>
            </>
          )}

          {tab === 'history' && (
            <section className="profile-card">
              <h2>Version history</h2>
              <ul className="revision-list">
                {revisions.map((r) => (
                  <li key={r.id}>
                    <strong>Revision {r.revisionNumber}</strong>
                    <span className="muted"> · {new Date(r.createdAtUtc).toLocaleString()}</span>
                    <div className="muted">{r.changeSummary}</div>
                    <button type="button" className="button button-outline button-sm" onClick={async () => {
                      try {
                        const updated = await restoreInstructorProfileRevision(r.id);
                        setProfile(updated);
                        setForm(fromProfile(updated));
                        const latest = await getInstructorProfileRevisions();
                        setRevisions(latest);
                        toast.success('Revision restored');
                      } catch (err) {
                        toast.error(err instanceof Error ? err.message : 'Restore failed');
                      }
                    }}>Restore</button>
                  </li>
                ))}
              </ul>
              {revisions.length === 0 && <p className="muted">No revisions yet.</p>}
            </section>
          )}
        </main>
        <aside className="profile-side">
          <section className="profile-card">
            <h2>Completion checklist</h2>
            {completion?.checks?.map((c) => (
              <div key={c.name} className="check-row">
                <span className={c.complete ? 'check-ok' : 'check-missing'}>{c.complete ? '✓' : '○'}</span>
                <span>{c.name}</span>
              </div>
            ))}
          </section>
          <section data-section='languages' className={`profile-card ${editingSection === 'languages' ? 'profile-drawer-open' : ''}`}>
            <h2>Languages</h2>
            <ChipEditor label="Languages" values={form.languages} onAdd={(v) => addChip('languages', v)} onRemove={(v) => removeChip('languages', v)} disabled={editingSection !== 'languages'} />
          </section>
        </aside>
      </div>

      {previewOpen && (
        <div className="profile-modal-backdrop" onClick={() => setPreviewOpen(false)}>
          <div className="profile-modal" onClick={(e) => e.stopPropagation()}>
            <button type="button" className="button button-quiet button-sm" onClick={() => setPreviewOpen(false)}>Close preview</button>
            <PublicProfileView profile={formToPublicProfile(form, profile)} />
          </div>
        </div>
      )}
      {error && <div className="profile-error" role="alert">{error}</div>}
    </div>
  );
}

function StructuredList({ items, fields, disabled, onChange, onAdd, onRemove }: { items: any[]; fields: { key: string; label: string }[]; disabled: boolean; onChange: (items: any[]) => void; onAdd: () => void; onRemove: (i: number) => void; }) {
  return (
    <div className="structured-list">
      {items.map((item, i) => (
        <div key={i} className="structured-row">
          {fields.map((f) => (
            <label key={f.key} className="field">
              <span>{f.label}</span>
              <input value={item[f.key] || ''} disabled={disabled} onChange={(e) => {
                const next = items.map((it, idx) => (idx === i ? { ...it, [f.key]: e.target.value } : it));
                onChange(next);
              }} />
            </label>
          ))}
          {!disabled && <button type="button" className="button button-quiet button-sm" onClick={() => onRemove(i)}>Remove</button>}
        </div>
      ))}
      {!disabled && <button type="button" className="button button-outline button-sm" onClick={onAdd}>Add</button>}
    </div>
  );
}

function ChipEditor({ label, values, onAdd, onRemove, disabled }: { label: string; values: string[]; onAdd: (v: string) => void; onRemove: (v: string) => void; disabled: boolean }) {
  const [input, setInput] = useState('');
  return (
    <div className="chip-editor">
      <span className="field-label">{label}</span>
      <div className="chips">
        {values.map((v) => (
          <span key={v} className="chip">
            {v}
            {!disabled && <button type="button" onClick={() => onRemove(v)} aria-label={`Remove ${v}`}>×</button>}
          </span>
        ))}
      </div>
      {!disabled && (
        <div className="chip-input-row">
          <input value={input} onChange={(e) => setInput(e.target.value)} placeholder={`Add ${label}`} onKeyDown={(e) => { if (e.key === 'Enter') { e.preventDefault(); onAdd(input); setInput(''); } }} />
          <button type="button" className="button button-outline button-sm" onClick={() => { onAdd(input); setInput(''); }}>Add</button>
        </div>
      )}
    </div>
  );
}

function VerificationForm({ onCreated }: { onCreated: (v: InstructorProfileVerification) => void }) {
  const [category, setCategory] = useState('');
  const [value, setValue] = useState('');
  const [notes, setNotes] = useState('');
  const toast = useToastHelpers();
  const submit = async (e: React.FormEvent) => {
    e.preventDefault();
    try {
      const v = await createInstructorProfileVerification({ verificationCategory: category, claimedValue: value, notes });
      onCreated(v);
      setCategory(''); setValue(''); setNotes('');
      toast.success('Verification added');
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Failed');
    }
  };
  return (
    <form className="instructor-form" onSubmit={submit}>
      <label className="field"><span>Category</span><input value={category} onChange={(e) => setCategory(e.target.value)} required /></label>
      <label className="field"><span>Claimed value</span><input value={value} onChange={(e) => setValue(e.target.value)} required /></label>
      <label className="field"><span>Notes</span><input value={notes} onChange={(e) => setNotes(e.target.value)} /></label>
      <button className="button button-primary" type="submit">Add verification</button>
    </form>
  );
}
