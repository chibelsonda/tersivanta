import { useEffect } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { NavLink, Outlet, useLocation } from "react-router-dom";
import {
  Award,
  BarChart3,
  Bell,
  BookOpen,
  Building2,
  CalendarDays,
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
  Settings,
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
import { Button } from "@/shared/components/FormControls";
import { canOpenWorkspace } from "@/app/workspaceAccess";

const sections = [
  {
    label: "Overview",
    items: [
      { label: "Dashboard", to: "/app", icon: LayoutDashboard },
      { label: "My portal", to: "/app/portal", icon: UserRound },
      { label: "Notifications", to: "/app/notifications", icon: Bell },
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
  const client = useQueryClient();
  const user = getAuthenticatedUser();
  const home = canOpenWorkspace(user?.role, "/app") ? "/app" : "/app/portal";
  const visibleSections = sections
    .map((section) => ({
      ...section,
      items: section.items.filter((item) =>
        canOpenWorkspace(user?.role, item.to),
      ),
    }))
    .filter((section) => section.items.length);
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
    await client.cancelQueries();
    client.clear();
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
            to={home}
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
        {!ui.collapsed && user?.institutionName && (
          <div className="institution-switcher">
            <Building2 size={16} />
            <div>
              <small>Institution</small>
              <strong>{user.institutionName}</strong>
            </div>
          </div>
        )}
        <nav className="side-nav" aria-label="Application navigation">
          {visibleSections.map((section) => (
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
