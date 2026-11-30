import { useCallback, useEffect, useState } from 'react';
import './instructor.css';
import {
  getMyCourses,
  getCourseWithDetails,
  createCourse,
  updateCourse,
  submitCourseForApproval,
  createSection,
  createLesson,
  uploadLessonResource,
} from './instructorApi';

type CourseDifficulty = 'Beginner' | 'Intermediate' | 'Advanced';
type LessonType = 'VideoLecture' | 'Reading' | 'Quiz' | 'Assignment' | 'LiveSession';

interface Course {
  id: string;
  title: string;
  shortDescription?: string;
  fullDescription?: string;
  thumbnailUrl?: string;
  promotionalVideoUrl?: string;
  keywords?: string;
  language?: string;
  price: number;
  discountPrice?: number;
  durationMinutes: number;
  difficulty: CourseDifficulty;
  status?: string;
  departmentId?: string;
  categoryId?: string;
  subcategoryId?: string;
  academicProgramId?: string;
  courseTypeEntityId?: string;
  sections?: Array<{
    id: string;
    title: string;
    description?: string;
    position?: number;
    lessons?: Array<{
      id: string;
      title: string;
      description?: string;
      lessonType: string;
      durationMinutes: number;
      position?: number;
    }>;
  }>;
  updatedAtUtc: string;
}

type Tab = 'courses' | 'sections' | 'lessons' | 'resources';

interface CourseFormData {
  title: string;
  shortDescription: string;
  fullDescription: string;
  thumbnailUrl: string;
  promotionalVideoUrl: string;
  keywords: string;
  language: string;
  price: string;
  discountPrice: string;
  durationMinutes: string;
  difficulty: CourseDifficulty;
  departmentId: string;
  categoryId: string;
  subcategoryId: string;
  academicProgramId: string;
  courseTypeId: string;
}

interface SectionFormData {
  title: string;
  description: string;
  learningObjectivesJson: string;
  completionRequirementsJson: string;
}

interface LessonFormData {
  title: string;
  description: string;
  content: string;
  videoUrl: string;
  externalUrl: string;
  resourceUrl: string;
  lessonType: LessonType;
  durationMinutes: string;
}

interface ResourceFormData {
  title: string;
  fileUrl: string;
  contentType: string;
  fileSizeBytes: string;
  isPublic: boolean;
}

export function CourseManagementPage() {
  const [tab, setTab] = useState<Tab>('courses');
  const [courses, setCourses] = useState<Course[]>([]);
  const [selectedCourse, setSelectedCourse] = useState<Course | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [showCourseForm, setShowCourseForm] = useState(false);
  const [editingCourse, setEditingCourse] = useState<Course | null>(null);

  const [courseForm, setCourseForm] = useState<CourseFormData>({
    title: '', shortDescription: '', fullDescription: '', thumbnailUrl: '', promotionalVideoUrl: '',
    keywords: '', language: 'en', price: '0', discountPrice: '', durationMinutes: '0',
difficulty: 'Beginner', departmentId: '', categoryId: '', subcategoryId: '',
    academicProgramId: '', courseTypeId: ''
  });

  const [sectionForm, setSectionForm] = useState<SectionFormData>({
    title: '', description: '', learningObjectivesJson: '', completionRequirementsJson: ''
  });

  const [lessonForm, setLessonForm] = useState<LessonFormData>({
    title: '', description: '', content: '', videoUrl: '', externalUrl: '', resourceUrl: '',
lessonType: 'VideoLecture', durationMinutes: '0'
  });

  const [resourceForm, setResourceForm] = useState<ResourceFormData>({
    title: '', fileUrl: '', contentType: '', fileSizeBytes: '0', isPublic: false
  });

  const loadCourses = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const data = await getMyCourses();
      setCourses(data);
      if (!selectedCourse && data.length > 0) {
        await loadCourseDetails(data[0].id);
      }
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load courses');
    } finally {
      setLoading(false);
    }
  }, [selectedCourse]);

  const loadCourseDetails = async (courseId: string) => {
    try {
      const course = await getCourseWithDetails(courseId);
      setSelectedCourse(course);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to load course details');
    }
  };

  useEffect(() => { void loadCourses(); }, [loadCourses]);

  const handleCourseSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setSuccess(null);
    try {
      if (editingCourse) {
        await updateCourse(editingCourse.id, courseForm);
        setSuccess('Course updated');
        setEditingCourse(null);
      } else {
        await createCourse(courseForm);
        setSuccess('Course created');
      }
      setShowCourseForm(false);
setCourseForm({ title: '', shortDescription: '', fullDescription: '', thumbnailUrl: '', promotionalVideoUrl: '', keywords: '', language: 'en', price: '0', discountPrice: '', durationMinutes: '0', difficulty: 'Beginner', departmentId: '', categoryId: '', subcategoryId: '', academicProgramId: '', courseTypeId: '' });
      await loadCourses();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to save course');
    }
  };

  const handleSectionSubmit = async (e: React.FormEvent) => {
    if (!selectedCourse) return;
    e.preventDefault();
    setError(null);
    try {
      await createSection(selectedCourse.id, sectionForm);
      setSuccess('Section created');
      setSectionForm({ title: '', description: '', learningObjectivesJson: '', completionRequirementsJson: '' });
      await loadCourseDetails(selectedCourse.id);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to create section');
    }
  };

  const handleLessonSubmit = async (e: React.FormEvent) => {
    if (!selectedCourse) return;
    e.preventDefault();
    setError(null);
    try {
      const sectionId = selectedCourse.sections?.[0]?.id;
      if (!sectionId) throw new Error('No section available');
      await createLesson(selectedCourse.id, sectionId, lessonForm);
      setSuccess('Lesson created');
      setLessonForm({ title: '', description: '', content: '', videoUrl: '', externalUrl: '', resourceUrl: '', lessonType: 'VideoLecture', durationMinutes: '0' });
      await loadCourseDetails(selectedCourse.id);
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to create lesson');
    }
  };

  const handleResourceSubmit = async (e: React.FormEvent) => {
    if (!selectedCourse) return;
    e.preventDefault();
    setError(null);
    try {
      await uploadLessonResource(selectedCourse.id, resourceForm);
      setSuccess('Resource uploaded');
      setResourceForm({ title: '', fileUrl: '', contentType: '', fileSizeBytes: '0', isPublic: false });
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to upload resource');
    }
  };

  const handleSubmitForApproval = async (courseId: string) => {
    setError(null);
    try {
      await submitCourseForApproval(courseId);
      setSuccess('Course submitted for approval');
      await loadCourses();
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Failed to submit for approval');
    }
  };

  const startNewCourse = () => {
    setEditingCourse(null);
    setCourseForm({ title: '', shortDescription: '', fullDescription: '', thumbnailUrl: '', promotionalVideoUrl: '', keywords: '', language: 'en', price: '0', discountPrice: '', durationMinutes: '0', difficulty: 'Beginner', departmentId: '', categoryId: '', subcategoryId: '', academicProgramId: '', courseTypeId: '' });
    setShowCourseForm(true);
  };

  const editCourse = (course: Course) => {
    setEditingCourse(course);
    setCourseForm({
      title: course.title, shortDescription: course.shortDescription || '', fullDescription: course.fullDescription || '',
      thumbnailUrl: course.thumbnailUrl || '', promotionalVideoUrl: course.promotionalVideoUrl || '',
      keywords: course.keywords || '', language: course.language || 'en', price: String(course.price || 0),
      discountPrice: course.discountPrice ? String(course.discountPrice) : '', durationMinutes: String(course.durationMinutes || 0),
      difficulty: course.difficulty, departmentId: course.departmentId || '', categoryId: course.categoryId || '',
      subcategoryId: course.subcategoryId || '', academicProgramId: course.academicProgramId || '', courseTypeId: course.courseTypeEntityId || ''
    });
    setShowCourseForm(true);
  };

  const tabs: { key: Tab; label: string }[] = [
    { key: 'courses', label: 'Courses' },
    { key: 'sections', label: 'Sections' },
    { key: 'lessons', label: 'Lessons' },
    { key: 'resources', label: 'Resources' }
  ];

  return (
    <main className="checkout-page">
      <div className="eyebrow">Teaching</div>
      <h1>Course Management</h1>
      <p className="admin-lead">Create and manage your courses, sections, lessons, and learning materials.</p>

      {error && <p className="catalog-error" role="alert">{error}</p>}
      {success && <p className="promo-feedback is-success" role="status">{success}</p>}

      <div className="instructor-tabs">
        {tabs.map(t => (
          <button key={t.key} type="button" className={tab === t.key ? 'active' : ''} onClick={() => setTab(t.key)}>
            {t.label}
          </button>
        ))}
      </div>

      {loading && <div className="financial-empty">Loading…</div>}

      {tab === 'courses' && (
        <>
          <div className="instructor-toolbar">
            <button className="button button-primary" type="button" onClick={startNewCourse}>Create Course</button>
          </div>

          {showCourseForm && (
            <form className="instructor-form" onSubmit={handleCourseSubmit}>
              <label className="field full-width">Title
                <input value={courseForm.title} onChange={e => setCourseForm({ ...courseForm, title: e.target.value })} required />
              </label>
              <label className="field full-width">Short Description
                <textarea value={courseForm.shortDescription} onChange={e => setCourseForm({ ...courseForm, shortDescription: e.target.value })} rows={3} />
              </label>
              <label className="field full-width">Full Description
                <textarea value={courseForm.fullDescription} onChange={e => setCourseForm({ ...courseForm, fullDescription: e.target.value })} rows={5} />
              </label>
              <label className="field">Price
                <input type="number" step="0.01" value={courseForm.price} onChange={e => setCourseForm({ ...courseForm, price: e.target.value })} />
              </label>
              <label className="field">Discount Price
                <input type="number" step="0.01" value={courseForm.discountPrice} onChange={e => setCourseForm({ ...courseForm, discountPrice: e.target.value })} />
              </label>
              <label className="field">Duration (min)
                <input type="number" value={courseForm.durationMinutes} onChange={e => setCourseForm({ ...courseForm, durationMinutes: e.target.value })} />
              </label>
              <label className="field">Difficulty
                <select value={courseForm.difficulty} onChange={e => setCourseForm({ ...courseForm, difficulty: e.target.value as CourseDifficulty })}>
                  <option value="Beginner">Beginner</option>
                  <option value="Intermediate">Intermediate</option>
                  <option value="Advanced">Advanced</option>
                </select>
              </label>
              <label className="field">Language
                <input value={courseForm.language} onChange={e => setCourseForm({ ...courseForm, language: e.target.value })} />
              </label>
              <label className="field full-width">Keywords
                <input value={courseForm.keywords} onChange={e => setCourseForm({ ...courseForm, keywords: e.target.value })} placeholder="comma separated" />
              </label>
              <label className="field full-width">Thumbnail URL
                <input value={courseForm.thumbnailUrl} onChange={e => setCourseForm({ ...courseForm, thumbnailUrl: e.target.value })} />
              </label>
              <label className="field full-width">Promotional Video URL
                <input value={courseForm.promotionalVideoUrl} onChange={e => setCourseForm({ ...courseForm, promotionalVideoUrl: e.target.value })} />
              </label>
              <div className="instructor-actions">
                <button className="button button-primary" type="submit">{editingCourse ? 'Update Course' : 'Create Course'}</button>
                <button className="button button-outline" type="button" onClick={() => { setShowCourseForm(false); setEditingCourse(null); }}>Cancel</button>
              </div>
            </form>
          )}

          {!showCourseForm && courses.length === 0 && <div className="financial-empty">No courses yet. Click "Create Course" to get started.</div>}

          {!showCourseForm && courses.length > 0 && (
            <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(350px, 1fr))', gap: '1rem' }}>
              {courses.map(course => (
                <article className="course-card" key={course.id}>
                  <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start' }}>
                    <h3>{course.title}</h3>
                    <span className={`course-badge ${course.status?.toLowerCase()}`}>{course.status}</span>
                  </div>
                  <p style={{ color: '#64748b', fontSize: '0.9rem', marginBottom: '0.75rem' }}>
                    {course.shortDescription || 'No description'}
                  </p>
                  <div className="course-meta">
                    <span className="course-badge">{course.difficulty}</span>
                    <span className="course-badge">{course.price > 0 ? `$${course.price}` : 'Free'}</span>
                    <span className="course-badge">{course.durationMinutes} min</span>
                  </div>
                  <div className="instructor-actions">
                    <button className="button button-primary" type="button" onClick={() => { editCourse(course); setShowCourseForm(true); }}>Edit</button>
                    <button className="button button-outline" type="button" onClick={() => { setSelectedCourse(course); loadCourseDetails(course.id); setTab('sections'); }}>Manage</button>
                    {course.status === 'Draft' && (
                      <button className="button button-primary" type="button" onClick={() => handleSubmitForApproval(course.id)}>Submit for Approval</button>
                    )}
                  </div>
                </article>
              ))}
            </div>
          )}
        </>
      )}

      {tab === 'sections' && selectedCourse && (
        <>
          <div className="instructor-toolbar">
            <h2>{selectedCourse.title} - Sections</h2>
          </div>

          <form className="instructor-form" onSubmit={handleSectionSubmit}>
            <label className="field full-width">Title
              <input value={sectionForm.title} onChange={e => setSectionForm({ ...sectionForm, title: e.target.value })} required />
            </label>
            <label className="field full-width">Description
              <textarea value={sectionForm.description} onChange={e => setSectionForm({ ...sectionForm, description: e.target.value })} rows={3} />
            </label>
            <label className="field full-width">Learning Objectives (JSON)
              <textarea value={sectionForm.learningObjectivesJson} onChange={e => setSectionForm({ ...sectionForm, learningObjectivesJson: e.target.value })} rows={3} placeholder='["Objective 1", "Objective 2"]' />
            </label>
            <label className="field full-width">Completion Requirements (JSON)
              <textarea value={sectionForm.completionRequirementsJson} onChange={e => setSectionForm({ ...sectionForm, completionRequirementsJson: e.target.value })} rows={3} placeholder='{"type": "all_lessons"}' />
            </label>
            <div className="instructor-actions">
              <button className="button button-primary" type="submit">Create Section</button>
            </div>
          </form>

          {selectedCourse.sections?.length === 0 && <div className="financial-empty">No sections yet.</div>}

          {selectedCourse.sections?.map((section: { id: string; title: string; description?: string; position?: number; lessons?: Array<{ id: string; title: string; description?: string; lessonType: string; durationMinutes: number; position?: number }> }) => (
            <article className="course-card" key={section.id}>
              <h3>{section.title}</h3>
              <p>{section.description || 'No description'}</p>
              <p style={{ fontSize: '0.8rem', color: '#64748b' }}>Position: {section.position} | Lessons: {section.lessons?.length || 0}</p>
            </article>
          ))}
        </>
      )}

      {tab === 'lessons' && selectedCourse && (
        <>
          <div className="instructor-toolbar">
            <h2>{selectedCourse.title} - Lessons</h2>
          </div>

          <form className="instructor-form" onSubmit={handleLessonSubmit}>
            <label className="field full-width">Title
              <input value={lessonForm.title} onChange={e => setLessonForm({ ...lessonForm, title: e.target.value })} required />
            </label>
            <label className="field">Type
              <select value={lessonForm.lessonType} onChange={e => setLessonForm({ ...lessonForm, lessonType: e.target.value as LessonType })}>
                <option value="VideoLecture">Video Lecture</option>
                <option value="Reading">Reading</option>
                <option value="Quiz">Quiz</option>
                <option value="Assignment">Assignment</option>
                <option value="LiveSession">Live Session</option>
              </select>
            </label>
            <label className="field">Duration (min)
              <input type="number" value={lessonForm.durationMinutes} onChange={e => setLessonForm({ ...lessonForm, durationMinutes: e.target.value })} />
            </label>
            <label className="field full-width">Description
              <textarea value={lessonForm.description} onChange={e => setLessonForm({ ...lessonForm, description: e.target.value })} rows={3} />
            </label>
            <label className="field full-width">Content
              <textarea value={lessonForm.content} onChange={e => setLessonForm({ ...lessonForm, content: e.target.value })} rows={5} />
            </label>
            <label className="field full-width">Video URL
              <input value={lessonForm.videoUrl} onChange={e => setLessonForm({ ...lessonForm, videoUrl: e.target.value })} />
            </label>
            <label className="field full-width">External URL
              <input value={lessonForm.externalUrl} onChange={e => setLessonForm({ ...lessonForm, externalUrl: e.target.value })} />
            </label>
            <label className="field full-width">Resource URL
              <input value={lessonForm.resourceUrl} onChange={e => setLessonForm({ ...lessonForm, resourceUrl: e.target.value })} />
            </label>
            <div className="instructor-actions">
              <button className="button button-primary" type="submit">Create Lesson</button>
            </div>
          </form>

          {selectedCourse.sections?.flatMap(s => s.lessons || []).length === 0 && <div className="financial-empty">No lessons yet.</div>}

          {selectedCourse.sections?.flatMap(s => s.lessons || []).map(lesson => (
            <article className="course-card" key={lesson.id}>
              <h3>{lesson.title}</h3>
              <p>{lesson.description || 'No description'}</p>
              <div className="course-meta">
                <span className="course-badge">{lesson.lessonType}</span>
                <span className="course-badge">{lesson.durationMinutes} min</span>
              </div>
            </article>
          ))}
        </>
      )}

      {tab === 'resources' && selectedCourse && (
        <>
          <div className="instructor-toolbar">
            <h2>{selectedCourse.title} - Resources</h2>
          </div>

          <form className="instructor-form" onSubmit={handleResourceSubmit}>
            <label className="field full-width">Title
              <input value={resourceForm.title} onChange={e => setResourceForm({ ...resourceForm, title: e.target.value })} required />
            </label>
            <label className="field full-width">File URL
              <input value={resourceForm.fileUrl} onChange={e => setResourceForm({ ...resourceForm, fileUrl: e.target.value })} required />
            </label>
            <label className="field">Content Type
              <input value={resourceForm.contentType} onChange={e => setResourceForm({ ...resourceForm, contentType: e.target.value })} />
            </label>
            <label className="field">File Size (bytes)
              <input type="number" value={resourceForm.fileSizeBytes} onChange={e => setResourceForm({ ...resourceForm, fileSizeBytes: e.target.value })} />
            </label>
            <label className="checkbox-field full-width">
              <input type="checkbox" checked={resourceForm.isPublic} onChange={e => setResourceForm({ ...resourceForm, isPublic: e.target.checked })} />
              Public
            </label>
            <div className="instructor-actions">
              <button className="button button-primary" type="submit">Upload Resource</button>
            </div>
          </form>
        </>
      )}

      {(!selectedCourse && tab !== 'courses') && <div className="financial-empty">Select a course first to manage its {tab}.</div>}
    </main>
  );
}