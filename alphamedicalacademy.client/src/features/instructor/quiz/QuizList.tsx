import type { InstructorQuiz } from '../instructorApi';

interface QuizListProps {
  quizzes: InstructorQuiz[];
  totalCount: number;
  filter: { search: string; sort: string; page: number; pageSize: number };
  onFilterChange: (next: { search?: string; sort?: string; page?: number }) => void;
  onManage: (quiz: InstructorQuiz) => void;
  onEdit: (quiz: InstructorQuiz) => void;
  onDelete: (id: string) => void;
  onDuplicate: (id: string) => void;
}

export function QuizList({ quizzes, totalCount, filter, onFilterChange, onManage, onEdit, onDelete, onDuplicate }: QuizListProps) {
  const formatDate = (dateStr: string) => new Date(dateStr).toLocaleDateString();
  return (
    <>
      {quizzes.length === 0 ? (
        <div className="empty-state">
          <h3>No quizzes yet</h3>
          <p>Click "Create Quiz" to add one.</p>
        </div>
      ) : (
        <section className="form-section">
          <div className="section-header">
            <div>
              <h2>Quizzes</h2>
              <p className="section-description">Existing quizzes for this course.</p>
            </div>
            <span className="default-badge">{totalCount} total</span>
          </div>
          <div style={{ overflowX: 'auto' }}>
            <table className="instructor-table">
              <thead><tr><th>Title</th><th>Section</th><th>Lesson</th><th>Passing</th><th>Attempts</th><th>Time</th><th>Questions</th><th>Created</th><th /></tr></thead>
              <tbody>
                {quizzes.map((quiz) => (
                  <tr key={quiz.id}>
                    <td><strong>{quiz.title}</strong></td>
                    <td>{quiz.sectionTitle || '—'}</td>
                    <td>{quiz.lessonTitle || '—'}</td>
                    <td>{quiz.passingScorePercent}%</td>
                    <td>{quiz.maximumAttempts}</td>
                    <td>{quiz.timeLimitMinutes ? `${quiz.timeLimitMinutes} min` : 'No limit'}</td>
                    <td>{quiz.questionCount}</td>
                    <td>{formatDate(quiz.createdAtUtc)}</td>
                    <td>
                      <div className="instructor-actions">
                        <button className="button button-primary button-sm" type="button" onClick={() => onManage(quiz)}>Manage</button>
                        <button className="button button-quiet button-sm" type="button" onClick={() => onEdit(quiz)}>Edit</button>
                        <button className="button button-quiet button-sm" type="button" onClick={() => onDuplicate(quiz.id)}>Duplicate</button>
                        <button className="button button-quiet button-sm" type="button" onClick={() => onDelete(quiz.id)}>Delete</button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <div className="instructor-toolbar" style={{ marginTop: '1rem' }}>
            <span>Total: {totalCount}</span>
            <button className="button button-outline button-sm" type="button" disabled={filter.page <= 1} onClick={() => onFilterChange({ page: filter.page - 1 })}>Previous</button>
            <button className="button button-outline button-sm" type="button" disabled={filter.page * filter.pageSize >= totalCount} onClick={() => onFilterChange({ page: filter.page + 1 })}>Next</button>
          </div>
        </section>
      )}
    </>
  );
}