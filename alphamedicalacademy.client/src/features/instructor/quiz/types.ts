export interface QuizFormData {
  title: string;
  description: string;
  instructions: string;
  sectionId: string;
  lessonId: string;
  passingScorePercent: string;
  maximumAttempts: string;
  timeLimitMinutes: string;
  randomizeQuestions: boolean;
  randomizeAnswers: boolean;
  availableFromUtc: string;
  availableUntilUtc: string;
  resultVisibility: string;
  gradingMode: string;
  allowPartialMarks: boolean;
  allowNegativeMarking: boolean;
  negativeMarkPenaltyPercent: string;
  requireAllQuestions: boolean;
  showCorrectAnswers: boolean;
  showExplanations: boolean;
}

export interface QuestionFormData {
  questionBankQuestionId: string;
  position: string;
  marks: string;
  negativeMarks: string;
}

export interface CourseSection {
  id: string;
  title: string;
  lessons: { id: string; title: string }[];
}

export type MarksDraft = Record<string, { marks: string; negativeMarks: string }>;