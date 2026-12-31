import { describe, it, expect, vi } from 'vitest';
import { render, screen, fireEvent } from '@testing-library/react';
import { QuizList } from './QuizList';

const quiz = {
  id: '1',
  title: 'Sample Quiz',
  sectionTitle: 'Section A',
  lessonTitle: 'Lesson 1',
  passingScorePercent: 70,
  maximumAttempts: 3,
  timeLimitMinutes: 30,
  questionCount: 5,
  createdAtUtc: new Date().toISOString(),
} as any;

describe('QuizList', () => {
  it('renders quizzes and calls manage', () => {
    const onManage = vi.fn();
    render(
      <QuizList
        quizzes={[quiz]}
        totalCount={1}
        filter={{ search: '', sort: 'recent', page: 1, pageSize: 20 }}
        onFilterChange={() => {}}
        onManage={onManage}
        onEdit={() => {}}
        onDelete={() => {}}
        onDuplicate={() => {}}
      />
    );
    expect(screen.getByText('Sample Quiz')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Manage' }));
    expect(onManage).toHaveBeenCalledWith(quiz);
  });

  it('shows empty state', () => {
    render(
      <QuizList
        quizzes={[]}
        totalCount={0}
        filter={{ search: '', sort: 'recent', page: 1, pageSize: 20 }}
        onFilterChange={() => {}}
        onManage={() => {}}
        onEdit={() => {}}
        onDelete={() => {}}
        onDuplicate={() => {}}
      />
    );
    expect(screen.getByText('No quizzes yet')).toBeInTheDocument();
  });
});
