import { apiRequest } from '../../services/api';

export type InstructorApplicationStatus = 'Pending' | 'UnderReview' | 'Approved' | 'Rejected' | 'RequiresChanges';
export type InstructorStatus = 'Active' | 'Inactive' | 'Suspended' | 'OnLeave';
export type RevenueShareType = 'FixedAmount' | 'Percentage';
export type PayoutStatus = 'Pending' | 'Processing' | 'Completed' | 'Failed' | 'Cancelled';
export type LiveClassStatus = 'Scheduled' | 'Live' | 'Completed' | 'Cancelled' | 'Recording';
export type AnnouncementType = 'General' | 'Assignment' | 'Exam' | 'ScheduleChange' | 'Important';

export interface InstructorApplication {
  id: string;
  userId: string | null;
  firstName: string;
  lastName: string;
  email: string;
  phoneNumber: string;
  credentialsSummary: string;
  educationJson: string | null;
  experienceJson: string | null;
  certificationsJson: string | null;
  specializationsJson: string | null;
  teachingPhilosophy: string | null;
  portfolioUrl: string | null;
  linkedInUrl: string | null;
  researchGateUrl: string | null;
  googleScholarUrl: string | null;
  status: InstructorApplicationStatus;
  reviewNotes: string | null;
  reviewedByUserId: string | null;
  reviewedAtUtc: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface InstructorProfile {
  id: string;
  userId: string;
  name: string;
  slug: string;
  headline: string;
  bio: string;
  shortIntroduction?: string | null;
  shortIntroductionFa?: string | null;
  shortIntroductionPs?: string | null;
  bioFa?: string | null;
  bioPs?: string | null;
  avatarUrl: string | null;
  coverImageUrl?: string | null;
  department: string;
  professionalTitle?: string | null;
  currentAcademicPosition?: string | null;
  professionalDesignation?: string | null;
  primarySpecialization?: string | null;
  secondarySpecializationsJson?: string | null;
  currentInstitution?: string | null;
  countryOfPractice?: string | null;
  yearsOfExperience?: number | null;
  professionalMission?: string | null;
  careerOverview?: string | null;
  clinicalInterestsJson?: string | null;
  academicInterestsJson?: string | null;
  researchInterestsJson?: string | null;
  publicationState?: string;
  specialtiesJson: string | null;
  educationJson: string | null;
  experienceJson: string | null;
  certificationsJson: string | null;
  teachingPhilosophy: string | null;
  portfolioUrl: string | null;
  linkedInUrl: string | null;
  researchGateUrl: string | null;
  googleScholarUrl: string | null;
  websiteUrl: string | null;
  languagesJson: string | null;
  officeHoursJson: string | null;
  status: InstructorStatus;
  isPublished: boolean;
  isVerified?: boolean;
  acceptsStudents: boolean;
  revenueShareType: RevenueShareType;
  revenueShareValue: number;
  revenueShareCurrency: string;
  sortOrder: number;
  createdAtUtc: string;
  updatedAtUtc: string;
  courseAssignments: InstructorCourseAssignment[];
  teachingExperiences?: InstructorTeachingExperience[];
  publications?: InstructorPublication[];
  earnings: InstructorEarnings[];
  payouts: InstructorPayout[];
}

export interface InstructorPublication {
  id: string;
  title: string;
  publicationType: string;
  authorList: string | null;
  publicationDateUtc: string | null;
  journalOrPublisher: string | null;
  volume: string | null;
  issue: string | null;
  pageRange: string | null;
  doi: string | null;
  pmid: string | null;
  abstract: string | null;
  externalUrl: string | null;
  status: string;
  isPublic: boolean;
}

export interface InstructorPublicationInput {
  title: string;
  publicationType: string;
  authorList?: string | null;
  publicationDateUtc?: string | null;
  journalOrPublisher?: string | null;
  volume?: string | null;
  issue?: string | null;
  pageRange?: string | null;
  doi?: string | null;
  pmid?: string | null;
  abstract?: string | null;
  externalUrl?: string | null;
}

export interface InstructorTeachingExperience {
  id: string;
  institution: string;
  subject: string | null;
  position: string | null;
  teachingLevel: string | null;
  format: string | null;
  startDateUtc: string | null;
  endDateUtc: string | null;
  courseOrProgram: string | null;
  description: string | null;
  status: string;
  isPublic: boolean;
}

export interface InstructorTeachingExperienceInput {
  institution: string;
  subject?: string | null;
  position?: string | null;
  teachingLevel?: string | null;
  format?: string | null;
  startDateUtc?: string | null;
  endDateUtc?: string | null;
  courseOrProgram?: string | null;
  description?: string | null;
}

export interface InstructorProfileUpdateRequest {
  name: string;
  headline: string;
  bio: string;
  shortIntroduction?: string;
  shortIntroductionFa?: string;
  shortIntroductionPs?: string;
  bioFa?: string;
  bioPs?: string;
  avatarUrl: string;
  department: string;
  professionalTitle?: string;
  currentAcademicPosition?: string;
  professionalDesignation?: string;
  primarySpecialization?: string;
  secondarySpecializationsJson?: string;
  currentInstitution?: string;
  professionalMission?: string;
  careerOverview?: string;
  clinicalInterestsJson?: string;
  academicInterestsJson?: string;
  researchInterestsJson?: string;
  yearsOfExperience?: number | null;
  countryOfPractice?: string;
  specialtiesJson: string;
  educationJson: string;
  experienceJson: string;
  certificationsJson: string;
  teachingPhilosophy: string;
  portfolioUrl: string;
  linkedInUrl: string;
  researchGateUrl: string;
  googleScholarUrl: string;
  websiteUrl: string;
  languagesJson: string;
  officeHoursJson: string;
  acceptsStudents?: boolean;
  revenueShareValue?: number;
}

export interface InstructorCourseAssignment {
  id: string;
  instructorProfileId: string;
  courseId: string;
  role: string;
  canManageContent: boolean;
  canManageStudents: boolean;
  canGrade: boolean;
  canViewAnalytics: boolean;
  assignedAtUtc: string;
  assignedByUserId: string | null;
}

export interface InstructorEarnings {
  id: string;
  instructorProfileId: string;
  courseId: string;
  paymentOrderId: string;
  grossAmount: number;
  instructorShare: number;
  platformFee: number;
  currency: string;
  earnedAtUtc: string;
  createdAtUtc: string;
  payoutId: string | null;
}

export interface InstructorPayout {
  id: string;
  instructorProfileId: string;
  amount: number;
  currency: string;
  status: PayoutStatus;
  paymentReference: string | null;
  notes: string | null;
  requestedAtUtc: string;
  processedAtUtc: string | null;
  completedAtUtc: string | null;
  earnings: InstructorEarnings[];
}

export interface LiveClass {
  id: string;
  courseId: string;
  sectionId: string | null;
  instructorProfileId: string;
  title: string;
  description: string | null;
  scheduledAtUtc: string;
  startedAtUtc: string | null;
  endedAtUtc: string | null;
  durationMinutes: number;
  status: LiveClassStatus;
  maxAttendees: number;
  meetingUrl: string | null;
  meetingPassword: string | null;
  recordingUrl: string | null;
  recordingPassword: string | null;
  isRecorded: boolean;
  timeZone: string;
  provider: 'Zoom' | 'MicrosoftTeams' | 'GoogleMeet' | 'WebRtc';
  providerMeetingId: string | null;
  accessPolicy: 'Enrolled' | 'Public' | 'InviteOnly';
  joinInstructions: string | null;
  recurrenceRule: string | null;
  recurrenceParentId: string | null;
  reminderMinutes: number | null;
  reminderSent: boolean;
  recordingRetentionDays: number | null;
  isProvisioned: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
  attendees: LiveClassAttendee[];
}

export interface LiveClassRecording {
  id: string;
  liveClassId: string;
  url: string | null;
  password: string | null;
  durationSeconds: number;
  retentionUntilUtc: string | null;
  createdAtUtc: string;
}

export interface LiveClassAttendee {
  id: string;
  liveClassId: string;
  studentUserId: string;
  joinedAtUtc: string;
  leftAtUtc: string | null;
  durationSeconds: number;
  completed: boolean;
  student?: { firstName: string; lastName: string; email: string } | null;
  liveClass?: { title: string } | null;
  status?: string;
}

export interface LiveClassRegistration {
  id: string;
  liveClassId: string;
  studentUserId: string;
  registeredAtUtc: string;
  reminderSentAtUtc: string | null;
  student?: { firstName: string; lastName: string; email: string } | null;
}

export interface Announcement {
  id: string;
  courseId: string;
  sectionId: string | null;
  instructorProfileId: string;
  title: string;
  content: string;
  type: AnnouncementType;
  isPinned: boolean;
  sendEmail: boolean;
  publishedAtUtc: string;
  expiresAtUtc: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface InstructorResource {
  id: string;
  instructorProfileId: string;
  courseId: string;
  sectionId: string | null;
  lessonId: string | null;
  title: string;
  description: string | null;
  fileUrl: string;
  contentType: string;
  fileSizeBytes: number;
  isPublic: boolean;
  downloadCount: number;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface InstructorDashboardData {
  instructorProfileId: string;
  fromDate: string;
  toDate: string;
  totalCourses: number;
  publishedCourses: number;
  draftCourses: number;
  pendingApprovals: number;
  totalEnrolledStudents: number;
  activeStudents: number;
  completionRate: number;
  averageRating: number;
  assignmentSubmissions: number;
  pendingGrading: number;
  upcomingLiveClasses: number;
  totalEarnings: number;
  pendingEarnings: number;
  earningsByDay: DailyEarnings[];
  topCourses: CourseEarningsSummary[];
}

export interface DailyEarnings {
  date: string;
  earnings: number;
}

export interface CourseEarningsSummary {
  courseId: string;
  courseTitle: string;
  enrolledStudents: number;
  completionRate: number;
  averageRating: number;
  earnings: number;
}

export interface InstructorStudentDto {
  studentId: string;
  studentName: string;
  studentEmail: string;
  enrollmentId: string;
  enrollmentDate: string;
  enrollmentStatus: string;
  progressPercent: number;
  completedLessons: number;
  totalLessons: number;
  averageGrade: number | null;
  gradeCompletionStatus: string | null;
  lastActivityAt: string | null;
}

export interface InstructorStudentDetailDto {
  studentId: string;
  studentName: string;
  studentEmail: string;
  enrollmentId: string;
  enrollmentDate: string;
  enrollmentStatus: string;
  enrollmentMethod: string;
  amountPaid: number;
  currency: string;
  progress: StudentProgressDetail;
  grades: StudentGradeDetail[];
  submissions: StudentSubmissionDetail[];
  liveClassAttendance: LiveClassAttendanceDetail[];
  lastActivityAt: string | null;
}

export interface StudentProgressDetail {
  totalLessons: number;
  completedLessons: number;
  overallProgress: number;
  averageWatchedPercent: number;
  lessons: LessonProgressDetail[];
}

export interface LessonProgressDetail {
  lessonId: string;
  lessonTitle: string;
  isCompleted: boolean;
  watchedPercent: number;
  lastAccessedAt: string | null;
}

export interface StudentGradeDetail {
  courseId: string;
  courseTitle: string;
  finalPercentage: number;
  letterGrade: string | null;
  gpaPoints: number | null;
  gradeCompletionStatus: string;
  manualAdjustment: number | null;
}

export interface StudentSubmissionDetail {
  assignmentId: string;
  assignmentTitle: string;
  submittedAt: string;
  status: string;
  score: number | null;
  maxScore: number;
  feedback: string | null;
}

export interface LiveClassAttendanceDetail {
  liveClassId: string;
  liveClassTitle: string;
  scheduledAt: string;
  joinedAt: string;
  leftAt: string | null;
  durationMinutes: number;
  completed: boolean;
}

export interface InstructorCourseStudentSummary {
  courseId: string;
  courseTitle: string;
  totalStudents: number;
  activeStudents: number;
  completedStudents: number;
  averageProgress: number;
  averageGrade: number;
}

export interface EarningsSummary {
  instructorProfileId: string;
  fromDate: string;
  toDate: string;
  totalEarnings: number;
  pendingEarnings: number;
  paidEarnings: number;
  earningsByCourse: CourseEarningsSummary[];
  earningsByDay: DailyEarnings[];
}

export interface PayoutRequestInput {
  earningIds: string[] | null;
  notes: string | null;
}

export interface PayoutProcessInput {
  approve: boolean;
  notes: string | null;
  paymentReference: string | null;
}

export interface PayoutFilter {
  status: PayoutStatus | null;
  fromDate: string | null;
  toDate: string | null;
  page: number;
  pageSize: number;
}

// Quiz types
export interface QuestionBankOption {
  id: string;
  text: string;
  isCorrect: boolean;
  explanation: string | null;
  imageUrl: string | null;
  matchText: string | null;
  orderIndex: number;
  position: number;
}

export interface InstructorQuiz {
  id: string;
  title: string;
  description: string;
  instructions: string;
  sectionId: string | null;
  sectionTitle: string | null;
  lessonId: string | null;
  lessonTitle: string | null;
  passingScorePercent: number;
  maximumAttempts: number;
  timeLimitMinutes: number | null;
  randomizeQuestions: boolean;
  randomizeAnswers: boolean;
  availableFromUtc: string | null;
  availableUntilUtc: string | null;
  resultVisibility: string;
  gradingMode: string;
  allowPartialMarks: boolean;
  allowNegativeMarking: boolean;
  negativeMarkPenaltyPercent: number;
  requireAllQuestions: boolean;
  showCorrectAnswers: boolean;
  showExplanations: boolean;
  questionCount: number;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface InstructorQuizDetail {
  id: string;
  title: string;
  description: string;
  instructions: string;
  sectionId: string | null;
  sectionTitle: string | null;
  lessonId: string | null;
  lessonTitle: string | null;
  passingScorePercent: number;
  maximumAttempts: number;
  timeLimitMinutes: number | null;
  randomizeQuestions: boolean;
  randomizeAnswers: boolean;
  availableFromUtc: string | null;
  availableUntilUtc: string | null;
  resultVisibility: string;
  gradingMode: string;
  allowPartialMarks: boolean;
  allowNegativeMarking: boolean;
  negativeMarkPenaltyPercent: number;
  requireAllQuestions: boolean;
  showCorrectAnswers: boolean;
  showExplanations: boolean;
  questionCount: number;
  questions: InstructorQuizQuestion[];
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface InstructorQuizQuestion {
  id: string;
  position: number;
  marks: number;
  negativeMarks: number;
  questionBankQuestionId: string;
  prompt: string;
  type: string;
  difficulty: string;
  options: QuestionBankOption[];
}

// Question Bank types
export interface InstructorQuestionCategory {
  id: string;
  name: string;
  description: string;
  iconUrl: string;
  position: number;
  isActive: boolean;
}

export interface InstructorQuestionTopic {
  id: string;
  categoryId: string;
  categoryName: string;
  name: string;
  description: string;
  position: number;
  isActive: boolean;
}

export interface InstructorQuestionTag {
  id: string;
  name: string;
  color: string;
}

export interface InstructorQuestion {
  id: string;
  categoryId: string | null;
  categoryName: string | null;
  topicId: string | null;
  topicName: string | null;
  type: string;
  difficulty: string;
  prompt: string;
  explanation: string;
  reference: string | null;
  imageUrl: string | null;
  marks: number;
  negativeMarks: number | null;
  estimatedTimeSeconds: number;
  version: number;
  isActive: boolean;
  isApproved: boolean;
  options: QuestionBankOption[];
  tags: InstructorQuestionTag[];
  createdAtUtc: string;
  updatedAtUtc: string;
}

// Exam types
export interface InstructorExam {
  id: string;
  title: string;
  description: string;
  instructions: string;
  sectionId: string | null;
  sectionTitle: string | null;
  lessonId: string | null;
  lessonTitle: string | null;
  passingScorePercent: number;
  maximumAttempts: number;
  timeLimitMinutes: number | null;
  randomizeQuestions: boolean;
  randomizeAnswers: boolean;
  availableFromUtc: string | null;
  availableUntilUtc: string | null;
  resultVisibility: string;
  gradingMode: string;
  allowPartialMarks: boolean;
  allowNegativeMarking: boolean;
  negativeMarkPenaltyPercent: number;
  requireAllQuestions: boolean;
  showCorrectAnswers: boolean;
  showExplanations: boolean;
  questionCount: number;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface InstructorExamDetail {
  id: string;
  title: string;
  description: string;
  instructions: string;
  sectionId: string | null;
  sectionTitle: string | null;
  lessonId: string | null;
  lessonTitle: string | null;
  passingScorePercent: number;
  maximumAttempts: number;
  timeLimitMinutes: number | null;
  randomizeQuestions: boolean;
  randomizeAnswers: boolean;
  availableFromUtc: string | null;
  availableUntilUtc: string | null;
  resultVisibility: string;
  gradingMode: string;
  allowPartialMarks: boolean;
  allowNegativeMarking: boolean;
  negativeMarkPenaltyPercent: number;
  requireAllQuestions: boolean;
  showCorrectAnswers: boolean;
  showExplanations: boolean;
  questionCount: number;
  questions: InstructorExamQuestion[];
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface InstructorExamQuestion {
  id: string;
  position: number;
  marks: number;
  negativeMarks: number;
  questionBankQuestionId: string;
  prompt: string;
  type: string;
  difficulty: string;
  options: QuestionBankOption[];
}

// Discussion types
export interface InstructorDiscussionPost {
  id: string;
  title: string;
  content: string;
  sectionId: string | null;
  lessonId: string | null;
  studentUserId: string;
  studentName: string;
  studentEmail: string;
  isPinned: boolean;
  isResolved: boolean;
  replyCount: number;
  createdAtUtc: string;
  updatedAtUtc: string;
  lastReplyAtUtc: string | null;
}

export interface InstructorDiscussionReply {
  id: string;
  content: string;
  studentUserId: string;
  studentName: string;
  studentEmail: string;
  isInstructorReply: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface InstructorDiscussionDetail {
  id: string;
  title: string;
  content: string;
  sectionId: string | null;
  lessonId: string | null;
  studentUserId: string;
  studentName: string;
  studentEmail: string;
  isPinned: boolean;
  isResolved: boolean;
  createdAtUtc: string;
  updatedAtUtc: string;
  replies: InstructorDiscussionReply[];
}

const base = '/instructor';

function queryString(obj: Record<string, unknown>): string {
  const params = new URLSearchParams();
  Object.entries(obj).forEach(([key, value]) => {
    if (value !== undefined && value !== null && value !== '') params.set(key, String(value));
  });
  return params.toString();
}

export async function getInstructorDashboard(from?: string, to?: string) {
  const params = new URLSearchParams();
  if (from) params.set('from', from);
  if (to) params.set('to', to);
  return apiRequest<InstructorDashboardData>(`${base}/dashboard?${params.toString()}`);
}

export async function getMyCourses() {
  return apiRequest<any[]>(`${base}/courses`);
}

export async function getCourseWithDetails(courseId: string) {
  return apiRequest<any>(`${base}/courses/${courseId}`);
}

export async function createCourse(input: any) {
  return apiRequest<any>(`${base}/courses`, { method: 'POST', body: JSON.stringify(input) });
}

export async function updateCourse(courseId: string, input: any) {
  return apiRequest<any>(`${base}/courses/${courseId}`, { method: 'PUT', body: JSON.stringify(input) });
}

export async function submitCourseForApproval(courseId: string) {
  return apiRequest<{ id: string }>(`${base}/courses/${courseId}/submit`, { method: 'POST' });
}

export async function createSection(courseId: string, input: any) {
  return apiRequest<any>(`${base}/courses/${courseId}/sections`, { method: 'POST', body: JSON.stringify(input) });
}

export async function updateSection(sectionId: string, input: any) {
  return apiRequest<any>(`${base}/sections/${sectionId}`, { method: 'PUT', body: JSON.stringify(input) });
}

export async function createLesson(courseId: string, sectionId: string, input: any) {
  return apiRequest<any>(`${base}/courses/${courseId}/sections/${sectionId}/lessons`, { method: 'POST', body: JSON.stringify(input) });
}

export async function updateLesson(lessonId: string, input: any) {
  return apiRequest<any>(`${base}/lessons/${lessonId}`, { method: 'PUT', body: JSON.stringify(input) });
}

export async function uploadLessonResource(lessonId: string, input: any) {
  return apiRequest<any>(`${base}/lessons/${lessonId}/resources`, { method: 'POST', body: JSON.stringify(input) });
}

export async function getEnrolledStudents(courseId: string, filter: any) {
  return apiRequest<{ items: InstructorStudentDto[]; total: number; page: number; pageSize: number }>(
    `${base}/courses/${courseId}/students?${queryString(filter)}`
  );
}

export async function getStudentDetail(courseId: string, studentId: string) {
  return apiRequest<InstructorStudentDetailDto>(`${base}/courses/${courseId}/students/${studentId}`);
}

export async function getAllCoursesStudentSummary() {
  return apiRequest<InstructorCourseStudentSummary[]>(`${base}/courses/students/summary`);
}

export async function getAnnouncements(courseId: string) {
  return apiRequest<Announcement[]>(`${base}/courses/${courseId}/announcements`);
}

export async function createAnnouncement(courseId: string, input: any) {
  return apiRequest<Announcement>(`${base}/courses/${courseId}/announcements`, { method: 'POST', body: JSON.stringify(input) });
}

export async function updateAnnouncement(courseId: string, announcementId: string, input: any) {
  return apiRequest<Announcement>(`${base}/courses/${courseId}/announcements/${announcementId}`, { method: 'PUT', body: JSON.stringify(input) });
}

export async function deleteAnnouncement(courseId: string, announcementId: string) {
  return apiRequest<void>(`${base}/courses/${courseId}/announcements/${announcementId}`, { method: 'DELETE' });
}

export async function getLiveClasses(courseId: string) {
  return apiRequest<LiveClass[]>(`${base}/courses/${courseId}/live-classes`);
}

export async function getUpcomingLiveClasses() {
  return apiRequest<LiveClass[]>(`${base}/courses/live-classes/upcoming`);
}

export async function createLiveClass(courseId: string, input: any) {
  return apiRequest<LiveClass>(`${base}/courses/${courseId}/live-classes`, { method: 'POST', body: JSON.stringify(input) });
}

export async function updateLiveClass(courseId: string, liveClassId: string, input: any) {
  return apiRequest<LiveClass>(`${base}/courses/${courseId}/live-classes/${liveClassId}`, { method: 'PUT', body: JSON.stringify(input) });
}

export async function startLiveClass(courseId: string, liveClassId: string) {
  return apiRequest<LiveClass>(`${base}/courses/${courseId}/live-classes/${liveClassId}/start`, { method: 'POST' });
}

export async function endLiveClass(courseId: string, liveClassId: string) {
  return apiRequest<LiveClass>(`${base}/courses/${courseId}/live-classes/${liveClassId}/end`, { method: 'POST' });
}

export async function cancelLiveClass(courseId: string, liveClassId: string) {
  return apiRequest<LiveClass>(`${base}/courses/${courseId}/live-classes/${liveClassId}/cancel`, { method: 'POST' });
}

export async function deleteLiveClass(courseId: string, liveClassId: string) {
  return apiRequest<void>(`${base}/courses/${courseId}/live-classes/${liveClassId}`, { method: 'DELETE' });
}

export async function getLiveClassAttendees(courseId: string, liveClassId: string) {
  return apiRequest<LiveClassAttendee[]>(`${base}/courses/${courseId}/live-classes/${liveClassId}/attendees`);
}

export async function getLiveClassRegistrations(courseId: string, liveClassId: string) {
  return apiRequest<LiveClassRegistration[]>(`${base}/courses/${courseId}/live-classes/${liveClassId}/registrations`);
}

export async function rescheduleLiveClass(courseId: string, liveClassId: string, newStartUtc: string) {
  return apiRequest<LiveClass>(`${base}/courses/${courseId}/live-classes/${liveClassId}/reschedule`, {
    method: 'POST',
    body: JSON.stringify({ newStartUtc })
  });
}

export async function addLiveClassRecording(courseId: string, liveClassId: string, input: { url?: string | null; password?: string | null; durationSeconds: number }) {
  return apiRequest<LiveClassRecording>(`${base}/courses/${courseId}/live-classes/${liveClassId}/recordings`, {
    method: 'POST',
    body: JSON.stringify(input)
  });
}

export async function getLiveClassRecordings(courseId: string, liveClassId: string) {
  return apiRequest<LiveClassRecording[]>(`${base}/courses/${courseId}/live-classes/${liveClassId}/recordings`);
}

// ---- Student-facing live classes ----
export async function getStudentUpcomingLiveClasses() {
  return apiRequest<LiveClass[]>('/api/v1/live-classes/upcoming');
}

export async function getStudentLiveClass(id: string) {
  return apiRequest<LiveClass>(`/api/v1/live-classes/${id}`);
}

export async function registerForLiveClass(id: string) {
  return apiRequest<{ id: string }>(`/api/v1/live-classes/${id}/register`, { method: 'POST' });
}

export async function joinLiveClass(id: string) {
  return apiRequest<LiveClassAttendee>(`/api/v1/live-classes/${id}/join`, { method: 'POST' });
}

export async function leaveLiveClass(id: string) {
  return apiRequest<{ id: string }>(`/api/v1/live-classes/${id}/leave`, { method: 'POST' });
}

export async function getStudentLiveClassRecordings(id: string) {
  return apiRequest<LiveClassRecording[]>(`/api/v1/live-classes/${id}/recordings`);
}

export async function getStudentAttendanceHistory() {
  return apiRequest<LiveClassAttendee[]>('/api/v1/live-classes/attendance/history');
}

export async function getResources(courseId: string) {
  return apiRequest<InstructorResource[]>(`${base}/courses/${courseId}/resources`);
}

export async function createResource(courseId: string, input: any) {
  return apiRequest<InstructorResource>(`${base}/courses/${courseId}/resources`, { method: 'POST', body: JSON.stringify(input) });
}

export async function updateResource(courseId: string, resourceId: string, input: any) {
  return apiRequest<InstructorResource>(`${base}/courses/${courseId}/resources/${resourceId}`, { method: 'PUT', body: JSON.stringify(input) });
}

export async function deleteResource(courseId: string, resourceId: string) {
  return apiRequest<void>(`${base}/courses/${courseId}/resources/${resourceId}`, { method: 'DELETE' });
}

export async function recordResourceDownload(resourceId: string) {
  return apiRequest<void>(`${base}/courses/resources/${resourceId}/download`, { method: 'POST' });
}

export async function getInstructorAssignmentDashboard() {
  return apiRequest<InstructorAssignmentDashboard>('/instructor/assignments/dashboard');
}

export async function getInstructorCommunicationDashboard() {
  return apiRequest<InstructorCommunicationDashboard>('/instructor/communications/dashboard');
}

export async function getInstructorCommunityDashboard() {
  return apiRequest<InstructorCommunityDashboard>('/instructor/community/dashboard');
}

export async function getInstructorProfile() {
  return apiRequest<InstructorProfile>(`${base}/profile`);
}

export interface PublicInstructorLanguage { name: string; proficiency: string; isTeachingLanguage: boolean; isVerified: boolean; }
export interface PublicInstructorPublication { id: string; title: string; publicationType: string; authorList: string | null; publicationDateUtc: string | null; journalOrPublisher: string | null; volume: string | null; issue: string | null; pageRange: string | null; doi: string | null; pmid: string | null; abstract: string | null; externalUrl: string | null; }
export interface PublicInstructorAchievement { id: string; title: string; category: string | null; issuingOrganization: string | null; achievementDateUtc: string | null; description: string | null; isAcademyIssued: boolean; }
export interface PublicInstructorTeachingExperience { id: string; institution: string; subject: string | null; position: string | null; teachingLevel: string | null; format: string | null; startDateUtc: string | null; endDateUtc: string | null; courseOrProgram: string | null; description: string | null; }
export interface PublicInstructorCourse { id: string; title: string; slug: string; shortDescription: string | null; thumbnailUrl: string | null; department: string; difficulty: string; language: string; durationMinutes: number; price: number; discountPrice: number | null; enrollmentCount: number; averageRating: number | null; }
export interface PublicInstructorProfile {
  slug: string; name: string; professionalDesignation: string | null; headline: string; shortIntroduction: string | null; bio: string; avatarUrl: string | null; coverImageUrl: string | null; department: string; primarySpecialization: string | null; professionalMission: string | null; careerOverview: string | null; teachingPhilosophy: string | null; isVerified: boolean; verifiedAtUtc: string | null; specialtiesJson: string | null; educationJson: string | null; experienceJson: string | null; languages: PublicInstructorLanguage[]; publicationCount: number; publications: PublicInstructorPublication[]; achievements: PublicInstructorAchievement[]; teachingExperiences: PublicInstructorTeachingExperience[]; courses: PublicInstructorCourse[];
}

export async function getPublicInstructorProfile(slug: string) {
  return apiRequest<PublicInstructorProfile>(`${base}/profile/public/${slug}`);
}

export async function updateInstructorProfile(input: InstructorProfileUpdateRequest) {
  return apiRequest<InstructorProfile>(`${base}/profile`, { method: 'PUT', body: JSON.stringify(input) });
}

export async function addInstructorPublication(input: InstructorPublicationInput) {
  return apiRequest<InstructorPublication>(`${base}/profile/publications`, { method: 'POST', body: JSON.stringify(input) });
}

export async function updateInstructorPublication(id: string, input: InstructorPublicationInput) {
  return apiRequest<InstructorPublication>(`${base}/profile/publications/${id}`, { method: 'PUT', body: JSON.stringify(input) });
}

export async function deleteInstructorPublication(id: string) {
  return apiRequest<void>(`${base}/profile/publications/${id}`, { method: 'DELETE' });
}

export async function addInstructorTeachingExperience(input: InstructorTeachingExperienceInput) {
  return apiRequest<InstructorTeachingExperience>(`${base}/profile/teaching-experience`, { method: 'POST', body: JSON.stringify(input) });
}

export async function updateInstructorTeachingExperience(id: string, input: InstructorTeachingExperienceInput) {
  return apiRequest<InstructorTeachingExperience>(`${base}/profile/teaching-experience/${id}`, { method: 'PUT', body: JSON.stringify(input) });
}

export async function deleteInstructorTeachingExperience(id: string) {
  return apiRequest<void>(`${base}/profile/teaching-experience/${id}`, { method: 'DELETE' });
}

export async function uploadInstructorProfileImage(file: File) {
  const form = new FormData();
  form.append('file', file);
  return apiRequest<{ avatarUrl: string }>(`${base}/profile/image`, { method: 'POST', body: form });
}

export async function removeInstructorProfileImage() {
  return apiRequest<void>(`${base}/profile/image`, { method: 'DELETE' });
}


export async function uploadInstructorProfileCover(file: File) {
  const form = new FormData();
  form.append('file', file);
  return apiRequest<{ coverImageUrl: string }>(`${base}/profile/cover`, { method: 'POST', body: form });
}

export async function removeInstructorProfileCover() {
  return apiRequest<void>(`${base}/profile/cover`, { method: 'DELETE' });
}

export interface InstructorProfileCompletion {
  percentage: number;
  publicationState: string;
  isVerified: boolean;
  verificationNotes: string | null;
  missing: string[];
  checks: { name: string; complete: boolean }[];
}

export async function getInstructorProfileCompletion() {
  return apiRequest<InstructorProfileCompletion>(`${base}/profile/completion`);
}

export interface InstructorProfileVerification {
  id: string;
  instructorProfileId: string;
  verificationCategory: string;
  claimedValue: string;
  supportingDocumentUrl: string | null;
  notes: string | null;
  status: string;
  reviewedByUserId: string | null;
  reviewedAtUtc: string | null;
  reviewNotes: string | null;
  submittedAtUtc: string;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export async function getInstructorProfileVerifications() {
  return apiRequest<InstructorProfileVerification[]>(`${base}/profile/verification`);
}

export async function createInstructorProfileVerification(input: { verificationCategory: string; claimedValue: string; supportingDocumentUrl?: string | null; notes?: string | null }) {
  return apiRequest<InstructorProfileVerification>(`${base}/profile/verification`, { method: 'POST', body: JSON.stringify(input) });
}

export async function updateInstructorProfileVerification(id: string, input: { verificationCategory: string; claimedValue: string; supportingDocumentUrl?: string | null; notes?: string | null }) {
  return apiRequest<InstructorProfileVerification>(`${base}/profile/verification/${id}`, { method: 'PUT', body: JSON.stringify(input) });
}

export async function deleteInstructorProfileVerification(id: string) {
  return apiRequest<void>(`${base}/profile/verification/${id}`, { method: 'DELETE' });
}

export async function getInstructorProfileVisibility() {
  return apiRequest<{ publicVisibilityJson: string | null; publicationState: string; isPublished: boolean }>(`${base}/profile/visibility`);
}

export async function updateInstructorProfileVisibility(visibilityJson: string) {
  return apiRequest<{ publicVisibilityJson: string | null }>(`${base}/profile/visibility`, { method: 'PUT', body: JSON.stringify({ visibilityJson }) });
}

export async function submitInstructorProfileForReview() {
  return apiRequest<InstructorProfile>(`${base}/profile/submit-for-review`, { method: 'POST' });
}


export async function getEarnings(filter: any) {
  return apiRequest<{ items: InstructorEarnings[]; total: number; page: number; pageSize: number }>(
    `${base}/earnings?${queryString(filter)}`
  );
}

export async function getEarningsSummary(from?: string, to?: string) {
  const params = new URLSearchParams();
  if (from) params.set('from', from);
  if (to) params.set('to', to);
  return apiRequest<EarningsSummary>(`${base}/earnings/summary?${params.toString()}`);
}

export async function requestPayout(input: PayoutRequestInput) {
  return apiRequest<InstructorPayout>(`${base}/earnings/payouts`, { method: 'POST', body: JSON.stringify(input) });
}

export async function getPayouts(filter: PayoutFilter) {
  const params = new URLSearchParams();
  if (filter.status) params.set('status', filter.status);
  if (filter.fromDate) params.set('fromDate', filter.fromDate);
  if (filter.toDate) params.set('toDate', filter.toDate);
  if (filter.page) params.set('page', String(filter.page));
  if (filter.pageSize) params.set('pageSize', String(filter.pageSize));
  return apiRequest<InstructorPayout[]>(`${base}/earnings/payouts?${params.toString()}`);
}

// Quiz endpoints
export async function getInstructorQuizzes(courseId: string, filter: any) {
  return apiRequest<{ items: InstructorQuiz[]; totalCount: number; page: number; pageSize: number }>(
    `${base}/courses/${courseId}/quizzes?${queryString(filter)}`
  );
}

export async function getInstructorQuiz(courseId: string, quizId: string) {
  return apiRequest<InstructorQuizDetail>(`${base}/courses/${courseId}/quizzes/${quizId}`);
}

export async function createInstructorQuiz(courseId: string, input: any) {
  return apiRequest<{ id: string }>(`${base}/courses/${courseId}/quizzes`, { method: 'POST', body: JSON.stringify(input) });
}

export async function updateInstructorQuiz(courseId: string, quizId: string, input: any) {
  return apiRequest<void>(`${base}/courses/${courseId}/quizzes/${quizId}`, { method: 'PUT', body: JSON.stringify(input) });
}

export async function deleteInstructorQuiz(courseId: string, quizId: string) {
  return apiRequest<void>(`${base}/courses/${courseId}/quizzes/${quizId}`, { method: 'DELETE' });
}

export async function duplicateInstructorQuiz(courseId: string, quizId: string) {
  return apiRequest<{ quizId: string }>(`${base}/courses/${courseId}/quizzes/${quizId}/duplicate`, { method: 'POST' });
}

export async function getQuizAnalytics(courseId: string, quizId: string) {
  return apiRequest<{ totalAttempts: number; submittedAttempts: number; averageScore: number; passRate: number }>(`${base}/courses/${courseId}/quizzes/${quizId}/analytics`);
}

export async function addQuizQuestion(courseId: string, quizId: string, input: any) {
  return apiRequest<{ id: string }>(`${base}/courses/${courseId}/quizzes/${quizId}/questions`, { method: 'POST', body: JSON.stringify(input) });
}

export async function removeQuizQuestion(courseId: string, quizId: string, questionId: string) {
  return apiRequest<void>(`${base}/courses/${courseId}/quizzes/${quizId}/questions/${questionId}`, { method: 'DELETE' });
}

export async function reorderQuizQuestion(courseId: string, quizId: string, questionId: string, position: number) {
  return apiRequest<void>(`${base}/courses/${courseId}/quizzes/${quizId}/questions/${questionId}/reorder`, { method: 'PUT', body: JSON.stringify(position) });
}

export async function updateQuizQuestionMarks(courseId: string, quizId: string, questionId: string, input: any) {
  return apiRequest<void>(`${base}/courses/${courseId}/quizzes/${quizId}/questions/${questionId}/marks`, { method: 'PUT', body: JSON.stringify(input) });
}

// Question Bank endpoints
export async function getQuestionBankCategories() {
  return apiRequest<InstructorQuestionCategory[]>(`${base}/question-bank/categories`);
}

export async function getQuestionBankTopics(categoryId?: string) {
  const params = new URLSearchParams();
  if (categoryId) params.set('categoryId', categoryId);
  return apiRequest<InstructorQuestionTopic[]>(`${base}/question-bank/topics?${params.toString()}`);
}

export async function getQuestionBankQuestions(filter: any) {
  return apiRequest<{ items: InstructorQuestion[]; totalCount: number; page: number; pageSize: number }>(
    `${base}/question-bank/questions?${queryString(filter)}`
  );
}

export async function getQuestionBankQuestion(questionId: string) {
  return apiRequest<InstructorQuestion>(`${base}/question-bank/questions/${questionId}`);
}

export async function createQuestionBankQuestion(input: any) {
  return apiRequest<{ id: string }>(`${base}/question-bank/questions`, { method: 'POST', body: JSON.stringify(input) });
}

export async function updateQuestionBankQuestion(questionId: string, input: any) {
  return apiRequest<void>(`${base}/question-bank/questions/${questionId}`, { method: 'PUT', body: JSON.stringify(input) });
}

export async function approveQuestionBankQuestion(questionId: string) {
  return apiRequest<void>(`${base}/question-bank/questions/${questionId}/approve`, { method: 'POST' });
}

export async function duplicateQuestionBankQuestion(questionId: string) {
  return apiRequest<{ id: string }>(`${base}/question-bank/questions/${questionId}/duplicate`, { method: 'POST' });
}

export async function deleteQuestionBankQuestion(questionId: string) {
  return apiRequest<void>(`${base}/question-bank/questions/${questionId}`, { method: 'DELETE' });
}

export async function getQuestionBankTags() {
  return apiRequest<InstructorQuestionTag[]>(`${base}/question-bank/tags`);
}

export async function createQuestionBankTag(input: any) {
  return apiRequest<{ id: string }>(`${base}/question-bank/tags`, { method: 'POST', body: JSON.stringify(input) });
}

// Exam endpoints
export async function getInstructorExams(courseId: string, filter: any) {
  return apiRequest<{ items: InstructorExam[]; totalCount: number; page: number; pageSize: number }>(
    `${base}/courses/${courseId}/exams?${queryString(filter)}`
  );
}

export async function getInstructorExam(courseId: string, examId: string) {
  return apiRequest<InstructorExamDetail>(`${base}/courses/${courseId}/exams/${examId}`);
}

export async function createInstructorExam(courseId: string, input: any) {
  return apiRequest<{ id: string }>(`${base}/courses/${courseId}/exams`, { method: 'POST', body: JSON.stringify(input) });
}

export async function updateInstructorExam(courseId: string, examId: string, input: any) {
  return apiRequest<void>(`${base}/courses/${courseId}/exams/${examId}`, { method: 'PUT', body: JSON.stringify(input) });
}

export async function deleteInstructorExam(courseId: string, examId: string) {
  return apiRequest<void>(`${base}/courses/${courseId}/exams/${examId}`, { method: 'DELETE' });
}

export async function addExamQuestion(courseId: string, examId: string, input: any) {
  return apiRequest<{ id: string }>(`${base}/courses/${courseId}/exams/${examId}/questions`, { method: 'POST', body: JSON.stringify(input) });
}

export async function removeExamQuestion(courseId: string, examId: string, questionId: string) {
  return apiRequest<void>(`${base}/courses/${courseId}/exams/${examId}/questions/${questionId}`, { method: 'DELETE' });
}

export async function reorderExamQuestion(courseId: string, examId: string, questionId: string, position: number) {
  return apiRequest<void>(`${base}/courses/${courseId}/exams/${examId}/questions/${questionId}/reorder`, { method: 'PUT', body: JSON.stringify(position) });
}

export async function updateExamQuestionMarks(courseId: string, examId: string, questionId: string, input: any) {
  return apiRequest<void>(`${base}/courses/${courseId}/exams/${examId}/questions/${questionId}/marks`, { method: 'PUT', body: JSON.stringify(input) });
}

// Discussion endpoints
export async function getInstructorDiscussions(courseId: string, filter: any) {
  return apiRequest<{ items: InstructorDiscussionPost[]; totalCount: number; page: number; pageSize: number }>(
    `${base}/courses/${courseId}/discussions?${queryString(filter)}`
  );
}

export async function getInstructorDiscussion(courseId: string, postId: string) {
  return apiRequest<InstructorDiscussionDetail>(`${base}/courses/${courseId}/discussions/${postId}`);
}

export async function replyToDiscussion(courseId: string, postId: string, content: string) {
  return apiRequest<{ id: string }>(`${base}/courses/${courseId}/discussions/${postId}/reply`, { method: 'POST', body: JSON.stringify({ content }) });
}

export async function pinDiscussion(courseId: string, postId: string, pinned: boolean) {
  return apiRequest<void>(`${base}/courses/${courseId}/discussions/${postId}/pin`, { method: 'PUT', body: JSON.stringify({ pinned }) });
}

export async function resolveDiscussion(courseId: string, postId: string, resolved: boolean) {
  return apiRequest<void>(`${base}/courses/${courseId}/discussions/${postId}/resolve`, { method: 'PUT', body: JSON.stringify({ resolved }) });
}

export async function deleteDiscussion(courseId: string, postId: string) {
  return apiRequest<void>(`${base}/courses/${courseId}/discussions/${postId}`, { method: 'DELETE' });
}

// Assignment Group types
export type AssignmentGroupMode = 'Individual' | 'Group';

export interface GroupMemberResponse {
  studentUserId: string;
  studentName: string;
  studentEmail: string;
  isLeader: boolean;
  joinedAtUtc: string;
}

export interface GroupResponse {
  id: string;
  name: string;
  description: string | null;
  maxMembers: number;
  members: GroupMemberResponse[];
  createdAtUtc: string;
  updatedAtUtc: string;
}

export interface CreateGroupRequest {
  name: string;
  description?: string;
  maxMembers?: number;
}

export interface UpdateGroupRequest {
  name?: string;
  description?: string;
  maxMembers?: number;
}

export interface AddMemberRequest {
  studentUserId: string;
  isLeader?: boolean;
}

export interface AvailableStudentResponse {
  id: string;
  name: string;
  email: string;
}

// Assignment Group endpoints
export async function listAssignmentGroups(courseId: string, assignmentId: string): Promise<GroupResponse[]> {
  return apiRequest<GroupResponse[]>(`${base}/courses/${courseId}/assignments/${assignmentId}/groups`);
}

export async function getAssignmentGroup(courseId: string, assignmentId: string, groupId: string): Promise<GroupResponse> {
  return apiRequest<GroupResponse>(`${base}/courses/${courseId}/assignments/${assignmentId}/groups/${groupId}`);
}

export async function createAssignmentGroup(courseId: string, assignmentId: string, request: CreateGroupRequest): Promise<{ id: string }> {
  return apiRequest<{ id: string }>(`${base}/courses/${courseId}/assignments/${assignmentId}/groups`, {
    method: 'POST',
    body: JSON.stringify(request),
  });
}

export async function updateAssignmentGroup(courseId: string, assignmentId: string, groupId: string, request: UpdateGroupRequest): Promise<void> {
  await apiRequest<void>(`${base}/courses/${courseId}/assignments/${assignmentId}/groups/${groupId}`, {
    method: 'PUT',
    body: JSON.stringify(request),
  });
}

export async function deleteAssignmentGroup(courseId: string, assignmentId: string, groupId: string): Promise<void> {
  await apiRequest<void>(`${base}/courses/${courseId}/assignments/${assignmentId}/groups/${groupId}`, { method: 'DELETE' });
}

export async function addGroupMember(courseId: string, assignmentId: string, groupId: string, request: AddMemberRequest): Promise<{ id: string }> {
  return apiRequest<{ id: string }>(`${base}/courses/${courseId}/assignments/${assignmentId}/groups/${groupId}/members`, {
    method: 'POST',
    body: JSON.stringify(request),
  });
}

export async function removeGroupMember(courseId: string, assignmentId: string, groupId: string, studentUserId: string): Promise<void> {
  await apiRequest<void>(`${base}/courses/${courseId}/assignments/${assignmentId}/groups/${groupId}/members/${studentUserId}`, { method: 'DELETE' });
}

export async function setGroupLeader(courseId: string, assignmentId: string, groupId: string, studentUserId: string, isLeader: boolean): Promise<void> {
  await apiRequest<void>(`${base}/courses/${courseId}/assignments/${assignmentId}/groups/${groupId}/members/${studentUserId}/leader`, {
    method: 'PUT',
    body: JSON.stringify(isLeader),
  });
}

export async function getAvailableStudentsForGroup(courseId: string, assignmentId: string): Promise<AvailableStudentResponse[]> {
  return apiRequest<AvailableStudentResponse[]>(`${base}/courses/${courseId}/assignments/${assignmentId}/groups/available-students`);
}

// Co-instructor/TA assignment management
export interface AssignCoInstructorRequest {
  instructorProfileId: string;
  courseId: string;
  role: 'Primary' | 'CoInstructor' | 'TA';
  canManageContent: boolean;
  canManageStudents: boolean;
  canGrade: boolean;
  canViewAnalytics: boolean;
}

export async function assignCoInstructor(input: AssignCoInstructorRequest) {
  return apiRequest<InstructorCourseAssignment>(`/api/v1/admin/instructors/${input.instructorProfileId}/courses`, {
    method: 'POST',
    body: JSON.stringify({
      instructorProfileId: input.instructorProfileId,
      courseId: input.courseId,
      role: input.role,
      canManageContent: input.canManageContent,
      canManageStudents: input.canManageStudents,
      canGrade: input.canGrade,
      canViewAnalytics: input.canViewAnalytics,
    }),
  });
}

export async function removeCoInstructor(instructorProfileId: string, courseId: string) {
  return apiRequest<void>(`/api/v1/admin/instructors/${instructorProfileId}/courses/${courseId}`, { method: 'DELETE' });
}

export async function updateCoInstructorPermissions(instructorProfileId: string, courseId: string, input: Partial<AssignCoInstructorRequest>) {
  // This would require a new endpoint - for now we'll remove and re-add
  await removeCoInstructor(instructorProfileId, courseId);
  return assignCoInstructor({ instructorProfileId, courseId, ...input } as AssignCoInstructorRequest);
}

export async function getAvailableInstructorsForCourse(courseId: string) {
  return apiRequest<InstructorProfile[]>(`/api/v1/admin/instructors/available-for-course/${courseId}`);
}

export async function getCourseAssignments(courseId: string) {
  return apiRequest<InstructorCourseAssignmentDto[]>(`/api/v1/admin/instructors/courses/${courseId}/assignments`);
}

export interface InstructorAssignmentDashboard {
  totalAssignments: number;
  publishedAssignments: number;
  draftAssignments: number;
  activeAssignments: number;
  totalSubmissions: number;
  pendingGrading: number;
  gradedSubmissions: number;
  lateSubmissions: number;
  averageScore: number;
  recent: InstructorAssignmentSummary[];
}

export interface InstructorAssignmentSummary {
  id: string;
  title: string;
  courseId: string;
  courseTitle: string;
  status: string;
  maxScore: number;
  dueAtUtc: string | null;
  submissionCount: number;
  pendingCount: number;
  gradedCount: number;
  lateCount: number;
  averageScore: number;
  updatedAtUtc: string;
}

export interface InstructorCommunicationDashboard {
  conversations: number;
  unreadMessages: number;
  unansweredDiscussions: number;
  activeDiscussions: number;
  totalAnnouncements: number;
  publishedAnnouncements: number;
  pendingReports: number;
  recentConversations: {
    conversationId: string;
    subject: string | null;
    courseId: string | null;
    latestMessage: string | null;
    lastMessageAtUtc: string | null;
    isPinned: boolean;
    isArchived: boolean;
  }[];
  recentDiscussions: {
    id: string;
    title: string;
    courseId: string | null;
    category: string;
    replyCount: number;
    isAnswered: boolean;
    isPinned: boolean;
    lastActivityAtUtc: string | null;
  }[];
  recentAnnouncements: {
    id: string;
    title: string;
    courseId: string | null;
    status: string;
    priority: string;
    publishedAtUtc: string | null;
  }[];
}

export interface InstructorCommunityDashboard {
  totalDiscussions: number;
  unansweredDiscussions: number;
  answeredDiscussions: number;
  awaitingReview: number;
  newContributions: number;
  activeDiscussions: number;
  reportedDiscussions: number;
  averageResponseMinutes: number | null;
  monthlyActivity: { month: string; count: number }[];
}

export interface InstructorCourseAssignmentDto {
  id: string;
  instructorProfileId: string;
  instructorName: string;
  instructorEmail: string;
  courseId: string;
  role: string;
  canManageContent: boolean;
  canManageStudents: boolean;
  canGrade: boolean;
  canViewAnalytics: boolean;
  assignedAtUtc: string;
  assignedByUserId: string | null;
}
export interface InstructorProfileRevisionSummary {
  id: string;
  revisionNumber: number;
  createdAtUtc: string;
  changeSummary: string;
  createdByUserId?: string | null;
  createdByName?: string | null;
}

export interface InstructorProfileAnalytics {
  profileViews: number;
  courseClicks: number;
  enrollmentConversions: number;
  daily: { date: string; profileViews: number; courseClicks: number; enrollmentConversions: number }[];
}

export async function getInstructorProfileAnalytics() {
  return apiRequest<InstructorProfileAnalytics>(`${base}/profile/analytics`);
}

export async function getInstructorProfileRevisions() {
  return apiRequest<InstructorProfileRevisionSummary[]>(`${base}/profile/revisions`);
}

export async function restoreInstructorProfileRevision(revisionId: string) {
  return apiRequest<InstructorProfile>(`${base}/profile/revisions/${revisionId}/restore`, { method: 'POST' });
}
