import { useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { ArrowLeft, ArrowRight } from 'lucide-react';
import { ApiError } from '../../services/api';
import { createCourse, type CreateCourseRequest } from './courseManagementApi';

const STEPS = [
  { key: 'basic', label: 'Basic Information' },
  { key: 'academic', label: 'Academic Classification' },
  { key: 'instructors', label: 'Instructors' },
  { key: 'objectives', label: 'Learning Objectives' },
  { key: 'curriculum', label: 'Curriculum' },
  { key: 'pricing', label: 'Pricing' },
  { key: 'completion', label: 'Completion Settings' },
  { key: 'review', label: 'Review & Publish' },
] as const;
interface WizardForm {
  title: string;
  slug: string;
  shortDescription: string;
  fullDescription: string;
  thumbnailUrl: string | undefined;
  promotionalVideoUrl: string | undefined;
  departmentId: string;
  categoryId: string;
  subcategoryId: string | undefined;
  academicProgramId: string | undefined;
  courseTypeId: string | undefined;
  ownership: string;
  difficulty: string;
  language: string;
  durationMinutes: number;
  price: number;
  discountPrice: number | undefined;
  certificateAvailable: boolean;
  learningObjectives: string[];
  prerequisites: { type: string; requiredCourseId: string | undefined; requiredCertification: string | undefined; requiredKnowledge: string | undefined; isMandatory: boolean }[];
  completionSettings: {
    requireAllLessons: boolean;
    requireAllAssessments: boolean;
    passingScorePercent: number;
    requireAttendance: boolean;
    minimumAttendancePercent: number;
    certificateEligible: boolean;
    certificateTemplateId: string | undefined;
  };
}

const DEFAULT_FORM: WizardForm = {
  title: '',
  slug: '',
  shortDescription: '',
  fullDescription: '',
  thumbnailUrl: undefined,
  promotionalVideoUrl: undefined,
  departmentId: '',
  categoryId: '',
  subcategoryId: undefined,
  academicProgramId: undefined,
  courseTypeId: undefined,
  ownership: 'Individual',
  difficulty: 'Beginner',
  language: 'en',
  durationMinutes: 60,
  price: 0,
  discountPrice: undefined,
  certificateAvailable: true,
  learningObjectives: [],
  prerequisites: [],
  completionSettings: {
    requireAllLessons: true,
    requireAllAssessments: true,
    passingScorePercent: 70,
    requireAttendance: false,
    minimumAttendancePercent: 80,
    certificateEligible: true,
    certificateTemplateId: undefined,
  },
};

export function CourseCreationWizard() {
  const navigate = useNavigate();
  const [stepIndex, setStepIndex] = useState(0);
  const [form, setForm] = useState<WizardForm>(DEFAULT_FORM);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [message, setMessage] = useState<string | null>(null);

  const step = STEPS[stepIndex];

  function prevStep() {
    setMessage(null);
    setError(null);
    if (stepIndex > 0) setStepIndex((i) => i - 1);
  }

  function setField<K extends keyof WizardForm>(key: K, value: WizardForm[K]) {
    setForm((prev) => ({ ...prev, [key]: value }));
  }

  function addLearningObjective() {
    setForm((prev) => ({
      ...prev,
      learningObjectives: [...prev.learningObjectives, ''],
    }));
  }

  function removeLearningObjective(index: number) {
    setForm((prev) => ({
      ...prev,
      learningObjectives: prev.learningObjectives.filter((_, i) => i !== index),
    }));
  }

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setSaving(true);
    setError(null);
    setMessage(null);

    const payload: CreateCourseRequest = {
      title: form.title.trim(),
      slug: form.slug.trim().toLowerCase(),
      shortDescription: form.shortDescription.trim(),
      fullDescription: form.fullDescription.trim(),
      thumbnailUrl: form.thumbnailUrl,
      promotionalVideoUrl: form.promotionalVideoUrl,
      departmentId: form.departmentId,
      categoryId: form.categoryId,
      subcategoryId: form.subcategoryId,
      academicProgramId: form.academicProgramId,
      courseTypeId: form.courseTypeId,
      ownership: form.ownership,
      difficulty: form.difficulty,
      language: form.language,
      durationMinutes: form.durationMinutes,
      price: form.price,
      discountPrice: form.discountPrice,
      certificateAvailable: form.certificateAvailable,
      learningObjectives: form.learningObjectives.filter((o) => o.trim().length > 0),
      prerequisites: form.prerequisites,
      completionSettings: form.completionSettings,
    };

    try {
      const result = await createCourse(payload);
      setMessage('Course created successfully.');
      setTimeout(() => navigate(`/course-management/${result.id}`), 1000);
    } catch (err: unknown) {
      setError(err instanceof ApiError ? err.message : 'Course could not be created.');
    } finally {
      setSaving(false);
    }
  }

  return (
    <section className="dashboard-page course-wizard-page">
      <div className="eyebrow">Create Course</div>
      <h1>{step.label}</h1>

      <div className="wizard-progress">
        {STEPS.map((s, i) => (
          <div key={s.key} className={`wizard-step ${i < stepIndex ? 'completed' : i === stepIndex ? 'active' : ''}`}>
            <span className="wizard-step-number">{i + 1}</span>
            <span className="wizard-step-label">{s.label}</span>
          </div>
        ))}
      </div>

      <form onSubmit={onSubmit} className="wizard-form wizard-step-content">
        {step.key === 'basic' && (
          <>
            <div className="form-grid">
              <label className="form-field"><span>Course title</span><input required maxLength={180} onChange={(event) => setField('title', event.target.value)} value={form.title} /></label>
              <label className="form-field"><span>Course slug</span><input required maxLength={180} onChange={(event) => setField('slug', event.target.value)} value={form.slug} /></label>
            </div>
            <label className="form-field"><span>Short description</span><textarea required maxLength={500} rows={3} onChange={(event) => setField('shortDescription', event.target.value)} value={form.shortDescription} /></label>
            <label className="form-field"><span>Full description</span><textarea required maxLength={10000} rows={6} onChange={(event) => setField('fullDescription', event.target.value)} value={form.fullDescription} /></label>
            <label className="form-field"><span>Thumbnail URL</span><input maxLength={2048} onChange={(event) => setField('thumbnailUrl', event.target.value || undefined)} value={form.thumbnailUrl ?? ''} /></label>
            <label className="form-field"><span>Promotional video URL</span><input maxLength={2048} onChange={(event) => setField('promotionalVideoUrl', event.target.value || undefined)} value={form.promotionalVideoUrl ?? ''} /></label>
            <div className="wizard-actions">
              <button className="button button-outline" type="button" disabled={stepIndex === 0} onClick={prevStep}>Back</button>
              <button className="button button-primary" type="submit">Next <ArrowRight size={15} aria-hidden="true" /></button>
            </div>
          </>
        )}

        {step.key === 'academic' && (
          <>
            <div className="form-grid">
              <label className="form-field"><span>Department</span><input required onChange={(event) => setField('departmentId', event.target.value)} value={form.departmentId} /></label>
              <label className="form-field"><span>Category</span><input required onChange={(event) => setField('categoryId', event.target.value)} value={form.categoryId} /></label>
            </div>
            <div className="form-grid">
              <label className="form-field"><span>Subcategory</span><input onChange={(event) => setField('subcategoryId', event.target.value || undefined)} value={form.subcategoryId ?? ''} /></label>
              <label className="form-field"><span>Academic program</span><input onChange={(event) => setField('academicProgramId', event.target.value || undefined)} value={form.academicProgramId ?? ''} /></label>
              <label className="form-field"><span>Course type</span><input onChange={(event) => setField('courseTypeId', event.target.value || undefined)} value={form.courseTypeId ?? ''} /></label>
            </div>
            <label className="form-field"><span>Ownership</span>
              <select onChange={(event) => setField('ownership', event.target.value)} value={form.ownership}>
                <option value="Individual">Individual</option>
                <option value="Institutional">Institutional</option>
                <option value="Collaborative">Collaborative</option>
              </select>
            </label>
            <label className="form-field"><span>Difficulty</span>
              <select onChange={(event) => setField('difficulty', event.target.value)} value={form.difficulty}>
                <option value="Beginner">Beginner</option>
                <option value="Intermediate">Intermediate</option>
                <option value="Advanced">Advanced</option>
              </select>
            </label>
            <label className="form-field"><span>Language</span><input maxLength={10} onChange={(event) => setField('language', event.target.value)} value={form.language} /></label>
            <div className="wizard-actions">
              <button className="button button-outline" type="button" onClick={prevStep}><ArrowLeft size={15} aria-hidden="true" /> Back</button>
              <button className="button button-primary" type="submit">Next <ArrowRight size={15} aria-hidden="true" /></button>
            </div>
          </>
        )}

        {step.key === 'instructors' && (
          <>
            <p className="wizard-note">You are set as the primary instructor and course owner.</p>
            <div className="wizard-actions">
              <button className="button button-outline" type="button" onClick={prevStep}><ArrowLeft size={15} aria-hidden="true" /> Back</button>
              <button className="button button-primary" type="submit">Next <ArrowRight size={15} aria-hidden="true" /></button>
            </div>
          </>
        )}

        {step.key === 'objectives' && (
          <>
            <label className="form-field"><span>Learning outcomes</span></label>
            <div className="objective-list">
              {form.learningObjectives.map((objective, index) => (
                <div key={index} className="objective-item">
                  <input onChange={(event) => {
                    const next = [...form.learningObjectives];
                    next[index] = event.target.value;
                    setField('learningObjectives', next);
                  }} value={objective} />
                  <button type="button" className="text-link text-link-danger" onClick={() => removeLearningObjective(index)}>Remove</button>
                </div>
              ))}
              <button type="button" className="button button-outline" onClick={addLearningObjective}>Add outcome</button>
            </div>
            <label className="form-field"><span>Target audience</span><textarea rows={3} placeholder="e.g. Medical students, residents" /></label>
            <label className="form-field"><span>Required knowledge</span><textarea rows={3} placeholder="e.g. Basic anatomy knowledge" /></label>
            <label className="form-field"><span>Recommended materials</span><textarea rows={3} placeholder="e.g. Textbooks, journals" /></label>
            <div className="wizard-actions">
              <button className="button button-outline" type="button" onClick={prevStep}><ArrowLeft size={15} aria-hidden="true" /> Back</button>
              <button className="button button-primary" type="submit">Next <ArrowRight size={15} aria-hidden="true" /></button>
            </div>
          </>
        )}

        {step.key === 'curriculum' && (
          <>
            <p className="wizard-note">Curriculum items can be managed after the course is created.</p>
            <div className="wizard-actions">
              <button className="button button-outline" type="button" onClick={prevStep}><ArrowLeft size={15} aria-hidden="true" /> Back</button>
              <button className="button button-primary" type="submit">Next <ArrowRight size={15} aria-hidden="true" /></button>
            </div>
          </>
        )}

        {step.key === 'pricing' && (
          <>
            <div className="form-grid">
              <label className="form-field"><span>Price</span><input type="number" min="0" step="0.01" onChange={(event) => setField('price', parseFloat(event.target.value) || 0)} value={form.price} /></label>
              <label className="form-field"><span>Discount price</span><input type="number" min="0" step="0.01" onChange={(event) => setField('discountPrice', event.target.value === '' ? undefined : parseFloat(event.target.value))} value={form.discountPrice ?? ''} /></label>
              <label className="form-field"><span>Certificate available</span><input type="checkbox" checked={form.certificateAvailable} onChange={(event) => setField('certificateAvailable', event.target.checked)} /></label>
            </div>
            <div className="wizard-actions">
              <button className="button button-outline" type="button" onClick={prevStep}><ArrowLeft size={15} aria-hidden="true" /> Back</button>
              <button className="button button-primary" type="submit">Next <ArrowRight size={15} aria-hidden="true" /></button>
            </div>
          </>
        )}

        {step.key === 'completion' && (
          <>
            <label className="form-field"><span>Require all lessons</span><input type="checkbox" checked={form.completionSettings.requireAllLessons} onChange={(event) => setField('completionSettings', { ...form.completionSettings, requireAllLessons: event.target.checked })} /></label>
            <label className="form-field"><span>Require all assessments</span><input type="checkbox" checked={form.completionSettings.requireAllAssessments} onChange={(event) => setField('completionSettings', { ...form.completionSettings, requireAllAssessments: event.target.checked })} /></label>
            <label className="form-field"><span>Passing score (%)</span><input type="number" min="0" max="100" onChange={(event) => setField('completionSettings', { ...form.completionSettings, passingScorePercent: parseInt(event.target.value) || 70 })} value={form.completionSettings.passingScorePercent} /></label>
            <label className="form-field"><span>Require attendance</span><input type="checkbox" checked={form.completionSettings.requireAttendance} onChange={(event) => setField('completionSettings', { ...form.completionSettings, requireAttendance: event.target.checked })} /></label>
            <label className="form-field"><span>Minimum attendance (%)</span><input type="number" min="0" max="100" onChange={(event) => setField('completionSettings', { ...form.completionSettings, minimumAttendancePercent: parseInt(event.target.value) || 80 })} value={form.completionSettings.minimumAttendancePercent} /></label>
            <label className="form-field"><span>Certificate eligible</span><input type="checkbox" checked={form.completionSettings.certificateEligible} onChange={(event) => setField('completionSettings', { ...form.completionSettings, certificateEligible: event.target.checked })} /></label>
            <div className="wizard-actions">
              <button className="button button-outline" type="button" onClick={prevStep}><ArrowLeft size={15} aria-hidden="true" /> Back</button>
              <button className="button button-primary" type="submit">Next <ArrowRight size={15} aria-hidden="true" /></button>
            </div>
          </>
        )}

        {step.key === 'review' && (
          <>
            <div className="review-summary">
              <h3>Review before publishing</h3>
              <p><strong>Title:</strong> {form.title}</p>
              <p><strong>Slug:</strong> {form.slug}</p>
              <p><strong>Department:</strong> {form.departmentId}</p>
              <p><strong>Category:</strong> {form.categoryId}</p>
              <p><strong>Difficulty:</strong> {form.difficulty}</p>
              <p><strong>Price:</strong> ${form.price.toFixed(2)}{form.discountPrice != null ? ` (discount: $${form.discountPrice.toFixed(2)})` : ''}</p>
              <p><strong>Duration:</strong> {form.durationMinutes} minutes</p>
              <p><strong>Certificate:</strong> {form.certificateAvailable ? 'Yes' : 'No'}</p>
              <p><strong>Learning outcomes:</strong> {form.learningObjectives.length}</p>
            </div>
            <div className="wizard-actions">
              <button className="button button-outline" type="button" onClick={prevStep}><ArrowLeft size={15} aria-hidden="true" /> Back</button>
              <button className="button button-primary" type="submit" disabled={saving}>
                {saving ? 'Creating…' : 'Create draft'}
              </button>
            </div>
            {error && <div className="catalog-error catalog-error-panel" role="alert">{error}</div>}
            {message && <div className="account-action-result is-success" role="status">{message}</div>}
          </>
        )}
      </form>
    </section>
  );
}