import { type ReactNode, useState, useRef, useEffect } from 'react';
import { ChevronDown, Check } from 'lucide-react';
import { createPortal } from 'react-dom';

export interface DropdownItem {
  label: string;
  value: string;
  icon?: ReactNode;
  disabled?: boolean;
  dangerous?: boolean;
  divider?: boolean;
}

export interface DropdownProps {
  trigger: ReactNode;
  items: DropdownItem[];
  onSelect: (value: string, item: DropdownItem) => void;
  placeholder?: string;
  value?: string;
  disabled?: boolean;
  className?: string;
  menuClassName?: string;
  position?: 'bottom' | 'top' | 'left' | 'right';
  align?: 'start' | 'end' | 'center';
  maxHeight?: string;
  searchable?: boolean;
  searchPlaceholder?: string;
}

export function Dropdown({
  trigger,
  items,
  onSelect,
  placeholder,
  value,
  disabled = false,
  className = '',
  menuClassName = '',
  position = 'bottom',
  align = 'start',
  maxHeight = '280px',
  searchable = false,
  searchPlaceholder = 'Search...',
}: DropdownProps) {
  const [isOpen, setIsOpen] = useState(false);
  const [searchQuery, setSearchQuery] = useState('');
  const dropdownRef = useRef<HTMLDivElement>(null);
  const triggerRef = useRef<HTMLButtonElement>(null);
  const menuRef = useRef<HTMLDivElement>(null);

  const filteredItems = searchable
    ? items.filter((item) =>
        item.label.toLowerCase().includes(searchQuery.toLowerCase())
      )
    : items;

  useEffect(() => {
    const handleClickOutside = (e: MouseEvent) => {
      if (dropdownRef.current && !dropdownRef.current.contains(e.target as Node)) {
        setIsOpen(false);
      }
    };

    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.key === 'Escape') {
        setIsOpen(false);
        triggerRef.current?.focus();
      }
    };

    if (isOpen) {
      document.addEventListener('mousedown', handleClickOutside);
      document.addEventListener('keydown', handleKeyDown);
    }

    return () => {
      document.removeEventListener('mousedown', handleClickOutside);
      document.removeEventListener('keydown', handleKeyDown);
    };
  }, [isOpen]);

  const handleItemClick = (item: DropdownItem) => {
    if (!item.disabled && !item.divider) {
      onSelect(item.value, item);
      setIsOpen(false);
    }
  };

  const positionStyles = {
    bottom: 'top-full mt-1',
    top: 'bottom-full mb-1',
    left: 'right-full mr-1',
    right: 'left-full ml-1',
  };

  const alignStyles = {
    start: 'left-0',
    end: 'right-0',
    center: 'left-1/2 -translate-x-1/2',
  };

  const getItemClassName = (item: DropdownItem): string => {
    let base = 'w-full px-3 py-2 text-sm flex items-center gap-2 transition-colors ';
    if (item.disabled) {
      base += 'opacity-50 cursor-not-allowed text-text-tertiary';
    } else if (item.dangerous) {
      base += 'text-status-error hover:bg-status-error-bg';
    } else {
      base += 'text-text-primary hover:bg-bg-secondary';
    }
    if (value === item.value) {
      base += ' bg-brand-primary-light';
    }
    return base;
  };

  const menuContent = (
    <div
      ref={menuRef}
      className={`absolute z-50 min-w-[200px] max-h-[${maxHeight}] overflow-auto rounded-lg border border-border-default bg-bg-primary shadow-lg py-1 ${menuClassName} ${positionStyles[position]} ${alignStyles[align]}`}
      role="menu"
      aria-orientation="vertical"
    >
      {searchable && (
        <div className="px-2 py-1 border-b border-border-subtle sticky top-0 bg-bg-primary">
          <input
            type="text"
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            placeholder={searchPlaceholder}
            className="w-full px-3 py-1.5 text-sm border border-border-default rounded-md bg-bg-primary focus:outline-none focus:ring-2 focus:ring-brand-primary"
            autoFocus
          />
        </div>
      )}
      {filteredItems.length === 0 ? (
        <div className="px-3 py-2 text-sm text-text-tertiary" role="none">
          No options found
        </div>
      ) : (
        filteredItems.map((item, index) => (
          item.divider ? (
            <div key={`divider-${index}`} className="border-t border-border-subtle my-1" role="separator" />
          ) : (
            <button
              key={item.value}
              type="button"
              onClick={() => handleItemClick(item)}
              disabled={item.disabled}
              className={getItemClassName(item)}
              role="menuitem"
              aria-selected={value === item.value}
              aria-disabled={item.disabled}
            >
              {item.icon && <span className="w-4 h-4 flex-shrink-0" aria-hidden="true">{item.icon}</span>}
              <span className="flex-1 text-left">{item.label}</span>
              {value === item.value && <Check className="w-4 h-4 text-brand-primary flex-shrink-0" aria-hidden="true" />}
            </button>
          )
        ))
      )}
    </div>
  );

  return (
    <div ref={dropdownRef} className={`relative inline-block ${className}`}>
      <button
        ref={triggerRef}
        type="button"
        onClick={() => !disabled && setIsOpen(!isOpen)}
        disabled={disabled}
        className="inline-flex items-center justify-between gap-2 px-4 py-2.5 text-sm font-medium rounded-md border border-border-default bg-bg-primary text-text-primary hover:bg-bg-secondary focus:outline-none focus:ring-2 focus:ring-brand-primary disabled:opacity-50 disabled:cursor-not-allowed"
        aria-haspopup="true"
        aria-expanded={isOpen}
        aria-label={placeholder}
      >
        {typeof trigger === 'string' ? trigger : trigger}
        <ChevronDown className={`w-4 h-4 transition-transform ${isOpen ? 'rotate-180' : ''}`} aria-hidden="true" />
      </button>
      {isOpen && createPortal(menuContent, document.body)}
    </div>
  );
}