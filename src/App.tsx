import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { BrowserRouter, Navigate, Route, Routes } from "react-router-dom";
import AppLayout from "@/app/layouts/AppLayout";
import { lazy, Suspense, type ReactNode } from "react";
import { canOpenWorkspace } from "@/app/workspaceAccess";
import { authTokenKey, getAuthenticatedUser } from "@/shared/api/client";
import { LoadingBlock } from "@/shared/components/AsyncState";

const LandingPage = lazy(() => import("@/features/auth/LandingPage"));
const LoginPage = lazy(() => import("@/features/auth/LoginPage"));
const ForgotPasswordPage = lazy(
  () => import("@/features/auth/ForgotPasswordPage"),
);
const ResetPasswordPage = lazy(
  () => import("@/features/auth/ResetPasswordPage"),
);
const VerifyEmailPage = lazy(() => import("@/features/auth/VerifyEmailPage"));
const DashboardPage = lazy(() => import("@/features/dashboard/DashboardPage"));
const EnrollmentPage = lazy(
  () => import("@/features/enrollment/EnrollmentPage"),
);
const AcademicCatalogPage = lazy(
  () => import("@/features/academics/AcademicCatalogPage"),
);
const AdmissionsPage = lazy(
  () => import("@/features/admissions/AdmissionsPage"),
);
const SchedulingPage = lazy(
  () => import("@/features/scheduling/SchedulingPage"),
);
const FacultyGradingPage = lazy(
  () => import("@/features/faculty/FacultyGradingPage"),
);
const FinancePage = lazy(() => import("@/features/finance/FinancePage"));
const ScholarshipsPage = lazy(
  () => import("@/features/scholarships/ScholarshipsPage"),
);
const StudentProfilePage = lazy(
  () => import("@/features/students/StudentProfilePage"),
);
const WorkspacePage = lazy(() => import("@/features/workspaces/WorkspacePage"));
const RegistrarPage = lazy(() => import("@/features/registrar/RegistrarPage"));
const GraduationPage = lazy(
  () => import("@/features/graduation/GraduationPage"),
);
const ServicesPage = lazy(() => import("@/features/services/ServicesPage"));
const ReportsPage = lazy(() => import("@/features/reports/ReportsPage"));
const AdministrationPage = lazy(
  () => import("@/features/administration/AdministrationPage"),
);
const PortalPage = lazy(() => import("@/features/portals/PortalPage"));
const RegisterApplicantPage = lazy(
  () => import("@/features/auth/RegisterApplicantPage"),
);
const RegistrationPage = lazy(
  () => import("@/features/enrollment/RegistrationPage"),
);

const NotificationsPage = lazy(
  () => import("@/features/notifications/NotificationsPage"),
);

const PaymentReceiptPage = lazy(
  () => import("@/features/finance/PaymentReceiptPage"),
);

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

function Workspace({ path, children }: { path: string; children: ReactNode }) {
  return canOpenWorkspace(getAuthenticatedUser()?.role, path) ? (
    children
  ) : (
    <Navigate to="/app/portal" replace />
  );
}

export default function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <BrowserRouter>
        <Suspense fallback={<LoadingBlock />}>
          <Routes>
            <Route path="/" element={<LandingPage />} />
            <Route path="/auth/login" element={<LoginPage />} />
            <Route
              path="/auth/register-applicant"
              element={<RegisterApplicantPage />}
            />
            <Route
              path="/auth/forgot-password"
              element={<ForgotPasswordPage />}
            />
            <Route
              path="/auth/reset-password"
              element={<ResetPasswordPage />}
            />
            <Route path="/auth/verify-email" element={<VerifyEmailPage />} />
            <Route path="/app" element={<ProtectedRoute />}>
              <Route
                index
                element={
                  <Workspace path="/app">
                    <DashboardPage />
                  </Workspace>
                }
              />
              <Route
                path="payment-receipts/:publicId"
                element={<PaymentReceiptPage />}
              />
              <Route path="notifications" element={<NotificationsPage />} />
              <Route path="portal" element={<PortalPage />} />
              <Route
                path="students"
                element={
                  <Workspace path="/app/students">
                    <WorkspacePage />
                  </Workspace>
                }
              />
              <Route
                path="students/:publicId"
                element={
                  <Workspace path="/app/students">
                    <StudentProfilePage />
                  </Workspace>
                }
              />
              <Route
                path="admissions"
                element={
                  <Workspace path="/app/admissions">
                    <AdmissionsPage />
                  </Workspace>
                }
              />
              <Route
                path="enrollment"
                element={
                  <Workspace path="/app/enrollment">
                    <EnrollmentPage />
                  </Workspace>
                }
              />
              <Route
                path="enrollment/:publicId/registration"
                element={
                  <Workspace path="/app/enrollment">
                    <RegistrationPage />
                  </Workspace>
                }
              />
              <Route
                path="academics"
                element={
                  <Workspace path="/app/academics">
                    <AcademicCatalogPage />
                  </Workspace>
                }
              />
              <Route
                path="scheduling"
                element={
                  <Workspace path="/app/scheduling">
                    <SchedulingPage />
                  </Workspace>
                }
              />
              <Route
                path="faculty"
                element={
                  <Workspace path="/app/faculty">
                    <FacultyGradingPage />
                  </Workspace>
                }
              />
              <Route
                path="finance"
                element={
                  <Workspace path="/app/finance">
                    <FinancePage />
                  </Workspace>
                }
              />
              <Route
                path="scholarships"
                element={
                  <Workspace path="/app/scholarships">
                    <ScholarshipsPage />
                  </Workspace>
                }
              />
              <Route
                path="registrar"
                element={
                  <Workspace path="/app/registrar">
                    <RegistrarPage />
                  </Workspace>
                }
              />
              <Route
                path="graduation"
                element={
                  <Workspace path="/app/graduation">
                    <GraduationPage />
                  </Workspace>
                }
              />
              <Route
                path="services"
                element={
                  <Workspace path="/app/services">
                    <ServicesPage />
                  </Workspace>
                }
              />
              <Route
                path="reports"
                element={
                  <Workspace path="/app/reports">
                    <ReportsPage />
                  </Workspace>
                }
              />
              <Route
                path="settings"
                element={
                  <Workspace path="/app/settings">
                    <AdministrationPage />
                  </Workspace>
                }
              />
            </Route>
            <Route path="*" element={<Navigate to="/" replace />} />
          </Routes>
        </Suspense>
      </BrowserRouter>
    </QueryClientProvider>
  );
}
