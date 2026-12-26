import { useEffect, useState } from 'react';
import { Check } from 'lucide-react';
import { useTranslation } from '../../i18n/LanguageContext';
import { api } from '../../services/api';
import {
  Button,
  Input,
  Textarea,
  Modal,
  Table,
  Pagination,
  EmptyState,
  SkeletonTable,
  useToastHelpers,
  PageHeader,
} from '../../components/ui';

interface DemoNote {
  id: string;
  title: string;
  content: string;
  tags?: string;
  isPinned: boolean;
  ownerId: string;
  createdAtUtc: string;
  updatedAtUtc: string;
}

export function DemoNotesPage() {
  const { t } = useTranslation();
  const { success, error } = useToastHelpers();
  const [notes, setNotes] = useState<DemoNote[]>([]);
  const [loading, setLoading] = useState(true);
  const [pagination, setPagination] = useState({ page: 1, pageSize: 10, totalCount: 0, totalPages: 0 });
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [editingNote, setEditingNote] = useState<DemoNote | null>(null);
  const [formData, setFormData] = useState({ title: '', content: '', tags: '', isPinned: false });
  const [formErrors, setFormErrors] = useState<Record<string, string>>({});
  const [submitting, setSubmitting] = useState(false);

  const fetchNotes = async () => {
    setLoading(true);
    try {
      const response = await api.getPaginated<DemoNote>('/demo-notes', {
        page: pagination.page,
        pageSize: pagination.pageSize,
      });
      setNotes(response.items);
      setPagination(prev => ({ ...prev, totalCount: response.totalCount, totalPages: response.totalPages }));
    } catch (err) {
      error(t('common.error'), t('errors.generic'));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchNotes();
  }, [pagination.page, pagination.pageSize]);

  const openCreateModal = () => {
    setEditingNote(null);
    setFormData({ title: '', content: '', tags: '', isPinned: false });
    setFormErrors({});
    setIsModalOpen(true);
  };

  const openEditModal = (note: DemoNote) => {
    setEditingNote(note);
    setFormData({ title: note.title, content: note.content, tags: note.tags || '', isPinned: note.isPinned });
    setFormErrors({});
    setIsModalOpen(true);
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSubmitting(true);
    setFormErrors({});

    try {
      if (editingNote) {
        await api.put(`/demo-notes/${editingNote.id}`, formData);
        success(t('common.updated'), t('success.updated'));
      } else {
        await api.post('/demo-notes', formData);
        success(t('common.created'), t('success.created'));
      }
      setIsModalOpen(false);
      fetchNotes();
    } catch (err: unknown) {
      if (err instanceof Error && 'response' in err && (err as { response?: { errors?: Record<string, string[]> } }).response?.errors) {
        const errors = (err as { response: { errors: Record<string, string[]> } }).response.errors;
        const formattedErrors: Record<string, string> = {};
        Object.entries(errors).forEach(([key, messages]) => {
          formattedErrors[key] = messages[0];
        });
        setFormErrors(formattedErrors);
      } else {
        error(t('common.error'), t('errors.generic'));
      }
    } finally {
      setSubmitting(false);
    }
  };

  const columns = [
    { key: 'title', header: t('common.title'), accessor: (note: DemoNote) => <strong>{note.title}</strong> },
    { key: 'content', header: t('common.content'), accessor: (note: DemoNote) => <span className="max-w-xs truncate block">{note.content}</span> },
    { key: 'tags', header: t('common.tags'), accessor: (note: DemoNote) => note.tags || '—' },
    { key: 'isPinned', header: t('common.pinned'), accessor: (note: DemoNote) => note.isPinned ? <Check size={16} aria-label="Pinned" /> : '—' },
    { key: 'updatedAt', header: t('common.lastUpdated'), accessor: (note: DemoNote) => new Date(note.updatedAtUtc).toLocaleDateString() },
  ];

  return (
    <div className="p-6">
      <PageHeader
        title={t('demoNotes.title')}
        subtitle={t('demoNotes.subtitle')}
        actions={
          <Button onClick={openCreateModal} leftIcon={<svg className="w-4 h-4" fill="none" stroke="currentColor" viewBox="0 0 24 24"><path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 4v16m8-8H4" /></svg>}>
            {t('common.add')}
          </Button>
        }
      />

      {loading ? (
        <SkeletonTable rows={5} columns={columns.length} />
      ) : notes.length === 0 ? (
        <EmptyState
          title={t('demoNotes.emptyTitle')}
          description={t('demoNotes.emptyDescription')}
          action={<Button variant="primary" onClick={openCreateModal}>{t('demoNotes.createFirst')}</Button>}
        />
      ) : (
        <>
          <Table
            columns={columns}
            data={notes}
            keyAccessor={(note) => note.id}
            loading={loading}
            onRowClick={openEditModal}
            striped
            hoverable
          />
          <Pagination
            currentPage={pagination.page}
            totalPages={pagination.totalPages}
            totalItems={pagination.totalCount}
            itemsPerPage={pagination.pageSize}
            onPageChange={(page) => setPagination(p => ({ ...p, page }))}
            onItemsPerPageChange={(size) => setPagination(p => ({ ...p, pageSize: size, page: 1 }))}
            itemsPerPageOptions={[10, 25, 50]}
          />
        </>
      )}

      <Modal
        isOpen={isModalOpen}
        onClose={() => setIsModalOpen(false)}
        title={editingNote ? t('demoNotes.editTitle') : t('demoNotes.createTitle')}
        size="lg"
        footer={
          <>
            <Button variant="ghost" onClick={() => setIsModalOpen(false)}>
              {t('common.cancel')}
            </Button>
            <Button variant="primary" onClick={handleSubmit} loading={submitting}>
              {editingNote ? t('common.save') : t('common.create')}
            </Button>
          </>
        }
      >
        <form onSubmit={handleSubmit} className="space-y-4">
          <Input
            label={t('common.title')}
            value={formData.title}
            onChange={(e) => setFormData(prev => ({ ...prev, title: e.target.value }))}
            error={formErrors.title}
            required
            maxLength={200}
            placeholder={t('demoNotes.titlePlaceholder')}
          />
          <Textarea
            label={t('common.content')}
            value={formData.content}
            onChange={(e) => setFormData(prev => ({ ...prev, content: e.target.value }))}
            error={formErrors.content}
            required
            minRows={6}
            maxRows={10}
            placeholder={t('demoNotes.contentPlaceholder')}
          />
          <Input
            label={t('common.tags')}
            value={formData.tags}
            onChange={(e) => setFormData(prev => ({ ...prev, tags: e.target.value }))}
            error={formErrors.tags}
            placeholder={t('demoNotes.tagsPlaceholder')}
            hint={t('demoNotes.tagsHint')}
          />
          <div className="flex items-center gap-2">
            <input
              type="checkbox"
              id="isPinned"
              checked={formData.isPinned}
              onChange={(e) => setFormData(prev => ({ ...prev, isPinned: e.target.checked }))}
              className="h-4 w-4 rounded border-border-default text-brand-primary focus:ring-2 focus:ring-brand-primary"
            />
            <label htmlFor="isPinned" className="text-sm text-text-secondary">
              {t('demoNotes.pinnedLabel')}
            </label>
          </div>
        </form>
      </Modal>
    </div>
  );
}