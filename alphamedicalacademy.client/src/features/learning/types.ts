export interface LearningCourse {
  id: string;
  title: string;
  slug: string;
  sections: LearningSection[];
  completedLessonCount: number;
  totalLessonCount: number;
}

export interface LearningSection {
  id: string;
  title: string;
  description: string;
  position: number;
  lessons: LearningLesson[];
}

export interface LearningLesson {
  id: string;
  title: string;
  description: string;
  content: string | null;
  videoUrl: string | null;
  durationMinutes: number;
  position: number;
  isCompleted: boolean;
}
