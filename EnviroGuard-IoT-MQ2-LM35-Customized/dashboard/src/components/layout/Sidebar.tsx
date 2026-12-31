import {
  Activity,
  Thermometer,
  Cpu,
  FlaskConical,
  LayoutDashboard,
  Settings,
  ShieldAlert,
  type LucideIcon,
} from "lucide-react";
import { NavLink } from "react-router-dom";

interface NavItem {
  to: string;
  label: string;
  icon: LucideIcon;
}

export const NAV_ITEMS: NavItem[] = [
  { to: "/dashboard", label: "Overview", icon: LayoutDashboard },
  { to: "/monitoring/live", label: "Live Monitoring", icon: Activity },
  { to: "/gas", label: "Gas Monitoring", icon: FlaskConical },
  { to: "/weather", label: "Temperature Monitoring", icon: Thermometer },
  { to: "/devices", label: "Device Status", icon: Cpu },
  { to: "/settings", label: "Settings", icon: Settings },
];

interface SidebarProps {
  collapsed: boolean;
  mobileOpen: boolean;
  onCloseMobile: () => void;
}

export function Sidebar({ collapsed, mobileOpen, onCloseMobile }: SidebarProps) {
  return (
    <>
      {mobileOpen && (
        <div
          className="fixed inset-0 z-30 bg-black/50 lg:hidden"
          onClick={onCloseMobile}
          aria-hidden="true"
        />
      )}
      <aside
        className={`fixed inset-y-0 left-0 z-40 flex flex-col border-r border-line bg-surface transition-transform duration-200 lg:static lg:translate-x-0 ${
          mobileOpen ? "translate-x-0" : "-translate-x-full"
        } ${collapsed ? "w-[72px]" : "w-64"}`}
        aria-label="Main navigation"
      >
        <div className="flex h-16 items-center gap-2 border-b border-line px-4">
          <span className="grid h-9 w-9 shrink-0 place-items-center rounded-lg bg-primary text-white">
            <ShieldAlert size={18} aria-hidden="true" />
          </span>
          {!collapsed && (
            <div className="min-w-0">
              <p className="truncate text-sm font-semibold text-ink">EnviroGuard IoT</p>
              <p className="truncate text-[10px] text-muted">Gas &amp; Temperature Monitor</p>
            </div>
          )}
        </div>

        <nav className="flex-1 space-y-1 overflow-y-auto p-3">
          {NAV_ITEMS.map((item) => {
            const Icon = item.icon;
            return (
              <NavLink
                key={item.to}
                to={item.to}
                onClick={onCloseMobile}
                title={collapsed ? item.label : undefined}
                className={({ isActive }) =>
                  `flex items-center gap-3 rounded-lg px-3 py-2 text-sm font-medium transition-colors ${
                    isActive
                      ? "bg-primary text-white"
                      : "text-muted hover:bg-surface-alt hover:text-ink"
                  } ${collapsed ? "justify-center px-0" : ""}`
                }
              >
                <Icon size={18} className="shrink-0" aria-hidden="true" />
                {!collapsed && <span className="truncate">{item.label}</span>}
              </NavLink>
            );
          })}
        </nav>

        {!collapsed && (
          <div className="border-t border-line p-3 text-[11px] leading-relaxed text-subtle">
            <span>Direct ESP32 connection over local Wi-Fi</span>
          </div>
        )}
      </aside>
    </>
  );
}

export default Sidebar;
