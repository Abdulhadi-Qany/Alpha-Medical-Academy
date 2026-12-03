import { type ReactNode, useRef, useEffect } from 'react';

export interface Tab {
  id: string;
  label: string;
  children: ReactNode;
  icon?: ReactNode;
  disabled?: boolean;
  badge?: string | number;
}

export interface TabsProps {
  tabs: Tab[];
  activeTab: string;
  onChange: (tabId: string) => void;
  variant?: 'line' | 'enclosed' | 'soft';
  orientation?: 'horizontal' | 'vertical';
  className?: string;
  tabClassName?: string;
  panelClassName?: string;
}

export function Tabs({
  tabs,
  activeTab,
  onChange,
  variant = 'line',
  orientation = 'horizontal',
  className = '',
  tabClassName = '',
  panelClassName = '',
}: TabsProps) {
  const tabRefs = useRef<(HTMLButtonElement | null)[]>([]);

  useEffect(() => {
    const activeIndex = tabs.findIndex((t) => t.id === activeTab);
    if (activeIndex >= 0 && tabRefs.current[activeIndex]) {
      tabRefs.current[activeIndex].scrollIntoView({ behavior: 'smooth', inline: 'center', block: 'nearest' });
    }
  }, [activeTab, tabs]);

  const variantStyles = {
    line: {
      container: 'border-b border-border-default',
      tab: 'relative pb-3 -mb-px font-medium text-sm transition-colors focus:outline-none focus:ring-2 focus:ring-brand-primary focus:ring-offset-2 rounded-t',
      active: 'text-brand-primary border-b-2 border-brand-primary',
      inactive: 'text-text-tertiary hover:text-text-primary',
    },
    enclosed: {
      container: '',
      tab: 'rounded-lg font-medium text-sm transition-all focus:outline-none focus:ring-2 focus:ring-brand-primary',
      active: 'bg-brand-primary text-white shadow-sm',
      inactive: 'text-text-secondary hover:bg-bg-secondary hover:text-text-primary',
    },
    soft: {
      container: '',
      tab: 'rounded-lg font-medium text-sm transition-all focus:outline-none focus:ring-2 focus:ring-brand-primary',
      active: 'bg-brand-primary-light text-brand-primary',
      inactive: 'text-text-tertiary hover:text-text-primary hover:bg-bg-secondary',
    },
  };

  const styles = variantStyles[variant];

  return (
    <div className={className}>
      <div
        role="tablist"
        aria-orientation={orientation}
        className={`${styles.container} ${orientation === 'vertical' ? 'flex flex-col gap-1' : 'flex gap-1 overflow-x-auto pb-1'}`}
      >
{tabs.map((tab, index) => (
            <button
              key={tab.id}
              ref={(el) => { tabRefs.current[index] = el ?? null; }}
              type="button"
              role="tab"
              id={`tab-${tab.id}`}
              aria-selected={activeTab === tab.id}
              aria-controls={`panel-${tab.id}`}
              tabIndex={activeTab === tab.id ? 0 : -1}
              disabled={tab.disabled}
              onClick={() => !tab.disabled && onChange(tab.id)}
              className={`${styles.tab} ${tabClassName} ${activeTab === tab.id ? styles.active : styles.inactive} ${
                tab.disabled ? 'opacity-50 cursor-not-allowed' : ''
              } ${orientation === 'vertical' ? 'w-full text-left' : 'whitespace-nowrap px-4'}`}
            >
            {tab.icon && <span className="inline-flex items-center justify-center w-5 h-5 mr-2" aria-hidden="true">{tab.icon}</span>}
            {tab.label}
            {tab.badge !== undefined && (
              <span className="ml-2 px-1.5 py-0.5 text-xs font-medium rounded-full bg-bg-tertiary text-text-tertiary">
                {tab.badge}
              </span>
            )}
          </button>
        ))}
      </div>
      <div className="mt-4">
        {tabs.map((tab) => (
          <div
            key={tab.id}
            role="tabpanel"
            id={`panel-${tab.id}`}
            aria-labelledby={`tab-${tab.id}`}
            hidden={activeTab !== tab.id}
            className={panelClassName}
          >
            {tab.id === activeTab && tab.children}
          </div>
        ))}
      </div>
    </div>
  );
}