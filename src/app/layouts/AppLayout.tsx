import { useEffect, useState } from "react";
import { NavLink, Outlet, useLocation } from "react-router-dom";
import {
  Award,
  BarChart3,
  Bell,
  BookOpen,
  Building2,
  CalendarDays,
  ChevronDown,
  ClipboardList,
  FileText,
  GraduationCap,
  Headphones,
  LayoutDashboard,
  LogOut,
  Menu,
  Moon,
  PanelLeftClose,
  PanelLeftOpen,
  Search,
  Settings,
  ShieldCheck,
  Sun,
  UserRound,
  Users,
  WalletCards,
  X,
} from "lucide-react";
import { useUiStore } from "@/stores/ui";
import { authApi } from "@/features/auth/authApi";
import { getAuthenticatedUser } from "@/shared/api/client";
import { useNavigate } from "react-router-dom";
import { Button, Input, Select } from "@/shared/components/FormControls";

const sections = [
  {
    label: "Overview",
    items: [
      { label: "Dashboard", to: "/app", icon: LayoutDashboard },
      { label: "My portal", to: "/app/portal", icon: UserRound },
    ],
  },
  {
    label: "Academic operations",
    items: [
      { label: "Admissions", to: "/app/admissions", icon: ClipboardList },
      { label: "Students", to: "/app/students", icon: Users },
      { label: "Enrollment", to: "/app/enrollment", icon: GraduationCap },
      { label: "Academics", to: "/app/academics", icon: BookOpen },
      { label: "Scheduling", to: "/app/scheduling", icon: CalendarDays },
      { label: "Faculty & grading", to: "/app/faculty", icon: UserRound },
    ],
  },
  {
    label: "Institutional services",
    items: [
      { label: "Finance", to: "/app/finance", icon: WalletCards },
      { label: "Scholarships", to: "/app/scholarships", icon: Award },
      { label: "Registrar", to: "/app/registrar", icon: FileText },
      { label: "Graduation", to: "/app/graduation", icon: GraduationCap },
      { label: "Services", to: "/app/services", icon: Headphones },
      { label: "Reports", to: "/app/reports", icon: BarChart3 },
    ],
  },
  {
    label: "Administration",
    items: [{ label: "Settings", to: "/app/settings", icon: Settings }],
  },
];

export default function AppLayout() {
  const ui = useUiStore();
  const closeMobile = useUiStore((state) => state.closeMobile);
  const location = useLocation();
  const navigate = useNavigate();
  const [search, setSearch] = useState("");
  const user = getAuthenticatedUser();
  const [term, setTerm] = useState("First Semester");
  const avatarText = (user?.displayName ?? "User")
    .split(" ")
    .map((part) => part[0])
    .join("")
    .slice(0, 2)
    .toUpperCase();
  const title =
    sections
      .flatMap((section) => section.items)
      .find(
        (item) =>
          location.pathname === item.to ||
          (item.to !== "/app" && location.pathname.startsWith(`${item.to}/`)),
      )?.label ?? "Dashboard";

  useEffect(() => {
    closeMobile();
  }, [closeMobile, location.pathname]);

  async function logout() {
    await authApi.revokeRefreshSession();
    navigate("/auth/login", { replace: true });
  }

  return (
    <div
      className={`app-shell template-shell ${ui.collapsed ? "is-collapsed" : ""}`}
    >
      {ui.mobileOpen && (
        <div className="mobile-scrim" onClick={ui.closeMobile} />
      )}
      <aside
        className={`sidebar template-sidebar ${ui.mobileOpen ? "mobile-open" : ""}`}
      >
        <div className="sidebar-brand">
          <NavLink
            to="/app"
            className="brand-mark template-brand"
            aria-label="Tersivanta dashboard"
          >
            <span className="brand-symbol">T</span>
            {!ui.collapsed && (
              <span>
                <strong>
                  Tersivanta<span className="brand-period">.</span>
                </strong>
                <small>ACADEMIC MANAGEMENT</small>
              </span>
            )}
          </NavLink>
          <Button
            className="icon-button mobile-only"
            aria-label="Close navigation"
            onClick={ui.closeMobile}
          >
            <X size={18} />
          </Button>
        </div>
        {!ui.collapsed && (
          <div className="institution-switcher">
            <Building2 size={16} />
            <div>
              <small>Institution</small>
              <strong>Northbridge University</strong>
            </div>
            <ChevronDown size={15} />
          </div>
        )}
        <nav className="side-nav" aria-label="Application navigation">
          {sections.map((section) => (
            <div key={section.label} className="nav-section">
              <p className="nav-label">{!ui.collapsed && section.label}</p>
              {section.items.map((item) => {
                const Icon = item.icon;
                return (
                  <NavLink
                    key={item.to}
                    to={item.to}
                    end={item.to === "/app"}
                    className={({ isActive }) =>
                      `nav-item ${isActive ? "active" : ""}`
                    }
                    title={ui.collapsed ? item.label : undefined}
                  >
                    <Icon size={18} strokeWidth={1.8} />
                    {!ui.collapsed && <span>{item.label}</span>}
                  </NavLink>
                );
              })}
            </div>
          ))}
        </nav>
        <div className="sidebar-footer">
          <div className="sidebar-user">
            <span className="avatar">{avatarText}</span>
            {!ui.collapsed && (
              <span>
                <strong>{user?.displayName ?? "Authenticated user"}</strong>
                <small>{user?.role ?? "Workspace user"}</small>
              </span>
            )}
          </div>
          <Button className="nav-item" onClick={ui.toggleDark}>
            <>{ui.dark ? <Sun size={18} /> : <Moon size={18} />}</>
            {!ui.collapsed && (
              <span>{ui.dark ? "Light theme" : "Dark theme"}</span>
            )}
          </Button>
          <Button className="nav-item" onClick={ui.toggleSidebar}>
            {ui.collapsed ? (
              <PanelLeftOpen size={18} />
            ) : (
              <PanelLeftClose size={18} />
            )}
            {!ui.collapsed && <span>Collapse menu</span>}
          </Button>
          <Button className="nav-item" onClick={() => void logout()}>
            <LogOut size={18} />
            {!ui.collapsed && <span>Sign out</span>}
          </Button>
        </div>
      </aside>
      <main className="app-main">
        <header className="topbar template-topbar">
          <Button
            className="icon-button mobile-only"
            aria-label="Open navigation"
            onClick={ui.toggleMobile}
          >
            <Menu size={20} />
          </Button>
          <div className="breadcrumbs">
            <span>Tersivanta</span>
            <span>/</span>
            <strong>{title}</strong>
          </div>
          <div className="topbar-actions">
            <div className="academic-context">
              <Button className="context-campus" title="Current institution">
                <Building2 size={15} />
                <span>Northbridge University</span>
                <ChevronDown size={12} />
              </Button>
              <label className="context-term">
                <CalendarDays size={15} />
                <span>2026–2027</span>
                <Select
                  aria-label="Academic term"
                  value={term}
                  onChange={(event) => setTerm(event.target.value)}
                >
                  <option>First Semester</option>
                  <option>Second Semester</option>
                  <option>Midyear</option>
                </Select>
              </label>
            </div>
            <label className="global-search">
              <Search size={16} />
              <Input
                value={search}
                onChange={(event) => setSearch(event.target.value)}
                placeholder="Search anything..."
                aria-label="Search records"
              />
              <kbd>Ctrl K</kbd>
            </label>
            <Button className="icon-button" title="Security center">
              <ShieldCheck size={18} />
            </Button>
            <Button
              className="icon-button notification-button"
              title="Notifications"
            >
              <Bell size={18} />
              <i className="notification-dot" />
            </Button>
            <div className="user-menu">
              <span className="avatar">
                {(user?.displayName ?? "User")
                  .split(" ")
                  .map((part) => part[0])
                  .join("")
                  .slice(0, 2)
                  .toUpperCase()}
              </span>
              <div className="user-copy">
                <strong>{user?.displayName ?? "Authenticated user"}</strong>
                <small>{user?.role ?? "Workspace user"}</small>
              </div>
              <ChevronDown size={15} />
            </div>
          </div>
        </header>
        <div className="page-wrap">
          <Outlet />
        </div>
        <footer className="workspace-footer">
          <span>Tersivanta · Academic management</span>
          <span>Institution workspace · Scoped records</span>
        </footer>
      </main>
    </div>
  );
}
