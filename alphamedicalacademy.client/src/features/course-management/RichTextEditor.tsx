import { useCallback, useRef, useState } from 'react';

interface RichTextEditorProps {
  value: string;
  onChange: (html: string) => void;
  placeholder?: string;
  disabled?: boolean;
}

const BUTTON_STYLE =
  'inline-flex items-center justify-center w-8 h-8 rounded border border-gray-300 bg-white px-1 py-1 text-xs font-medium text-gray-700 hover:bg-gray-100 hover:border-gray-400 focus:outline-none focus:ring-2 focus:ring-blue-500 disabled:opacity-50 disabled:pointer-events-none';

const ICONS: Record<string, string> = {
  bold: '<strong>B</strong>',
  italic: '<em>I</em>',
  underline: '<u>U</u>',
  strikethrough: '<s>S</s>',
  h1: 'H1',
  h2: 'H2',
  h3: 'H3',
  ul: '⌘',
  ol: '⌘',
  link: '🔗',
  image: '🖼️',
  blockquote: '❝',
  code: '⌘',
  table: '📋',
  hr: '─',
};

export function RichTextEditor({ value, onChange, placeholder, disabled }: RichTextEditorProps) {
  const editorRef = useRef<HTMLDivElement>(null);
  const [isFocused, setIsFocused] = useState(false);

  const handleChange = useCallback(() => {
    if (editorRef.current) {
      onChange(editorRef.current.innerHTML);
    }
  }, [onChange]);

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
      document.execCommand('insertImage', false, url);
      handleChange();
    }
  }, [handleChange]);

  return (
    <div className="rounded-lg border border-gray-300 bg-white p-4 focus-within:ring-2 focus:ring-blue-500 disabled:opacity-50 disabled:pointer-events-none">
      <div className="flex flex-wrap gap-1 mb-3">
        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={() => format('bold')}
          disabled={disabled}
          title="Bold"
        >
          <span dangerouslySetInnerHTML={{ __html: ICONS.bold }} />
        </button>
        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={() => format('italic')}
          disabled={disabled}
          title="Italic"
        >
          <span dangerouslySetInnerHTML={{ __html: ICONS.italic }} />
        </button>
        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={() => format('underline')}
          disabled={disabled}
          title="Underline"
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
        <select
          className="text-xs border border-gray-300 rounded px-2 py-1 bg-white focus:outline-none focus:ring-1 focus:ring-blue-500 disabled:opacity-50 disabled:pointer-events-none"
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
        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={insertLink}
          disabled={disabled}
          title="Link"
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
          onClick={() => format('formatBlock', 'blockquote')}
          disabled={disabled}
          title="Blockquote"
        >
          <span dangerouslySetInnerHTML={{ __html: ICONS.blockquote }} />
        </button>
        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={() => format('formatBlock', 'pre')}
          disabled={disabled}
          title="Code block"
        >
          <span dangerouslySetInnerHTML={{ __html: ICONS.code }} />
        </button>
        <button
          className={`${BUTTON_STYLE} ${isFocused && 'bg-blue-50 ring-1 ring-blue-500'}`}
          onClick={() => format('insertHorizontalRule')}
          disabled={disabled}
          title="Horizontal rule"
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
        dangerouslySetInnerHTML={{ __html: value }}
        data-placeholder={placeholder}
      />
    </div>
  );
}