import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { BrowserRouter, Navigate, Route, Routes } from "react-router-dom";
import AppLayout from "@/app/layouts/AppLayout";
import LandingPage from "@/features/auth/LandingPage";
import LoginPage from "@/features/auth/LoginPage";
import ForgotPasswordPage from "@/features/auth/ForgotPasswordPage";
import ResetPasswordPage from "@/features/auth/ResetPasswordPage";
import VerifyEmailPage from "@/features/auth/VerifyEmailPage";
import DashboardPage from "@/features/dashboard/DashboardPage";
import EnrollmentPage from "@/features/enrollment/EnrollmentPage";
import AcademicCatalogPage from "@/features/academics/AcademicCatalogPage";
import AdmissionsPage from "@/features/admissions/AdmissionsPage";
import SchedulingPage from "@/features/scheduling/SchedulingPage";
import FacultyGradingPage from "@/features/faculty/FacultyGradingPage";
import FinancePage from "@/features/finance/FinancePage";
import ScholarshipsPage from "@/features/scholarships/ScholarshipsPage";
import StudentProfilePage from "@/features/students/StudentProfilePage";
import WorkspacePage from "@/features/workspaces/WorkspacePage";
import RegistrarPage from "@/features/registrar/RegistrarPage";
import GraduationPage from "@/features/graduation/GraduationPage";
import ServicesPage from "@/features/services/ServicesPage";
import ReportsPage from "@/features/reports/ReportsPage";
import AdministrationPage from "@/features/administration/AdministrationPage";
import PortalPage from "@/features/portals/PortalPage";
import { authTokenKey } from "@/shared/api/client";

const queryClient = new QueryClient({
  defaultOptions: { queries: { staleTime: 30_000, retry: 1 } },
});
function ProtectedRoute() {
  return sessionStorage.getItem(authTokenKey) ? (
    <AppLayout />
  ) : (
    <Navigate to="/auth/login" replace />
  );
}

export default function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <BrowserRouter>
        <Routes>
          <Route path="/" element={<LandingPage />} />
          <Route path="/auth/login" element={<LoginPage />} />
          <Route
            path="/auth/forgot-password"
            element={<ForgotPasswordPage />}
          />
          <Route path="/auth/reset-password" element={<ResetPasswordPage />} />
          <Route path="/auth/verify-email" element={<VerifyEmailPage />} />
          <Route path="/app" element={<ProtectedRoute />}>
            <Route index element={<DashboardPage />} />
            <Route path="portal" element={<PortalPage />} />
            <Route
              path="students"
              element={<WorkspacePage kind="students" />}
            />
            <Route path="students/:publicId" element={<StudentProfilePage />} />
            <Route path="admissions" element={<AdmissionsPage />} />
            <Route path="enrollment" element={<EnrollmentPage />} />
            <Route path="academics" element={<AcademicCatalogPage />} />
            <Route path="scheduling" element={<SchedulingPage />} />
            <Route path="faculty" element={<FacultyGradingPage />} />
            <Route path="finance" element={<FinancePage />} />
            <Route path="scholarships" element={<ScholarshipsPage />} />
            <Route path="registrar" element={<RegistrarPage />} />
            <Route path="graduation" element={<GraduationPage />} />
            <Route path="services" element={<ServicesPage />} />
            <Route path="reports" element={<ReportsPage />} />
            <Route path="settings" element={<AdministrationPage />} />
          </Route>
          <Route path="*" element={<Navigate to="/" replace />} />
        </Routes>
      </BrowserRouter>
    </QueryClientProvider>
  );
}
