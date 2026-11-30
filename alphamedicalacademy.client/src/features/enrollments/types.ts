import type { CourseSummary } from '../catalog/types';

export interface Enrollment {
  id: string;
  enrolledAtUtc: string;
  course: CourseSummary;
}
