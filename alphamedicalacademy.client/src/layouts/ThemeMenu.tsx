import { useEffect, useRef, useState } from 'react';
import { ChevronDown, Monitor, Moon, Sun } from 'lucide-react';
import { useTheme } from '../theme/themeContext';

type ThemeMode = 'light' | 'dark' | 'system';

interface ThemeMenuProps {
  ariaLabel: string;
  labels: {
    light: string;
    dark: string;
    system: string;
  };
}

const OPTIONS: { value: ThemeMode; icon: typeof Sun }[] = [
  { value: 'light', icon: Sun },
  { value: 'dark', icon: Moon },
  { value: 'system', icon: Monitor },
];

export function ThemeMenu({ ariaLabel, labels }: ThemeMenuProps) {
  const { mode, setMode } = useTheme();
  const [open, setOpen] = useState(false);
  const containerRef = useRef<HTMLDivElement>(null);
  const current = (['light', 'dark', 'system'].includes(mode) ? mode : 'system') as ThemeMode;
  const CurrentIcon = OPTIONS.find((option) => option.value === current)?.icon ?? Monitor;

  useEffect(() => {
    if (!open) return;
    const handlePointer = (event: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(event.target as Node)) setOpen(false);
    };
    const handleKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setOpen(false);
    };
    document.addEventListener('mousedown', handlePointer);
    document.addEventListener('keydown', handleKey);
    return () => {
      document.removeEventListener('mousedown', handlePointer);
      document.removeEventListener('keydown', handleKey);
    };
  }, [open]);

  return (
    <div className="language-selector shell-menu" ref={containerRef}>
      <button
        type="button"
        className={`lang-trigger ${open ? 'open' : ''}`}
        aria-expanded={open}
        aria-haspopup="menu"
        aria-label={`${ariaLabel}: ${labels[current]}`}
        title={ariaLabel}
        onClick={() => setOpen((value) => !value)}
      >
        <span className="shell-menu-icon" aria-hidden="true"><CurrentIcon size={16} /></span>
        <span className="shell-trigger-label">{labels[current]}</span>
        <span className="lang-chevron" aria-hidden="true"><ChevronDown size={16} /></span>
      </button>
      {open && (
        <div className="lang-dropdown" role="menu" aria-label={ariaLabel}>
          {OPTIONS.map((option) => {
            const Icon = option.icon;
            return (
              <button
                key={option.value}
                type="button"
                role="menuitemradio"
                aria-checked={current === option.value}
                className={`lang-option ${current === option.value ? 'active' : ''}`}
                onClick={() => { setMode(option.value); setOpen(false); }}
              >
                <span className="shell-menu-icon" aria-hidden="true"><Icon size={16} /></span>
                <span className="lang-native">{labels[option.value]}</span>
              </button>
            );
          })}
        </div>
      )}
    </div>
  );
}
