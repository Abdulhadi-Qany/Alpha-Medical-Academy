import type { QuizFormData } from './types';

export function validateQuizForm(form: QuizFormData): string[] {
  const warnings: string[] = [];
  const passing = parseFloat(form.passingScorePercent);
  const attempts = parseInt(form.maximumAttempts);
  const timeLimit = form.timeLimitMinutes ? parseInt(form.timeLimitMinutes) : null;
  if (Number.isNaN(passing) || passing < 0 || passing > 100) {
    warnings.push('Passing score must be between 0 and 100.');
  }
  if (Number.isNaN(attempts) || attempts < 1) {
    warnings.push('Maximum attempts must be at least 1.');
  }
  if (timeLimit !== null && (Number.isNaN(timeLimit) || timeLimit < 1)) {
    warnings.push('Time limit must be at least 1 minute or left empty.');
  }
  if (form.availableFromUtc && form.availableUntilUtc && form.availableFromUtc >= form.availableUntilUtc) {
    warnings.push('Available until must be after available from.');
  }
  if (form.allowNegativeMarking && parseFloat(form.negativeMarkPenaltyPercent) <= 0) {
    warnings.push('Negative marking is on, but penalty is 0%.');
  }
  return warnings;
}

export function validateQuizQuestions(questions: any[], passingScorePercent: number): string[] {
  const warnings: string[] = [];
  if (questions.length === 0) {
    warnings.push('This quiz has no questions yet.');
    return warnings;
  }
  const total = questions.reduce((sum, q) => sum + q.marks, 0);
  if (total <= 0) {
    warnings.push('Total marks must be greater than 0.');
  }
  if (passingScorePercent < 0 || passingScorePercent > 100) {
    warnings.push('Passing score must be between 0 and 100.');
  }
  return warnings;
}
