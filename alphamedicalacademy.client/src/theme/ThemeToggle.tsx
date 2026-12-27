import { useTheme } from './themeContext';

interface ThemeToggleProps {
  ariaLabel?: string;
  label?: string;
  labels?: {
    light: string;
    dark: string;
    system: string;
  };
}

export function ThemeToggle({ ariaLabel = 'Theme preference', label = 'Theme', labels }: ThemeToggleProps) {
  const { mode, setMode } = useTheme();
  const optionLabels = labels ?? { light: 'Light', dark: 'Dark', system: 'System' };
  return (
    <label className="theme-toggle">
      <span>{label}</span>
      <select aria-label={ariaLabel} value={mode} onChange={(event) => setMode(event.target.value as 'light' | 'dark' | 'system')}>
        <option value="light">{optionLabels.light}</option>
        <option value="dark">{optionLabels.dark}</option>
        <option value="system">{optionLabels.system}</option>
      </select>
    </label>
  );
}
