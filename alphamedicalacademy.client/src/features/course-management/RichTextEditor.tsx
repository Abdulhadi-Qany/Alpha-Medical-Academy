import { useCallback, useRef, useState, useEffect } from 'react';

interface RichTextEditorProps {
  value: string;
  onChange: (html: string) => void;
  placeholder?: string;
  disabled?: boolean;
}

interface TableAction {
  type: 'insert' | 'delete-row' | 'delete-col' | 'add-row-before' | 'add-row-after' | 'add-col-before' | 'add-col-after';
  cell?: HTMLTableCellElement;
}

const BUTTON_STYLE =
  'inline-flex items-center justify-center w-8 h-8 rounded border border-gray-300 bg-white px-1 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 hover:border-gray-400 focus:outline-none focus:ring-2 focus:ring-blue-500 disabled:opacity-50 disabled:pointer-events-none transition-colors';

const SELECT_STYLE =
  'text-xs border border-gray-300 rounded px-2 py-1 bg-white focus:outline-none focus:ring-1 focus:ring-blue-500 disabled:opacity-50 disabled:pointer-events-none transition-colors';

const MODAL_STYLE =
  'fixed inset-0 z-50 flex items-center justify-center bg-black/50 p-4';

const MODAL_CONTENT_STYLE =
  'bg-white rounded-lg shadow-xl max-w-md w-full p-6';

const ICONS: Record<string, string> = {
  bold: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5"><path d="M6 4h8a4 4 0 0 1 4 4 4 4 0 0 1-4 4H6z"/><path d="M6 12h9a4 4 0 0 1 4 4 4 4 0 0 1-4 4H6z"/></svg>',
  italic: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><line x1="19" y1="4" x2="10" y2="4"/><line x1="14" y1="20" x2="5" y2="20"/><line x1="15" y1="4" x2="9" y2="20"/></svg>',
  underline: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M6 3v7a6 6 0 0 0 6 6 6 6 0 0 0 6-6V3"/><line x1="4" y1="21" x2="20" y2="21"/></svg>',
  strikethrough: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><line x1="4" y1="12" x2="20" y2="12"/><path d="M10 4v16"/><path d="M14 4v16"/></svg>',
  h1: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><text x="2" y="16" font-size="16" font-weight="bold">H1</text></svg>',
  h2: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><text x="2" y="16" font-size="14" font-weight="bold">H2</text></svg>',
  h3: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><text x="2" y="16" font-size="12" font-weight="bold">H3</text></svg>',
  ul: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><line x1="9" y1="6" x2="20" y2="6"/><line x1="9" y1="12" x2="20" y2="12"/><line x1="9" y1="18" x2="20" y2="18"/><line x1="3" y1="6" x2="3.01" y2="6"/><line x1="3" y1="12" x2="3.01" y2="12"/><line x1="3" y1="18" x2="3.01" y2="18"/></svg>',
  ol: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><line x1="10" y1="6" x2="21" y2="6"/><line x1="10" y1="12" x2="21" y2="12"/><line x1="10" y1="18" x2="21" y2="18"/><text x="3" y="8" font-size="8">1</text><text x="3" y="14" font-size="8">2</text><text x="3" y="20" font-size="8">3</text></svg>',
  link: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0-7.07-7.07l-1.72 1.71"/><path d="M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 7.07l1.71-1.71"/></svg>',
  image: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="3" y="3" width="18" height="18" rx="2"/><circle cx="8.5" cy="8.5" r="1.5"/><polyline points="21 15 16 10 5 21"/></svg>',
  blockquote: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M3 21c3 0 7-1 7-8V5c0-1.25-.756-2.017-2-2H4c-1.25 0-2 .75-2 1.972V21c0 1.25.75 2 2 2h1"/></svg>',
  code: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><polyline points="16 18 22 12 16 6"/><polyline points="8 6 2 12 8 18"/></svg>',
  table: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="3" y="3" width="18" height="18" rx="2"/><line x1="3" y1="9" x2="21" y2="9"/><line x1="9" y1="21" x2="9" y2="3"/></svg>',
  hr: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><line x1="5" y1="12" x2="19" y2="12"/></svg>',
  undo: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M3 7v6h6"/><path d="M21 17a9 9 0 0 0-9-9 9 9 0 0 0-6 2.3L3 13"/></svg>',
  redo: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M21 7v6h-6"/><path d="M3 17a9 9 0 0 1 9-9 9 9 0 0 1 6 2.3l3 2.7"/></svg>',
  formula: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M12 3v18"/><path d="M3 12h18"/><path d="M18 6c0 3-3 3-3 6"/><path d="M6 18c0-3 3-3 3-6"/></svg>',
};

export function RichTextEditor({ value, onChange, placeholder, disabled }: RichTextEditorProps) {
  const editorRef = useRef<HTMLDivElement>(null);
  const [isFocused, setIsFocused] = useState(false);
  const [showTableMenu, setShowTableMenu] = useState(false);
  const [tableActionCell, setTableActionCell] = useState<HTMLTableCellElement | null>(null);
  const [history, setHistory] = useState<string[]>([]);
  const [historyIndex, setHistoryIndex] = useState(-1);

  const saveToHistory = useCallback((html: string) => {
    setHistory((prev) => {
      const newHistory = prev.slice(0, historyIndex + 1);
      newHistory.push(html);
      if (newHistory.length > 50) newHistory.shift();
      return newHistory;
    });
    setHistoryIndex((prev) => Math.min(prev + 1, 49));
  }, [historyIndex]);

  const handleChange = useCallback(() => {
    if (editorRef.current) {
      const html = editorRef.current.innerHTML;
      onChange(html);
      saveToHistory(html);
    }
  }, [onChange, saveToHistory]);

  const handleInput = useCallback(() => {
    handleChange();
  }, [handleChange]);

  const handlePaste = useCallback((e: React.ClipboardEvent<HTMLDivElement>) => {
    e.preventDefault();
    const text = e.clipboardData?.getData('text/plain') || '';
    document.execCommand('insertText', false, text);
    handleChange();
  }, [handleChange]);

  const format = useCallback((command: string, value?: string) => {
    if (!editorRef.current) return;
    editorRef.current.focus();
    document.execCommand(command, false, value);
    handleChange();
  }, [handleChange]);

  const toggleBlock = useCallback((tag: string) => {
    if (!editorRef.current) return;
    editorRef.current.focus();
    const selection = window.getSelection();
    if (!selection?.rangeCount) return;
    const range = selection.getRangeAt(0);
    const element = range.commonAncestorContainer.parentElement as HTMLElement;
    const currentTag = element.closest(tag)?.tagName?.toLowerCase();
    if (currentTag === tag.toLowerCase()) {
      document.execCommand('formatBlock', false, 'p');
    } else {
      document.execCommand('formatBlock', false, tag);
    }
    handleChange();
  }, [handleChange]);

  const insertLink = useCallback(() => {
    if (!editorRef.current) return;
    editorRef.current.focus();
    const url = window.prompt('Enter URL:');
    if (url) {
      document.execCommand('createLink', false, url);
      handleChange();
    }
  }, [handleChange]);

  const insertImage = useCallback(() => {
    if (!editorRef.current) return;
    editorRef.current.focus();
    const url = window.prompt('Enter image URL:');
    if (url) {
      const alt = window.prompt('Enter alt text (optional):') || '';
      const caption = window.prompt('Enter caption (optional):') || '';
      const imgHtml = `<figure contenteditable="false" class="editor-image-figure">
        <img src="${url}" alt="${alt.replace(/"/g, '"')}" class="editor-image" />
        ${caption ? `<figcaption class="editor-image-caption">${caption}</figcaption>` : ''}
      </figure>`;
      document.execCommand('insertHTML', false, imgHtml);
      handleChange();
    }
  }, [handleChange]);

  const insertTable = useCallback(() => {
    if (!editorRef.current) return;
    editorRef.current.focus();
    const rows = parseInt(window.prompt('Number of rows:', '3') || '3', 10);
    const cols = parseInt(window.prompt('Number of columns:', '3') || '3', 10);
    if (rows > 0 && cols > 0) {
      let tableHtml = '<table class="editor-table"><thead><tr>';
      for (let c = 0; c < cols; c++) {
        tableHtml += '<th contenteditable="true">Header</th>';
      }
      tableHtml += '</tr></thead><tbody>';
      for (let r = 0; r < rows; r++) {
        tableHtml += '<tr>';
        for (let c = 0; c < cols; c++) {
          tableHtml += '<td contenteditable="true"></td>';
        }
        tableHtml += '</tr>';
      }
      tableHtml += '</tbody></table>';
      document.execCommand('insertHTML', false, tableHtml);
      handleChange();
    }
  }, [handleChange]);

  const handleTableAction = useCallback((action: TableAction) => {
    if (!editorRef.current || !tableActionCell) return;
    editorRef.current.focus();
    const table = tableActionCell.closest('table');
    if (!table) return;

    switch (action.type) {
      case 'add-row-before': {
        const row = tableActionCell.closest('tr');
        if (row) {
          const newRow = row.cloneNode(true) as HTMLTableRowElement;
          Array.from(newRow.cells).forEach(cell => cell.innerHTML = '');
          row.parentNode?.insertBefore(newRow, row);
        }
        break;
      }
      case 'add-row-after': {
        const row = tableActionCell.closest('tr');
        if (row) {
          const newRow = row.cloneNode(true) as HTMLTableRowElement;
          Array.from(newRow.cells).forEach(cell => cell.innerHTML = '');
          row.parentNode?.insertBefore(newRow, row.nextSibling);
        }
        break;
      }
      case 'add-col-before': {
        const cellIndex = Array.from(tableActionCell.parentElement?.children || []).indexOf(tableActionCell);
        const rows = table.querySelectorAll('tr');
        rows.forEach(row => {
          const cells = row.querySelectorAll('td, th');
          if (cells[cellIndex]) {
            const newCell = cells[cellIndex].cloneNode(true) as HTMLTableCellElement;
            newCell.innerHTML = '';
            row.insertBefore(newCell, cells[cellIndex]);
          }
        });
        break;
      }
      case 'add-col-after': {
        const cellIndex = Array.from(tableActionCell.parentElement?.children || []).indexOf(tableActionCell);
        const rows = table.querySelectorAll('tr');
        rows.forEach(row => {
          const cells = row.querySelectorAll('td, th');
          if (cells[cellIndex]) {
            const newCell = cells[cellIndex].cloneNode(true) as HTMLTableCellElement;
            newCell.innerHTML = '';
            row.insertBefore(newCell, cells[cellIndex].nextSibling);
          }
        });
        break;
      }
      case 'delete-row': {
        const row = tableActionCell.closest('tr');
        const allRows = table.querySelectorAll('tbody tr');
        if (allRows.length > 1 && row) {
          row.remove();
        }
        break;
      }
      case 'delete-col': {
        const cellIndex = Array.from(tableActionCell.parentElement?.children || []).indexOf(tableActionCell);
        const rows = table.querySelectorAll('tr');
        const allCols = rows[0]?.querySelectorAll('td, th').length || 0;
        if (allCols > 1) {
          rows.forEach(row => {
            const cells = row.querySelectorAll('td, th');
            cells[cellIndex]?.remove();
          });
        }
        break;
      }
    }
    handleChange();
    setShowTableMenu(false);
    setTableActionCell(null);
  }, [tableActionCell, handleChange]);

  const insertCodeBlock = useCallback(() => {
    if (!editorRef.current) return;
    editorRef.current.focus();
    const language = window.prompt('Enter language (javascript, python, sql, etc.):', 'javascript') || '';
    const code = window.prompt('Enter code:') || '';
    const codeHtml = `<pre class="editor-code-block" data-language="${language}"><code class="language-${language}">${code.replace(/</g, '<').replace(/>/g, '>')}</code></pre>`;
    document.execCommand('insertHTML', false, codeHtml);
    handleChange();
  }, [handleChange]);

  const insertFormula = useCallback(() => {
    if (!editorRef.current) return;
    editorRef.current.focus();
    const latex = window.prompt('Enter LaTeX formula (e.g., \\frac{1}{2} or E=mc^2):');
    if (latex) {
      const displayMode = window.confirm('Display as block (centered)?');
      const formulaHtml = displayMode
        ? `<div class="editor-formula-block" data-latex="${latex.replace(/"/g, '"')}">\\[${latex}\\]</div>`
        : `<span class="editor-formula-inline" data-latex="${latex.replace(/"/g, '"')}">\\(${latex}\\)</span>`;
      document.execCommand('insertHTML', false, formulaHtml);
      handleChange();
    }
  }, [handleChange]);

  const undo = useCallback(() => {
    if (historyIndex > 0 && editorRef.current) {
      const newIndex = historyIndex - 1;
      editorRef.current.innerHTML = history[newIndex];
      setHistoryIndex(newIndex);
      onChange(history[newIndex]);
    }
  }, [history, historyIndex, onChange]);

  const redo = useCallback(() => {
    if (historyIndex < history.length - 1 && editorRef.current) {
      const newIndex = historyIndex + 1;
      editorRef.current.innerHTML = history[newIndex];
      setHistoryIndex(newIndex);
      onChange(history[newIndex]);
    }
  }, [history, historyIndex, onChange]);

  const handleKeyDown = useCallback((e: React.KeyboardEvent) => {
    if ((e.ctrlKey || e.metaKey) && e.key === 'z') {
      e.preventDefault();
      if (e.shiftKey) redo();
      else undo();
    }
    if ((e.ctrlKey || e.metaKey) && e.key === 'y') {
      e.preventDefault();
      redo();
    }
  }, [undo, redo]);

  const handleTableCellClick = useCallback((e: React.MouseEvent<HTMLTableCellElement>) => {
    setTableActionCell(e.currentTarget);
    setShowTableMenu(true);
    e.stopPropagation();
  }, []);

  const handleClickOutside = useCallback(() => {
    setShowTableMenu(false);
    setTableActionCell(null);
  }, []);

  // Inject styles once
  useEffect(() => {
    const styleId = 'rich-text-editor-styles';
    if (document.getElementById(styleId)) return;

    const style = document.createElement('style');
    style.id = styleId;
    style.textContent = `
      .editor-image-figure {
        margin: 1.5rem 0;
        text-align: center;
      }
      .editor-image {
        max-width: 100%;
        height: auto;
        border-radius: 8px;
        box-shadow: 0 4px 12px rgba(5, 105, 107, 0.1);
      }
      .editor-image-caption {
        margin-top: 0.5rem;
        font-size: 0.875rem;
        color: #6b7280;
        font-style: italic;
      }
      .editor-table {
        width: 100%;
        border-collapse: collapse;
        margin: 1.5rem 0;
        font-size: 0.875rem;
      }
      .editor-table th,
      .editor-table td {
        border: 1px solid #d1d5db;
        padding: 0.5rem;
        text-align: left;
      }
      .editor-table th {
        background-color: #f3f4f6;
        font-weight: 600;
      }
      .editor-table tr:nth-child(even) td {
        background-color: #f9fafb;
      }
      .editor-code-block {
        margin: 1.5rem 0;
        border-radius: 8px;
        overflow: hidden;
        background: #1f2937;
        position: relative;
      }
      .editor-code-block::before {
        content: attr(data-language);
        position: absolute;
        top: 0;
        right: 0;
        padding: 0.25rem 0.75rem;
        font-size: 0.75rem;
        font-weight: 500;
        color: #9ca3af;
        background: #374151;
        border-bottom-left-radius: 8px;
        text-transform: uppercase;
      }
      .editor-code-block code {
        display: block;
        padding: 1rem;
        color: #e5e7eb;
        font-family: 'JetBrains Mono', 'Fira Code', monospace;
        font-size: 0.875rem;
        line-height: 1.6;
        overflow-x: auto;
      }
      .editor-formula-block {
        margin: 1.5rem 0;
        padding: 1rem;
        text-align: center;
        background: #f0fdfa;
        border: 1px solid #14b8a6;
        border-radius: 8px;
        overflow-x: auto;
      }
      .editor-formula-inline {
        padding: 0.125rem 0.25rem;
        background: #f0fdfa;
        border-radius: 4px;
        font-family: 'JetBrains Mono', monospace;
      }
    `;
    document.head.appendChild(style);

    return () => {
      const styleEl = document.getElementById(styleId);
      if (styleEl) styleEl.remove();
    };
  }, []);

  return (
    <div className="rounded-lg border border-gray-300 bg-white p-4 focus-within:ring-2 focus:ring-blue-500 disabled:opacity-50 disabled:pointer-events-none" onClick={handleClickOutside}>
      <div className="flex flex-wrap gap-1 mb-3">
        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={undo}
          disabled={disabled || historyIndex <= 0}
          title="Undo (Ctrl+Z)"
        >
          <span dangerouslySetInnerHTML={{ __html: ICONS.undo }} />
        </button>
        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={redo}
          disabled={disabled || historyIndex >= history.length - 1}
          title="Redo (Ctrl+Y)"
        >
          <span dangerouslySetInnerHTML={{ __html: ICONS.redo }} />
        </button>

        <span className="w-px h-6 bg-gray-300 my-auto mx-1" />

        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={() => format('bold')}
          disabled={disabled}
          title="Bold (Ctrl+B)"
        >
          <span dangerouslySetInnerHTML={{ __html: ICONS.bold }} />
        </button>
        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={() => format('italic')}
          disabled={disabled}
          title="Italic (Ctrl+I)"
        >
          <span dangerouslySetInnerHTML={{ __html: ICONS.italic }} />
        </button>
        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={() => format('underline')}
          disabled={disabled}
          title="Underline (Ctrl+U)"
        >
          <span dangerouslySetInnerHTML={{ __html: ICONS.underline }} />
        </button>
        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={() => format('strikeThrough')}
          disabled={disabled}
          title="Strikethrough"
        >
          <span dangerouslySetInnerHTML={{ __html: ICONS.strikethrough }} />
        </button>

        <span className="w-px h-6 bg-gray-300 my-auto mx-1" />

        <select
          className={SELECT_STYLE}
          value=""
          onChange={(e) => {
            const tag = e.target.value;
            if (tag) {
              toggleBlock(tag);
              e.target.value = '';
            }
          }}
          disabled={disabled}
        >
          <option value="">Block format</option>
          <option value="h1">Heading 1</option>
          <option value="h2">Heading 2</option>
          <option value="h3">Heading 3</option>
          <option value="p">Paragraph</option>
          <option value="blockquote">Blockquote</option>
        </select>

        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={() => format('insertUnorderedList')}
          disabled={disabled}
          title="Bullet list"
        >
          <span dangerouslySetInnerHTML={{ __html: ICONS.ul }} />
        </button>
        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={() => format('insertOrderedList')}
          disabled={disabled}
          title="Numbered list"
        >
          <span dangerouslySetInnerHTML={{ __html: ICONS.ol }} />
        </button>

        <span className="w-px h-6 bg-gray-300 my-auto mx-1" />

        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={insertLink}
          disabled={disabled}
          title="Link (Ctrl+K)"
        >
          <span dangerouslySetInnerHTML={{ __html: ICONS.link }} />
        </button>
        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={insertImage}
          disabled={disabled}
          title="Image"
        >
          <span dangerouslySetInnerHTML={{ __html: ICONS.image }} />
        </button>
        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={insertTable}
          disabled={disabled}
          title="Insert Table"
        >
          <span dangerouslySetInnerHTML={{ __html: ICONS.table }} />
        </button>
        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={insertCodeBlock}
          disabled={disabled}
          title="Code Block"
        >
          <span dangerouslySetInnerHTML={{ __html: ICONS.code }} />
        </button>
        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={insertFormula}
          disabled={disabled}
          title="Math Formula (LaTeX)"
        >
          <span dangerouslySetInnerHTML={{ __html: ICONS.formula }} />
        </button>
        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={() => format('insertHorizontalRule')}
          disabled={disabled}
          title="Horizontal Rule"
        >
          <span dangerouslySetInnerHTML={{ __html: ICONS.hr }} />
        </button>
      </div>

      <div
        ref={editorRef}
        className="prose prose-sm max-w-none text-gray-800 min-h-[200px] break-words"
        contentEditable={!disabled}
        onInput={handleInput}
        onPaste={handlePaste}
        onFocus={() => setIsFocused(true)}
        onBlur={() => setIsFocused(false)}
        onKeyDown={handleKeyDown}
        dangerouslySetInnerHTML={{ __html: value }}
        data-placeholder={placeholder}
      />

      {showTableMenu && tableActionCell && (
        <div className={MODAL_STYLE} onClick={handleClickOutside}>
          <div className={MODAL_CONTENT_STYLE} onClick={(e) => e.stopPropagation()}>
            <h3 className="text-lg font-semibold mb-4">Table Actions</h3>
            <div className="grid grid-cols-2 gap-2">
              <button
                className="px-3 py-2 text-sm border border-gray-300 rounded hover:bg-gray-50"
                onClick={() => handleTableAction({ type: 'add-row-before', cell: tableActionCell })}
              >
                Add Row Above
              </button>
              <button
                className="px-3 py-2 text-sm border border-gray-300 rounded hover:bg-gray-50"
                onClick={() => handleTableAction({ type: 'add-row-after', cell: tableActionCell })}
              >
                Add Row Below
              </button>
              <button
                className="px-3 py-2 text-sm border border-gray-300 rounded hover:bg-gray-50"
                onClick={() => handleTableAction({ type: 'add-col-before', cell: tableActionCell })}
              >
                Add Column Left
              </button>
              <button
                className="px-3 py-2 text-sm border border-gray-300 rounded hover:bg-gray-50"
                onClick={() => handleTableAction({ type: 'add-col-after', cell: tableActionCell })}
              >
                Add Column Right
              </button>
              <button
                className="px-3 py-2 text-sm border border-red-300 text-red-700 rounded hover:bg-red-50"
                onClick={() => handleTableAction({ type: 'delete-row', cell: tableActionCell })}
              >
                Delete Row
              </button>
              <button
                className="px-3 py-2 text-sm border border-red-300 text-red-700 rounded hover:bg-red-50"
                onClick={() => handleTableAction({ type: 'delete-col', cell: tableActionCell })}
              >
                Delete Column
              </button>
            </div>
            <button
              className="mt-4 w-full px-3 py-2 text-sm text-gray-600 hover:text-gray-900"
              onClick={() => { setShowTableMenu(false); setTableActionCell(null); }}
            >
              Cancel
            </button>
          </div>
        </div>
      )}

      <table
        onClick={(e) => {
          const cell = (e.target as HTMLElement).closest('td, th');
          if (cell) handleTableCellClick(e as unknown as React.MouseEvent<HTMLTableCellElement>);
        }}
        style={{ display: 'none' }}
      />
    </div>
  );
}