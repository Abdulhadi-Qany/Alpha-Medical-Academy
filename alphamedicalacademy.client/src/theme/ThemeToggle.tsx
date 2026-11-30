import { useTheme } from './themeContext';

export function ThemeToggle() {
  const { mode, setMode, effectiveTheme } = useTheme();
  return (
    <label className="theme-toggle">
      <span>Theme</span>
      <select aria-label="Theme preference" value={mode} onChange={(event) => setMode(event.target.value as 'light' | 'dark' | 'system')}>
        <option value="light">Light</option>
        <option value="dark">Dark</option>
        <option value="system">System ({effectiveTheme})</option>
      </select>
    </label>
  );
}
