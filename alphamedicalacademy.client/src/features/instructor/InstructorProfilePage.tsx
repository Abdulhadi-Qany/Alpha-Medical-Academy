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
  getInstructorProfileAnalytics,
  addInstructorPublication,
  updateInstructorPublication,
  deleteInstructorPublication,
  addInstructorTeachingExperience,
  updateInstructorTeachingExperience,
  deleteInstructorTeachingExperience,
  type InstructorProfileRevisionSummary,
  type InstructorProfileAnalytics,
} from './instructorApi';
import type { InstructorProfile, InstructorProfileCompletion, InstructorProfileVerification, InstructorPublication, InstructorTeachingExperience } from './instructorApi';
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
  { key: 'teachingExperience', label: 'Teaching experience' },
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

const REQUIRED_PROFILE_FIELDS: { key: string; label: string; section: string; tab: Tab; card: string }[] = [
  { key: 'name', label: 'Full name', section: 'professional', tab: 'experience', card: 'Professional details' },
  { key: 'headline', label: 'Professional headline', section: 'professional', tab: 'experience', card: 'Professional details' },
  { key: 'department', label: 'Department', section: 'professional', tab: 'experience', card: 'Professional details' },
  { key: 'biography', label: 'Biography', section: 'about', tab: 'overview', card: 'About' },
];

function applyVisibilityToPublicProfile(profile: PublicInstructorProfile, values: Record<string, unknown>): PublicInstructorProfile {
  const hidden = (key: string) => values[key] === false;
  const departmentHidden = hidden('department');
  return {
    ...profile,
    // The name is always public.
    headline: hidden('headline') ? '' : profile.headline,
    professionalDesignation: (hidden('professionalDesignation') || hidden('professionalTitle')) ? null : profile.professionalDesignation,
    shortIntroduction: hidden('shortIntroduction') ? null : profile.shortIntroduction,
    bio: hidden('bio') ? '' : profile.bio,
    avatarUrl: hidden('avatarUrl') ? null : profile.avatarUrl,
    coverImageUrl: hidden('coverImageUrl') ? null : profile.coverImageUrl,
    department: departmentHidden ? '' : profile.department,
    primarySpecialization: (departmentHidden || hidden('primarySpecialization')) ? null : profile.primarySpecialization,
    professionalMission: hidden('professionalMission') ? null : profile.professionalMission,
    careerOverview: hidden('careerOverview') ? null : profile.careerOverview,
    teachingPhilosophy: hidden('teachingPhilosophy') ? null : profile.teachingPhilosophy,
    specialtiesJson: hidden('specialties') ? '[]' : profile.specialtiesJson,
    educationJson: hidden('education') ? '[]' : profile.educationJson,
    experienceJson: hidden('experience') ? '[]' : profile.experienceJson,
    languages: hidden('languages') ? [] : profile.languages,
    publications: hidden('publications') ? [] : profile.publications,
    publicationCount: hidden('publications') ? 0 : profile.publicationCount,
    achievements: hidden('achievements') ? [] : profile.achievements,
    teachingExperiences: hidden('teachingExperience') ? [] : profile.teachingExperiences,
    courses: hidden('courses') ? [] : profile.courses,
  };
}

function validateUploadFile(file: File, label: string, maxMb: number): string | null {
  const allowed = ['image/jpeg', 'image/png', 'image/webp'];
  if (!allowed.includes(file.type)) return `${label} must be a JPEG, PNG or WebP image.`;
  if (file.size > maxMb * 1024 * 1024) return `${label} must be ${maxMb} MB or less.`;
  return null;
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
    publicationCount: profile.publications?.length ?? 0,
    publications: profile.publications ?? [],
    achievements: [],
    teachingExperiences: profile.teachingExperiences ?? [],
    courses: [],
  };
}

interface TeachingExperienceDraft {
  institution: string; position: string; subject: string; teachingLevel: string; format: string;
  startDate: string; endDate: string; courseOrProgram: string; description: string;
}

function emptyTeachingDraft(): TeachingExperienceDraft {
  return { institution: '', position: '', subject: '', teachingLevel: '', format: '', startDate: '', endDate: '', courseOrProgram: '', description: '' };
}

const PUBLICATION_TYPES = ['Journal article', 'Conference paper', 'Book', 'Book chapter', 'Preprint', 'Other'];

interface PublicationDraft {
  title: string; publicationType: string; authorList: string; publicationDate: string; journalOrPublisher: string;
  volume: string; issue: string; pageRange: string; doi: string; pmid: string; abstract: string; externalUrl: string;
}

function emptyPublicationDraft(): PublicationDraft {
  return { title: '', publicationType: PUBLICATION_TYPES[0], authorList: '', publicationDate: '', journalOrPublisher: '', volume: '', issue: '', pageRange: '', doi: '', pmid: '', abstract: '', externalUrl: '' };
}

function dateInputToIso(value: string): string | null {
  return value ? `${value}T00:00:00Z` : null;
}

const formatRecordDate = (value: string) => new Date(value).toLocaleDateString(undefined, { timeZone: 'UTC' });

function formatDateRange(start: string | null, end: string | null): string {
  if (!start && !end) return '';
  if (start && end) return `${formatRecordDate(start)} – ${formatRecordDate(end)}`;
  return start ? `${formatRecordDate(start)} – Present` : `Until ${formatRecordDate(end!)}`;
}

const trimmedOrNull = (value: string) => value.trim() || null;

function teachingDraftFrom(item: InstructorTeachingExperience): TeachingExperienceDraft {
  return {
    institution: item.institution,
    position: item.position || '',
    subject: item.subject || '',
    teachingLevel: item.teachingLevel || '',
    format: item.format || '',
    startDate: item.startDateUtc ? item.startDateUtc.slice(0, 10) : '',
    endDate: item.endDateUtc ? item.endDateUtc.slice(0, 10) : '',
    courseOrProgram: item.courseOrProgram || '',
    description: item.description || '',
  };
}

function publicationDraftFrom(item: InstructorPublication): PublicationDraft {
  return {
    title: item.title,
    publicationType: item.publicationType || PUBLICATION_TYPES[0],
    authorList: item.authorList || '',
    publicationDate: item.publicationDateUtc ? item.publicationDateUtc.slice(0, 10) : '',
    journalOrPublisher: item.journalOrPublisher || '',
    volume: item.volume || '',
    issue: item.issue || '',
    pageRange: item.pageRange || '',
    doi: item.doi || '',
    pmid: item.pmid || '',
    abstract: item.abstract || '',
    externalUrl: item.externalUrl || '',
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
  const [analytics, setAnalytics] = useState<InstructorProfileAnalytics | null>(null);
  const [confirmRestoreId, setConfirmRestoreId] = useState<string | null>(null);
  const [restoringId, setRestoringId] = useState<string | null>(null);
  const [uploadingImage, setUploadingImage] = useState(false);
  const [uploadingCover, setUploadingCover] = useState(false);
  const [teachingDraft, setTeachingDraft] = useState<TeachingExperienceDraft>(emptyTeachingDraft());
  const [publicationDraft, setPublicationDraft] = useState<PublicationDraft>(emptyPublicationDraft());
  const [savingTeaching, setSavingTeaching] = useState(false);
  const [savingPublication, setSavingPublication] = useState(false);
  const [removingRecordId, setRemovingRecordId] = useState<string | null>(null);
  const [editingTeachingId, setEditingTeachingId] = useState<string | null>(null);
  const [editingPublicationId, setEditingPublicationId] = useState<string | null>(null);
  const [teachingFormOpen, setTeachingFormOpen] = useState(false);
  const [publicationFormOpen, setPublicationFormOpen] = useState(false);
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
      const [p, c, v, vis, courses, revs, stats] = await Promise.all([
        getInstructorProfile(),
        getInstructorProfileCompletion().catch(() => null),
        getInstructorProfileVerifications().catch(() => []),
        getInstructorProfileVisibility().catch(() => null),
        getMyCourses().catch(() => []),
        getInstructorProfileRevisions().catch(() => []),
        getInstructorProfileAnalytics().catch(() => null),
      ]);
      setProfile(p);
      setAnalytics(stats);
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

  const refreshCompletion = useCallback(async () => {
    try { setCompletion(await getInstructorProfileCompletion()); } catch { /* keep the last value */ }
  }, []);

  const visibility = useMemo(() => parseVisibilityJson(visibilityJson), [visibilityJson]);

  const toggleVisibility = (key: string, checked: boolean) => {
    // The name is always public, so keep its stored value true.
    setVisibilityJson(JSON.stringify({ ...visibility.values, [key]: checked, name: true }));
  };

  const missingForSubmit = useMemo(() => {
    if (!profile) return [];
    return REQUIRED_PROFILE_FIELDS.filter((field) => {
      if (field.key === 'name') return !form.name.trim();
      if (field.key === 'headline') return !form.headline.trim();
      if (field.key === 'department') return !form.department.trim();
      return !form.bio.trim();
    });
  }, [form, profile]);

  const missingInSection = (section: string) => missingForSubmit.filter((field) => field.section === section);

  const fixMissingField = (field: typeof REQUIRED_PROFILE_FIELDS[number]) => {
    setTab(field.tab);
    openDrawer(field.section);
  };

  const revisionAuthor = (revision: InstructorProfileRevisionSummary) => {
    if (revision.createdByUserId && profile && revision.createdByUserId === profile.userId) return 'You';
    return revision.createdByName || 'Administrator';
  };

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
      void refreshCompletion();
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
    e.target.value = '';
    if (!file) return;
    const validationError = validateUploadFile(file, 'Profile photo', 10);
    if (validationError) { toast.error(validationError); return; }
    setUploadingImage(true);
    try {
      const resized = await resizeImageFile(file, 512, 512);
      const res = await uploadInstructorProfileImage(resized);
      if (!res?.avatarUrl) throw new Error('Upload response missing image URL');
      setForm((f) => ({ ...f, avatarUrl: res.avatarUrl }));
      if (profile) setProfile({ ...profile, avatarUrl: res.avatarUrl });
      void refreshCompletion();
      toast.success('Profile photo updated');
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Upload failed');
    } finally {
      setUploadingImage(false);
    }
  };

  const handleCoverUpload = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    e.target.value = '';
    if (!file) return;
    const validationError = validateUploadFile(file, 'Cover image', 15);
    if (validationError) { toast.error(validationError); return; }
    setUploadingCover(true);
    try {
      const resized = await resizeImageFile(file, 1600, 600);
      const res = await uploadInstructorProfileCover(resized);
      if (!res?.coverImageUrl) throw new Error('Upload response missing cover URL');
      if (profile) setProfile({ ...profile, coverImageUrl: res.coverImageUrl });
      toast.success('Cover image updated');
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Upload failed');
    } finally {
      setUploadingCover(false);
    }
  };

  const handleRemoveImage = async () => {
    try {
      await removeInstructorProfileImage();
      setForm((f) => ({ ...f, avatarUrl: '' }));
      if (profile) setProfile({ ...profile, avatarUrl: null });
      void refreshCompletion();
      toast.success('Profile photo removed');
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Could not remove photo');
    }
  };

  const handleRemoveCover = async () => {
    try {
      await removeInstructorProfileCover();
      if (profile) setProfile({ ...profile, coverImageUrl: null });
      toast.success('Cover image removed');
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Could not remove cover');
    }
  };

  const handleRestoreRevision = async (revisionId: string) => {
    setRestoringId(revisionId);
    try {
      const updated = await restoreInstructorProfileRevision(revisionId);
      setProfile(updated);
      setForm(fromProfile(updated));
      const latest = await getInstructorProfileRevisions();
      setRevisions(latest);
      setConfirmRestoreId(null);
      void refreshCompletion();
      toast.success('Revision restored');
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Restore failed');
    } finally {
      setRestoringId(null);
    }
  };

  const resetTeachingForm = () => {
    setTeachingDraft(emptyTeachingDraft());
    setEditingTeachingId(null);
    setTeachingFormOpen(false);
  };

  const startEditTeachingExperience = (item: InstructorTeachingExperience) => {
    setTeachingDraft(teachingDraftFrom(item));
    setEditingTeachingId(item.id);
    setTeachingFormOpen(true);
  };

  const handleSaveTeachingExperience = async () => {
    if (!teachingDraft.institution.trim()) { toast.error('Institution is required.'); return; }
    if (teachingDraft.startDate && teachingDraft.endDate && teachingDraft.endDate < teachingDraft.startDate) {
      toast.error('End date must be on or after the start date.');
      return;
    }
    const payload = {
      institution: teachingDraft.institution.trim(),
      position: trimmedOrNull(teachingDraft.position),
      subject: trimmedOrNull(teachingDraft.subject),
      teachingLevel: trimmedOrNull(teachingDraft.teachingLevel),
      format: trimmedOrNull(teachingDraft.format),
      startDateUtc: dateInputToIso(teachingDraft.startDate),
      endDateUtc: dateInputToIso(teachingDraft.endDate),
      courseOrProgram: trimmedOrNull(teachingDraft.courseOrProgram),
      description: trimmedOrNull(teachingDraft.description),
    };
    setSavingTeaching(true);
    try {
      const item = editingTeachingId
        ? await updateInstructorTeachingExperience(editingTeachingId, payload)
        : await addInstructorTeachingExperience(payload);
      setProfile((p) => p ? {
        ...p,
        teachingExperiences: editingTeachingId
          ? (p.teachingExperiences || []).map((x) => x.id === item.id ? item : x)
          : [item, ...(p.teachingExperiences || [])],
      } : p);
      resetTeachingForm();
      void refreshCompletion();
      toast.success(editingTeachingId ? 'Teaching experience updated' : 'Teaching experience added');
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Could not save teaching experience');
    } finally {
      setSavingTeaching(false);
    }
  };

  const handleRemoveTeachingExperience = async (id: string) => {
    setRemovingRecordId(id);
    try {
      await deleteInstructorTeachingExperience(id);
      setProfile((p) => p ? { ...p, teachingExperiences: (p.teachingExperiences || []).filter((item) => item.id !== id) } : p);
      void refreshCompletion();
      toast.success('Teaching experience removed');
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Could not remove teaching experience');
    } finally {
      setRemovingRecordId(null);
    }
  };

  const resetPublicationForm = () => {
    setPublicationDraft(emptyPublicationDraft());
    setEditingPublicationId(null);
    setPublicationFormOpen(false);
  };

  const startEditPublication = (item: InstructorPublication) => {
    setPublicationDraft(publicationDraftFrom(item));
    setEditingPublicationId(item.id);
    setPublicationFormOpen(true);
  };

  const handleSavePublication = async () => {
    if (!publicationDraft.title.trim()) { toast.error('Title is required.'); return; }
    const url = publicationDraft.externalUrl.trim();
    if (url && !/^https?:\/\//i.test(url)) { toast.error('Publication URL must start with http:// or https://'); return; }
    const payload = {
      title: publicationDraft.title.trim(),
      publicationType: publicationDraft.publicationType.trim(),
      authorList: trimmedOrNull(publicationDraft.authorList),
      publicationDateUtc: dateInputToIso(publicationDraft.publicationDate),
      journalOrPublisher: trimmedOrNull(publicationDraft.journalOrPublisher),
      volume: trimmedOrNull(publicationDraft.volume),
      issue: trimmedOrNull(publicationDraft.issue),
      pageRange: trimmedOrNull(publicationDraft.pageRange),
      doi: trimmedOrNull(publicationDraft.doi),
      pmid: trimmedOrNull(publicationDraft.pmid),
      abstract: trimmedOrNull(publicationDraft.abstract),
      externalUrl: trimmedOrNull(publicationDraft.externalUrl),
    };
    setSavingPublication(true);
    try {
      const item = editingPublicationId
        ? await updateInstructorPublication(editingPublicationId, payload)
        : await addInstructorPublication(payload);
      setProfile((p) => p ? {
        ...p,
        publications: editingPublicationId
          ? (p.publications || []).map((x) => x.id === item.id ? item : x)
          : [item, ...(p.publications || [])],
      } : p);
      resetPublicationForm();
      void refreshCompletion();
      toast.success(editingPublicationId ? 'Publication updated' : 'Publication added');
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Could not save publication');
    } finally {
      setSavingPublication(false);
    }
  };

  const handleRemovePublication = async (id: string) => {
    setRemovingRecordId(id);
    try {
      await deleteInstructorPublication(id);
      setProfile((p) => p ? { ...p, publications: (p.publications || []).filter((item) => item.id !== id) } : p);
      void refreshCompletion();
      toast.success('Publication removed');
    } catch (err) {
      toast.error(err instanceof Error ? err.message : 'Could not remove publication');
    } finally {
      setRemovingRecordId(null);
    }
  };

  const handleSubmitForReview = async () => {
    if (missingForSubmit.length > 0) {
      const labels = missingForSubmit.map((field) => field.label).join(', ');
      toast.warning(`Complete these fields before submitting: ${labels}`);
      if (missingForSubmit[0]?.tab !== tab) setTab(missingForSubmit[0].tab);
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
              <label className="field"><span>Professional headline</span><input value={form.headline} onChange={(e) => setForm({ ...form, headline: e.target.value })} disabled={disabled} /></label>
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
            <p className="muted">Research interests are saved with your profile. Add publications in the Publications card.</p>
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
              <label className={`button button-outline button-sm ${uploadingCover ? 'is-disabled' : ''}`} aria-disabled={uploadingCover}>
                {uploadingCover ? 'Uploading…' : profile.coverImageUrl ? 'Change cover' : 'Upload cover'}
                <input type="file" accept="image/jpeg,image/png,image/webp" hidden disabled={uploadingCover} onChange={handleCoverUpload} />
              </label>
              {profile.coverImageUrl && (
                <button className="button button-quiet button-sm" type="button" disabled={uploadingCover} onClick={() => void handleRemoveCover()}>Remove cover</button>
              )}
              <span className="profile-upload-hint">JPEG, PNG or WebP. Max 15 MB. Current cover is shown behind this panel.</span>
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
                <label className={`button button-outline button-sm ${uploadingImage ? 'is-disabled' : ''}`} aria-disabled={uploadingImage}>
                  {uploadingImage ? 'Uploading…' : form.avatarUrl ? 'Change photo' : 'Upload photo'}
                  <input type="file" accept="image/jpeg,image/png,image/webp" hidden disabled={uploadingImage} onChange={handleImageUpload} />
                </label>
                {form.avatarUrl && (
                  <button className="button button-quiet button-sm" type="button" disabled={uploadingImage} onClick={() => void handleRemoveImage()}>Remove photo</button>
                )}
                <span className="profile-upload-hint">JPEG, PNG or WebP. Max 10 MB.</span>
              </div>
            )}
          </div>
          <div className="profile-hero-text">
            <h1>{profile.name}</h1>
            <p className="profile-professional-title">{profile.headline || profile.professionalTitle}</p>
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
          <div className="profile-hint profile-missing-summary" role="status">
            <strong>Complete these fields before you submit for review:</strong>
            <ul className="profile-missing-list">
              {missingForSubmit.map((field) => (
                <li key={field.key}>
                  <span>{field.label} <small>({field.card})</small></span>
                  <button type="button" className="button button-outline button-sm" onClick={() => fixMissingField(field)}>Fix</button>
                </li>
              ))}
            </ul>
          </div>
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
              <section className="profile-card profile-status-card">
                <h2>Public profile status</h2>
                <div className="profile-status-grid">
                  <div className="profile-status-item">
                    <span className="profile-status-label">Profile link</span>
                    {profile.isPublished ? (
                      <a href={`/instructors/${profile.slug}`} target="_blank" rel="noreferrer">{window.location.origin}/instructors/{profile.slug}</a>
                    ) : (
                      <span className="muted">Available after the profile is published</span>
                    )}
                  </div>
                  <div className="profile-status-item">
                    <span className="profile-status-label">State</span>
                    <span className={`badge ${profile.isPublished && profile.publicationState === 'Published' ? 'badge-state' : 'badge-warning'}`}>
                      {profile.isPublished ? profile.publicationState : 'Not published'}
                    </span>
                  </div>
                  <div className="profile-status-item">
                    <span className="profile-status-label">Last updated</span>
                    <span>{profile.updatedAtUtc ? new Date(profile.updatedAtUtc).toLocaleString() : '—'}</span>
                  </div>
                  <div className="profile-status-item">
                    <span className="profile-status-label">Profile views (last 30 days)</span>
                    <strong>{analytics ? analytics.profileViews : '—'}</strong>
                  </div>
                </div>
                {!profile.isPublished && (
                  <p className="profile-hidden-note" role="note">This profile is hidden from the public directory and search. Publish it so students can find you.</p>
                )}
                {profile.isPublished && profile.status !== 'Active' && (
                  <p className="profile-hidden-note" role="note">This profile is hidden from search because the account status is {profile.status}.</p>
                )}
                {profile.isPublished && (
                  <div className="profile-status-actions">
                    <a className="button button-outline button-sm" href={`/instructors/${profile.slug}`} target="_blank" rel="noreferrer">View public profile</a>
                    <button type="button" className="button button-quiet button-sm" onClick={() => { navigator.clipboard?.writeText(`${window.location.origin}/instructors/${profile.slug}`); toast.success('Link copied'); }}>Copy link</button>
                  </div>
                )}
              </section>
              <section className="profile-card">
                <h2>About <button type="button" className="button button-quiet button-sm" onClick={(e) => openDrawer('about', e.currentTarget)}>Edit</button></h2>
                {missingInSection('about').map((field) => (
                  <p key={field.key} className="profile-missing-line" role="note">
                    Missing: {field.label}
                    <button type="button" className="button button-outline button-sm" onClick={() => fixMissingField(field)}>Fix</button>
                  </p>
                ))}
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
              <section className="profile-card profile-activity-card">
                <h2>Recent activity <button type="button" className="button button-quiet button-sm" onClick={() => setTab('history')}>View history</button></h2>
                {revisions.length === 0 ? (
                  <p className="muted">No changes recorded yet.</p>
                ) : (
                  <ul className="profile-activity-list">
                    {revisions.slice(0, 5).map((r) => (
                      <li key={r.id} className="profile-activity-item">
                        <div className="profile-activity-main">
                          <strong>{r.changeSummary || `Revision ${r.revisionNumber}`}</strong>
                          <span className="muted">By {revisionAuthor(r)} · {new Date(r.createdAtUtc).toLocaleString()}</span>
                        </div>
                        <span className="profile-activity-number">#{r.revisionNumber}</span>
                      </li>
                    ))}
                  </ul>
                )}
              </section>
            </>
          )}

          {tab === 'experience' && (
            <>
              <section className="profile-card">
                <h2>Professional details <button type="button" className="button button-quiet button-sm" onClick={(e) => openDrawer('professional', e.currentTarget)}>Edit</button></h2>
                {missingInSection('professional').map((field) => (
                  <p key={field.key} className="profile-missing-line" role="note">
                    Missing: {field.label}
                    <button type="button" className="button button-outline button-sm" onClick={() => fixMissingField(field)}>Fix</button>
                  </p>
                ))}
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
                <h2>Teaching experience</h2>
                {profile.teachingExperiences?.length ? (
                  <ul className="record-list">
                    {profile.teachingExperiences.map((item) => {
                      const range = formatDateRange(item.startDateUtc, item.endDateUtc);
                      return (
                        <RecordItem key={item.id} busy={removingRecordId === item.id} disabled={suspended} editing={editingTeachingId === item.id} onEdit={() => startEditTeachingExperience(item)} onRemove={() => void handleRemoveTeachingExperience(item.id)}>
                          <strong>{item.position || item.institution}</strong>
                          <span>{[item.position ? item.institution : '', item.subject, item.courseOrProgram, item.teachingLevel, item.format].filter(Boolean).join(' · ')}</span>
                          {range && <span className="muted">{range}</span>}
                          {item.description && <span className="muted">{item.description}</span>}
                          <span className="muted">{item.isPublic ? 'Public' : 'Not public yet'}</span>
                        </RecordItem>
                      );
                    })}
                  </ul>
                ) : (
                  <p className="muted">No teaching experience added yet.</p>
                )}
                <details className="record-add" open={teachingFormOpen} onToggle={(e) => setTeachingFormOpen(e.currentTarget.open)}>
                  <summary>{editingTeachingId ? 'Edit teaching experience' : 'Add teaching experience'}</summary>
                  <div className="field-grid">
                    <label className="field"><span>Institution</span><input value={teachingDraft.institution} onChange={(e) => setTeachingDraft({ ...teachingDraft, institution: e.target.value })} disabled={suspended} /></label>
                    <label className="field"><span>Position</span><input value={teachingDraft.position} onChange={(e) => setTeachingDraft({ ...teachingDraft, position: e.target.value })} disabled={suspended} /></label>
                    <label className="field"><span>Subject</span><input value={teachingDraft.subject} onChange={(e) => setTeachingDraft({ ...teachingDraft, subject: e.target.value })} disabled={suspended} /></label>
                    <label className="field"><span>Course or program</span><input value={teachingDraft.courseOrProgram} onChange={(e) => setTeachingDraft({ ...teachingDraft, courseOrProgram: e.target.value })} disabled={suspended} /></label>
                    <label className="field"><span>Teaching level</span><input value={teachingDraft.teachingLevel} onChange={(e) => setTeachingDraft({ ...teachingDraft, teachingLevel: e.target.value })} disabled={suspended} /></label>
                    <label className="field"><span>Format</span><input value={teachingDraft.format} onChange={(e) => setTeachingDraft({ ...teachingDraft, format: e.target.value })} disabled={suspended} /></label>
                    <label className="field"><span>Start date</span><input type="date" value={teachingDraft.startDate} onChange={(e) => setTeachingDraft({ ...teachingDraft, startDate: e.target.value })} disabled={suspended} /></label>
                    <label className="field"><span>End date</span><input type="date" value={teachingDraft.endDate} onChange={(e) => setTeachingDraft({ ...teachingDraft, endDate: e.target.value })} disabled={suspended} /></label>
                  </div>
                  <label className="field"><span>Description</span><textarea rows={3} value={teachingDraft.description} onChange={(e) => setTeachingDraft({ ...teachingDraft, description: e.target.value })} disabled={suspended} /></label>
                  <div className="record-form-actions">
                    <button type="button" className="button button-primary" disabled={suspended || savingTeaching} onClick={() => void handleSaveTeachingExperience()}>
                      {savingTeaching ? 'Saving…' : editingTeachingId ? 'Update teaching experience' : 'Add teaching experience'}
                    </button>
                    {editingTeachingId && (
                      <button type="button" className="button button-outline" disabled={savingTeaching} onClick={resetTeachingForm}>Cancel</button>
                    )}
                  </div>
                </details>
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
            <>
              <section className="profile-card">
                <h2>Research interests <button type="button" className="button button-quiet button-sm" onClick={(e) => openDrawer('research', e.currentTarget)}>Edit</button></h2>
                {renderSectionFields('research', true)}
              </section>
              <section className="profile-card">
                <h2>Publications</h2>
                {profile.publications?.length ? (
                  <ul className="record-list">
                    {profile.publications.map((item) => (
                      <RecordItem key={item.id} busy={removingRecordId === item.id} disabled={suspended} editing={editingPublicationId === item.id} onEdit={() => startEditPublication(item)} onRemove={() => void handleRemovePublication(item.id)}>
                        <strong>{item.title}</strong>
                        <span>{[item.publicationType, item.journalOrPublisher, item.publicationDateUtc ? formatRecordDate(item.publicationDateUtc) : ''].filter(Boolean).join(' · ')}</span>
                        {item.authorList && <span className="muted">{item.authorList}</span>}
                        {item.externalUrl && <a href={item.externalUrl} target="_blank" rel="noreferrer">{item.externalUrl}</a>}
                        <span className="muted">{item.isPublic ? 'Public' : 'Not public yet'}</span>
                      </RecordItem>
                    ))}
                  </ul>
                ) : (
                  <p className="muted">No publications added yet.</p>
                )}
                <details className="record-add" open={publicationFormOpen} onToggle={(e) => setPublicationFormOpen(e.currentTarget.open)}>
                  <summary>{editingPublicationId ? 'Edit publication' : 'Add publication'}</summary>
                  <div className="field-grid">
                    <label className="field"><span>Title</span><input value={publicationDraft.title} onChange={(e) => setPublicationDraft({ ...publicationDraft, title: e.target.value })} disabled={suspended} /></label>
                    <label className="field"><span>Publication type</span>
                      <select value={publicationDraft.publicationType} onChange={(e) => setPublicationDraft({ ...publicationDraft, publicationType: e.target.value })} disabled={suspended}>
                        {PUBLICATION_TYPES.map((type) => <option key={type}>{type}</option>)}
                      </select>
                    </label>
                    <label className="field"><span>Authors</span><input value={publicationDraft.authorList} onChange={(e) => setPublicationDraft({ ...publicationDraft, authorList: e.target.value })} disabled={suspended} /></label>
                    <label className="field"><span>Journal or publisher</span><input value={publicationDraft.journalOrPublisher} onChange={(e) => setPublicationDraft({ ...publicationDraft, journalOrPublisher: e.target.value })} disabled={suspended} /></label>
                    <label className="field"><span>Publication date</span><input type="date" value={publicationDraft.publicationDate} onChange={(e) => setPublicationDraft({ ...publicationDraft, publicationDate: e.target.value })} disabled={suspended} /></label>
                    <label className="field"><span>DOI</span><input value={publicationDraft.doi} onChange={(e) => setPublicationDraft({ ...publicationDraft, doi: e.target.value })} disabled={suspended} /></label>
                    <label className="field"><span>Link (URL)</span><input type="url" value={publicationDraft.externalUrl} onChange={(e) => setPublicationDraft({ ...publicationDraft, externalUrl: e.target.value })} disabled={suspended} /></label>
                  </div>
                  <label className="field"><span>Abstract</span><textarea rows={3} value={publicationDraft.abstract} onChange={(e) => setPublicationDraft({ ...publicationDraft, abstract: e.target.value })} disabled={suspended} /></label>
                  <div className="record-form-actions">
                    <button type="button" className="button button-primary" disabled={suspended || savingPublication} onClick={() => void handleSavePublication()}>
                      {savingPublication ? 'Saving…' : editingPublicationId ? 'Update publication' : 'Add publication'}
                    </button>
                    {editingPublicationId && (
                      <button type="button" className="button button-outline" disabled={savingPublication} onClick={resetPublicationForm}>Cancel</button>
                    )}
                  </div>
                </details>
              </section>
            </>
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
                    <span className="muted"> · {new Date(r.createdAtUtc).toLocaleString()} · By {revisionAuthor(r)}</span>
                    <div className="muted">{r.changeSummary}</div>
                    {confirmRestoreId === r.id ? (
                      <div className="profile-confirm-restore" role="alertdialog" aria-label="Confirm restore">
                        <p><strong>Restore this version?</strong> Your current profile text will be replaced with revision {r.revisionNumber}.</p>
                        <div className="profile-confirm-actions">
                          <button type="button" className="button button-primary button-sm" disabled={restoringId === r.id} onClick={() => void handleRestoreRevision(r.id)}>
                            {restoringId === r.id ? 'Restoring…' : 'Yes, restore'}
                          </button>
                          <button type="button" className="button button-outline button-sm" disabled={restoringId === r.id} onClick={() => setConfirmRestoreId(null)}>Cancel</button>
                        </div>
                      </div>
                    ) : (
                      <button type="button" className="button button-outline button-sm" onClick={() => setConfirmRestoreId(r.id)}>Restore</button>
                    )}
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
            <PublicProfileView profile={applyVisibilityToPublicProfile(formToPublicProfile(form, profile), visibility.values)} />
          </div>
        </div>
      )}
      {error && <div className="profile-error" role="alert">{error}</div>}
      </div>
    </div>
  );
}

function RecordItem({ busy, disabled, editing, onEdit, onRemove, children }: { busy: boolean; disabled?: boolean; editing?: boolean; onEdit: () => void; onRemove: () => void; children: React.ReactNode }) {
  return (
    <li className={`record-item${editing ? ' is-editing' : ''}`}>
      <div className="record-main">{children}</div>
      <div className="record-actions">
        <button type="button" className="button button-outline button-sm" disabled={disabled || busy} onClick={onEdit}>Edit</button>
        <button type="button" className="button button-outline button-sm" disabled={disabled || busy} onClick={onRemove}>
          {busy ? 'Removing…' : 'Remove'}
        </button>
      </div>
    </li>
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
