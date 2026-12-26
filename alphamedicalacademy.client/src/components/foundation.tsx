import type { ButtonHTMLAttributes, InputHTMLAttributes, ReactNode, SelectHTMLAttributes, TextareaHTMLAttributes } from 'react';
import { Search, Sparkles } from 'lucide-react';

export function Button({ variant = 'primary', className = '', ...props }: ButtonHTMLAttributes<HTMLButtonElement> & { variant?: 'primary' | 'secondary' | 'outline' | 'quiet' | 'danger' }) {
  return <button className={`ui-button ui-button-${variant} ${className}`} {...props} />;
}
export function Input(props: InputHTMLAttributes<HTMLInputElement>) { return <input className="ui-input" {...props} />; }
export function Select(props: SelectHTMLAttributes<HTMLSelectElement>) { return <select className="ui-select" {...props} />; }
export function Textarea(props: TextareaHTMLAttributes<HTMLTextAreaElement>) { return <textarea className="ui-textarea" {...props} />; }
export function Checkbox(props: InputHTMLAttributes<HTMLInputElement>) { return <input className="ui-checkbox" type="checkbox" {...props} />; }
export function Radio(props: InputHTMLAttributes<HTMLInputElement>) { return <input className="ui-radio" type="radio" {...props} />; }
export function Switch(props: InputHTMLAttributes<HTMLInputElement>) { return <label className="ui-switch"><input type="checkbox" role="switch" {...props} /><span aria-hidden="true" /></label>; }
export function DatePicker(props: InputHTMLAttributes<HTMLInputElement>) { return <input className="ui-input ui-date" type="date" {...props} />; }
export function Dropdown({ label, children }: { label: ReactNode; children: ReactNode }) { return <details className="ui-dropdown"><summary>{label}</summary><div className="ui-dropdown-menu">{children}</div></details>; }
export function Tooltip({ text, children }: { text: string; children: ReactNode }) { return <span className="ui-tooltip" tabIndex={0} aria-label={text}>{children}<span className="ui-tooltip-content" role="tooltip">{text}</span></span>; }
export function FileUpload(props: InputHTMLAttributes<HTMLInputElement>) { return <label className="ui-file-upload"><span>Select or drop a file</span><input type="file" {...props} /></label>; }
export function SearchControl(props: InputHTMLAttributes<HTMLInputElement>) { return <label className="ui-search-control"><span aria-hidden="true"><Search size={16} /></span><Input aria-label={props['aria-label'] || 'Search'} type="search" {...props} /></label>; }
export function Card({ children, className = '' }: { children: ReactNode; className?: string }) { return <article className={`ui-card ${className}`}>{children}</article>; }
export function Badge({ children, tone = 'neutral' }: { children: ReactNode; tone?: 'neutral' | 'success' | 'warning' | 'danger' | 'info' }) { return <span className={`ui-badge ui-badge-${tone}`}>{children}</span>; }
export function Tabs({ items, active, onChange }: { items: string[]; active: string; onChange: (item: string) => void }) { return <div className="ui-tabs" role="tablist">{items.map((item) => <button role="tab" aria-selected={active === item} className={active === item ? 'is-active' : ''} key={item} onClick={() => onChange(item)} type="button">{item}</button>)}</div>; }
export function Breadcrumbs({ items }: { items: { label: string; href?: string }[] }) { return <nav className="ui-breadcrumbs" aria-label="Breadcrumb"><ol>{items.map((item, index) => <li key={`${item.label}-${index}`}>{item.href ? <a href={item.href}>{item.label}</a> : <span aria-current="page">{item.label}</span>}</li>)}</ol></nav>; }
export function Modal({ open, title, children, onClose }: { open: boolean; title: string; children: ReactNode; onClose: () => void }) {
  if (!open) return null;
  return <div className="ui-modal-backdrop" role="presentation" onMouseDown={(event) => { if (event.target === event.currentTarget) onClose(); }}><section className="ui-modal" role="dialog" aria-modal="true" aria-label={title}><header><h2>{title}</h2><button aria-label="Close dialog" className="ui-icon-button" onClick={onClose} type="button">×</button></header><div>{children}</div></section></div>;
}
export function Drawer({ open, title, children, onClose }: { open: boolean; title: string; children: ReactNode; onClose: () => void }) {
  if (!open) return null;
  return <><button className="ui-drawer-backdrop" aria-label="Close drawer" onClick={onClose} type="button" /><aside className="ui-drawer" role="dialog" aria-modal="true" aria-label={title}><header><h2>{title}</h2><button aria-label="Close drawer" className="ui-icon-button" onClick={onClose} type="button">×</button></header><div>{children}</div></aside></>;
}
export function ConfirmDialog({ open, title, message, confirmLabel = 'Confirm', onConfirm, onCancel }: { open: boolean; title: string; message: string; confirmLabel?: string; onConfirm: () => void; onCancel: () => void }) {
  return <Modal open={open} title={title} onClose={onCancel}><p className="ui-confirm-message">{message}</p><div className="ui-modal-actions"><Button variant="outline" onClick={onCancel} type="button">Cancel</Button><Button variant="danger" onClick={onConfirm} type="button">{confirmLabel}</Button></div></Modal>;
}
export function Skeleton({ lines = 3 }: { lines?: number }) { return <div className="ui-skeleton" aria-label="Loading" role="status">{Array.from({ length: lines }, (_, index) => <span key={index} />)}</div>; }
export function EmptyState({ title, message, action }: { title: string; message: string; action?: ReactNode }) { return <div className="ui-empty"><span aria-hidden="true"><Sparkles size={28} /></span><h2>{title}</h2><p>{message}</p>{action}</div>; }
export function ErrorState({ title = 'Unable to load', message, retry }: { title?: string; message: string; retry?: () => void }) { return <div className="ui-error" role="alert"><strong>{title}</strong><span>{message}</span>{retry && <Button variant="outline" onClick={retry} type="button">Try again</Button>}</div>; }
export function Pagination({ page, totalPages, onChange }: { page: number; totalPages: number; onChange: (page: number) => void }) { return <nav className="ui-pagination" aria-label="Pagination"><Button variant="outline" disabled={page <= 1} onClick={() => onChange(page - 1)} type="button">Previous</Button><span>Page {page} of {totalPages}</span><Button variant="outline" disabled={page >= totalPages} onClick={() => onChange(page + 1)} type="button">Next</Button></nav>; }
export function DataTable({ children, label }: { children: ReactNode; label: string }) { return <div className="ui-table-wrap"><table className="ui-table" aria-label={label}>{children}</table></div>; }
