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

const VISIBILITY_FIELDS: { key: string; label: string; required?: boolean }[] = [
  { key: 'name', label: 'Full name', required: true },
  { key: 'headline', label: 'Professional headline' },
  { key: 'professionalTitle', label: 'Professional title' },
  { key: 'shortIntroduction', label: 'Short introduction' },
  { key: 'bio', label: 'Biography' },
  { key: 'avatarUrl', label: 'Profile photo' },
  { key: 'coverImageUrl', label: 'Cover image' },
  { key: 'department', label: 'Department and specialization' },
  { key: 'professionalMission', label: 'Professional mission' },
  { key: 'careerOverview', label: 'Career overview' },
  { key: 'teachingPhilosophy', label: 'Teaching philosophy' },
  { key: 'specialties', label: 'Specialties' },
  { key: 'education', label: 'Education' },
  { key: 'experience', label: 'Experience' },
  { key: 'languages', label: 'Languages' },
  { key: 'publications', label: 'Publications' },
  { key: 'achievements', label: 'Achievements' },
  { key: 'courses', label: 'Assigned courses' },
];

function parseVisibilityJson(value: string): { values: Record<string, unknown>; invalid: boolean } {
  if (!value.trim()) return { values: {}, invalid: false };
  try {
    const parsed = JSON.parse(value);
    if (parsed && typeof parsed === 'object' && !Array.isArray(parsed)) {
      return { values: parsed as Record<string, unknown>, invalid: false };
    }
  } catch {
    // Fall through to the invalid state.
  }
  return { values: {}, invalid: true };
}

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
  const drawerRef = useRef<HTMLElement | null>(null);
  const pageContentRef = useRef<HTMLDivElement | null>(null);
  const drawerTriggerRef = useRef<HTMLElement | null>(null);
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

  const visibility = useMemo(() => parseVisibilityJson(visibilityJson), [visibilityJson]);

  const toggleVisibility = (key: string, checked: boolean) => {
    // The name is always public, so keep its stored value true.
    setVisibilityJson(JSON.stringify({ ...visibility.values, [key]: checked, name: true }));
  };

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
      localStorage.removeItem('instructorProfileDraft');
      setDraftAvailable(false);
      toast.success('Profile updated');
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Failed to update profile');
    } finally {
      setSaving(false);
    }
  };

  const openDrawer = (section: string, trigger?: HTMLElement | null) => {
    drawerTriggerRef.current = trigger ?? (document.activeElement instanceof HTMLElement ? document.activeElement : null);
    setEditingSection(section);
  };

  const handleCancel = () => {
    if (profile) setForm(fromProfile(profile));
    setEditingSection(null);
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
    const nextJson = JSON.stringify({ ...visibility.values, name: true });
    setVisibilityJson(nextJson);
    try {
      await updateInstructorProfileVisibility(nextJson);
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

  const drawerOpen = editingSection !== null && editingSection !== 'hero';

  useEffect(() => {
    const content = pageContentRef.current;
    if (!content) return;
    if (drawerOpen) {
      content.setAttribute('inert', '');
      content.setAttribute('aria-hidden', 'true');
    } else {
      content.removeAttribute('inert');
      content.removeAttribute('aria-hidden');
    }
  }, [drawerOpen]);

  useEffect(() => {
    if (drawerOpen) return;
    const trigger = drawerTriggerRef.current;
    drawerTriggerRef.current = null;
    if (trigger && trigger.isConnected) trigger.focus();
  }, [drawerOpen]);

  useEffect(() => {
    if (!drawerOpen) return;
    const drawer = drawerRef.current;
    const getFocusable = () => {
      if (!drawer) return [];
      return Array.from(drawer.querySelectorAll<HTMLElement>(
        'button:not([disabled]), input:not([disabled]), textarea:not([disabled]), select:not([disabled]), a[href], [tabindex]:not([tabindex="-1"])',
      )).filter((el) => el.getClientRects().length > 0);
    };
    const onKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        e.preventDefault();
        if (profile) setForm(fromProfile(profile));
        setEditingSection(null);
        return;
      }
      if (e.key === 'Tab') {
        const items = getFocusable();
        if (items.length === 0) {
          e.preventDefault();
          drawer?.focus();
          return;
        }
        const first = items[0];
        const last = items[items.length - 1];
        const active = document.activeElement;
        const inside = drawer !== null && active instanceof HTMLElement && drawer.contains(active) && active !== drawer;
        if (e.shiftKey) {
          if (!inside || active === first) {
            e.preventDefault();
            last.focus();
          }
        } else if (!inside || active === last) {
          e.preventDefault();
          first.focus();
        }
      }
    };
    document.addEventListener('keydown', onKeyDown);
    document.body.classList.add('profile-drawer-open');
    window.setTimeout(() => {
      const items = getFocusable();
      (items[0] ?? drawer)?.focus();
    }, 0);
    return () => {
      document.removeEventListener('keydown', onKeyDown);
      document.body.classList.remove('profile-drawer-open');
    };
  }, [drawerOpen]);

  if (loading) return <div className="profile-page"><div className="profile-loading">{t('instructorProfile.loading', 'Loading…')}</div></div>;
  if (error && !profile) return <div className="profile-page"><div className="profile-error" role="alert">{error}</div></div>;
  if (!profile) return <div className="profile-page"><div className="profile-empty">No profile found.</div></div>;

  const suspended = profile.status === 'Suspended';



  const renderSectionFields = (section: string, disabled: boolean) => {
    switch (section) {
      case 'about':
        return (
          <>
            <label className="field"><span>Short introduction</span>
              <input value={form.shortIntroduction} onChange={(e) => setForm({ ...form, shortIntroduction: e.target.value })} disabled={disabled} />
            </label>
            <label className="field"><span>Biography</span>
              <textarea value={form.bio} onChange={(e) => setForm({ ...form, bio: e.target.value })} disabled={disabled} rows={5} />
            </label>
            <label className="field"><span>Professional mission</span>
              <textarea value={form.professionalMission} onChange={(e) => setForm({ ...form, professionalMission: e.target.value })} disabled={disabled} rows={3} />
            </label>
            <label className="field"><span>Dari short introduction</span><input dir="rtl" value={form.shortIntroductionFa} onChange={(e) => setForm({ ...form, shortIntroductionFa: e.target.value })} disabled={disabled} /></label>
            <label className="field"><span>Pashto short introduction</span><input dir="rtl" value={form.shortIntroductionPs} onChange={(e) => setForm({ ...form, shortIntroductionPs: e.target.value })} disabled={disabled} /></label>
            <label className="field"><span>Dari biography</span><textarea dir="rtl" value={form.bioFa} onChange={(e) => setForm({ ...form, bioFa: e.target.value })} disabled={disabled} rows={4} /></label>
            {form.bioFa.trim() && form.bioFa.trim() !== form.bio.trim() && <p className="muted">Dari text differs from English. Review before publishing.</p>}
            <label className="field"><span>Pashto biography</span><textarea dir="rtl" value={form.bioPs} onChange={(e) => setForm({ ...form, bioPs: e.target.value })} disabled={disabled} rows={4} /></label>
          </>
        );
      case 'expertise':
        return (
          <>
            <label className="field"><span>Primary specialization</span>
              <input value={form.primarySpecialization} onChange={(e) => setForm({ ...form, primarySpecialization: e.target.value })} disabled={disabled} />
            </label>
            <label className="field"><span>Career overview</span>
              <textarea value={form.careerOverview} onChange={(e) => setForm({ ...form, careerOverview: e.target.value })} disabled={disabled} rows={3} />
            </label>
            <label className="field"><span>Teaching philosophy</span>
              <textarea value={form.teachingPhilosophy} onChange={(e) => setForm({ ...form, teachingPhilosophy: e.target.value })} disabled={disabled} rows={3} />
            </label>
            <ChipEditor label="Secondary specializations" values={form.secondarySpecializations} onAdd={(v) => addChip('secondarySpecializations', v)} onRemove={(v) => removeChip('secondarySpecializations', v)} disabled={disabled} />
            <ChipEditor label="Specialties" values={form.specialties} onAdd={(v) => addChip('specialties', v)} onRemove={(v) => removeChip('specialties', v)} disabled={disabled} />
          </>
        );
      case 'interests':
        return (
          <>
            <ChipEditor label="Clinical" values={form.clinicalInterests} onAdd={(v) => addChip('clinicalInterests', v)} onRemove={(v) => removeChip('clinicalInterests', v)} disabled={disabled} />
            <ChipEditor label="Academic" values={form.academicInterests} onAdd={(v) => addChip('academicInterests', v)} onRemove={(v) => removeChip('academicInterests', v)} disabled={disabled} />
            <ChipEditor label="Research" values={form.researchInterests} onAdd={(v) => addChip('researchInterests', v)} onRemove={(v) => removeChip('researchInterests', v)} disabled={disabled} />
          </>
        );
      case 'professional':
        return (
          <>
            <div className="field-grid">
              <label className="field"><span>Name</span><input value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} disabled={disabled} /></label>
              <label className="field"><span>Professional title</span><input value={form.professionalTitle} onChange={(e) => setForm({ ...form, professionalTitle: e.target.value })} disabled={disabled} /></label>
              <label className="field"><span>Department</span><input value={form.department} onChange={(e) => setForm({ ...form, department: e.target.value })} disabled={disabled} /></label>
              <label className="field"><span>Current institution</span><input value={form.currentInstitution} onChange={(e) => setForm({ ...form, currentInstitution: e.target.value })} disabled={disabled} /></label>
              <label className="field"><span>Country of practice</span><input value={form.countryOfPractice} onChange={(e) => setForm({ ...form, countryOfPractice: e.target.value })} disabled={disabled} /></label>
              <label className="field"><span>Years of experience</span><input type="number" value={form.yearsOfExperience} onChange={(e) => setForm({ ...form, yearsOfExperience: e.target.value })} disabled={disabled} /></label>
            </div>
          </>
        );
      case 'education':
        return (
          <>
            {form.educationRaw && <p className="muted">Stored value could not be parsed; it will be preserved.</p>}
            <StructuredList
              items={form.education}
              disabled={disabled || !!form.educationRaw}
              fields={[{ key: 'degree', label: 'Degree' }, { key: 'institution', label: 'Institution' }, { key: 'year', label: 'Year' }]}
              onChange={(items) => setForm({ ...form, education: items as any })}
              onAdd={() => setForm({ ...form, education: [...form.education, { degree: '', institution: '', year: '' }] })}
              onRemove={(i) => setForm({ ...form, education: form.education.filter((_, idx) => idx !== i) })}
            />
          </>
        );
      case 'experience':
        return (
          <>
            {form.experienceRaw && <p className="muted">Stored value could not be parsed; it will be preserved.</p>}
            <StructuredList
              items={form.experience}
              disabled={disabled || !!form.experienceRaw}
              fields={[{ key: 'role', label: 'Role' }, { key: 'institution', label: 'Institution' }, { key: 'years', label: 'Years' }]}
              onChange={(items) => setForm({ ...form, experience: items as any })}
              onAdd={() => setForm({ ...form, experience: [...form.experience, { role: '', institution: '', years: '' }] })}
              onRemove={(i) => setForm({ ...form, experience: form.experience.filter((_, idx) => idx !== i) })}
            />
          </>
        );
      case 'credentials':
        return <ChipEditor label="Certifications" values={form.certifications} onAdd={(v) => addChip('certifications', v)} onRemove={(v) => removeChip('certifications', v)} disabled={disabled} />;
      case 'languages':
        return <ChipEditor label="Languages" values={form.languages} onAdd={(v) => addChip('languages', v)} onRemove={(v) => removeChip('languages', v)} disabled={disabled} />;
      case 'officeHours':
        return (
          <>
            {form.officeHoursRaw && <p className="muted">Stored value could not be parsed; it will be preserved.</p>}
            <StructuredList
              items={form.officeHours}
              disabled={disabled || !!form.officeHoursRaw}
              fields={[{ key: 'day', label: 'Day' }, { key: 'start', label: 'Start' }, { key: 'end', label: 'End' }, { key: 'timezone', label: 'Time zone' }]}
              onChange={(items) => setForm({ ...form, officeHours: items as any })}
              onAdd={() => setForm({ ...form, officeHours: [...form.officeHours, { day: '', start: '', end: '', timezone: '' }] })}
              onRemove={(i) => setForm({ ...form, officeHours: form.officeHours.filter((_, idx) => idx !== i) })}
            />
          </>
        );
      case 'research':
        return (
          <>
            <p className="muted">Research interests, publications and achievements are managed through their own records.</p>
            <ChipEditor label="Research interests" values={form.researchInterests} onAdd={(v) => addChip('researchInterests', v)} onRemove={(v) => removeChip('researchInterests', v)} disabled={disabled} />
          </>
        );
      case 'contact':
        return (
          <>
            <div className="field-grid">
              <label className="field"><span>Portfolio</span><input value={form.portfolioUrl} onChange={(e) => setForm({ ...form, portfolioUrl: e.target.value })} disabled={disabled} /></label>
              <label className="field"><span>LinkedIn</span><input value={form.linkedInUrl} onChange={(e) => setForm({ ...form, linkedInUrl: e.target.value })} disabled={disabled} /></label>
              <label className="field"><span>ResearchGate</span><input value={form.researchGateUrl} onChange={(e) => setForm({ ...form, researchGateUrl: e.target.value })} disabled={disabled} /></label>
              <label className="field"><span>Google Scholar</span><input value={form.googleScholarUrl} onChange={(e) => setForm({ ...form, googleScholarUrl: e.target.value })} disabled={disabled} /></label>
              <label className="field"><span>Website</span><input value={form.websiteUrl} onChange={(e) => setForm({ ...form, websiteUrl: e.target.value })} disabled={disabled} /></label>
            </div>
            <label className="checkbox-field"><input type="checkbox" checked={form.acceptsStudents} onChange={(e) => setForm({ ...form, acceptsStudents: e.target.checked })} disabled={disabled} /> Accepts students</label>
          </>
        );
      default:
        return null;
    }
  };

  return (
    <div className="profile-page">
      {editingSection && editingSection !== 'hero' && (
        <>
          <div className="profile-drawer-backdrop" onClick={handleCancel} aria-hidden="true" />
          <aside ref={drawerRef} className="profile-drawer" role="dialog" aria-modal="true" aria-label={`Edit ${editingSection}`} tabIndex={-1}>
            <div className="profile-drawer-header">
              <h2>Editing {editingSection}</h2>
              <button type="button" className="button button-quiet button-sm" onClick={handleCancel}>Close</button>
            </div>
            <div className="profile-drawer-body">
              {renderSectionFields(editingSection, false)}
            </div>
            <div className="profile-drawer-footer">
              <button type="button" className="button button-primary" onClick={handleSave} disabled={saving}>{saving ? 'Saving…' : 'Save'}</button>
              <button type="button" className="button button-outline" onClick={handleCancel} disabled={saving}>Cancel</button>
            </div>
          </aside>
        </>
      )}
      <div ref={pageContentRef} className="profile-page-content">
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
                <button className="button button-primary" type="button" onClick={(e) => openDrawer('hero', e.currentTarget)} disabled={suspended}>Edit hero</button>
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

      <nav className="profile-tabs" role="tablist" aria-label="Profile sections">
        {TABS.map((t) => (
          <button key={t} role="tab" aria-selected={tab === t} className={`profile-tab ${tab === t ? 'active' : ''}`} onClick={() => setTab(t)}>{t}</button>
        ))}
      </nav>

      <div className="profile-layout">
        <main className="profile-main">
          {tab === 'overview' && (
            <>
              <section className="profile-card">
                <h2>About <button type="button" className="button button-quiet button-sm" onClick={(e) => openDrawer('about', e.currentTarget)}>Edit</button></h2>
                {renderSectionFields('about', true)}
              </section>
              <section className="profile-card">
                <h2>Expertise <button type="button" className="button button-quiet button-sm" onClick={(e) => openDrawer('expertise', e.currentTarget)}>Edit</button></h2>
                {renderSectionFields('expertise', true)}
              </section>
              <section className="profile-card">
                <h2>Interests <button type="button" className="button button-quiet button-sm" onClick={(e) => openDrawer('interests', e.currentTarget)}>Edit</button></h2>
                {renderSectionFields('interests', true)}
              </section>
            </>
          )}

          {tab === 'experience' && (
            <>
              <section className="profile-card">
                <h2>Professional details <button type="button" className="button button-quiet button-sm" onClick={(e) => openDrawer('professional', e.currentTarget)}>Edit</button></h2>
                {renderSectionFields('professional', true)}
              </section>
              <section className="profile-card">
                <h2>Education <button type="button" className="button button-quiet button-sm" onClick={(e) => openDrawer('education', e.currentTarget)}>Edit</button></h2>
                {renderSectionFields('education', true)}
              </section>
              <section className="profile-card">
                <h2>Experience <button type="button" className="button button-quiet button-sm" onClick={(e) => openDrawer('experience', e.currentTarget)}>Edit</button></h2>
                {renderSectionFields('experience', true)}
              </section>
              <section className="profile-card">
                <h2>Certifications <button type="button" className="button button-quiet button-sm" onClick={(e) => openDrawer('credentials', e.currentTarget)}>Edit</button></h2>
                {renderSectionFields('credentials', true)}
              </section>
              <section className="profile-card">
                <h2>Languages <button type="button" className="button button-quiet button-sm" onClick={(e) => openDrawer('languages', e.currentTarget)}>Edit</button></h2>
                {renderSectionFields('languages', true)}
              </section>
              <section className="profile-card">
                <h2>Office hours <button type="button" className="button button-quiet button-sm" onClick={(e) => openDrawer('officeHours', e.currentTarget)}>Edit</button></h2>
                {renderSectionFields('officeHours', true)}
              </section>
            </>
          )}

          {tab === 'research' && (
            <section className="profile-card">
              <h2>Research and publications <button type="button" className="button button-quiet button-sm" onClick={(e) => openDrawer('research', e.currentTarget)}>Edit</button></h2>
              {renderSectionFields('research', true)}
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
              <section className="profile-card">
                <h2>Visibility</h2>
                <p className="muted">Choose which fields appear on your public profile.</p>
                {visibility.invalid && (
                  <p className="profile-warning" role="alert">Saved visibility data could not be read. Saving will replace it with these settings.</p>
                )}
                <div className="field-grid">
                  {VISIBILITY_FIELDS.map((field) => (
                    <label key={field.key} className="checkbox-field">
                      <input
                        type="checkbox"
                        checked={field.required || visibility.values[field.key] !== false}
                        disabled={field.required}
                        onChange={(e) => toggleVisibility(field.key, e.target.checked)}
                      />
                      <span>{field.label}{field.required ? ' (always visible)' : ''}</span>
                    </label>
                  ))}
                </div>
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
              <section className="profile-card">
                <h2>Professional links <button type="button" className="button button-quiet button-sm" onClick={(e) => openDrawer('contact', e.currentTarget)}>Edit</button></h2>
                {renderSectionFields('contact', true)}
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
          <section className="profile-card">
            <h2>Languages</h2>
            {renderSectionFields('languages', true)}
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
