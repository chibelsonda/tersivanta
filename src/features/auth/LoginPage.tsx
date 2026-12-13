import { useQueryClient } from "@tanstack/react-query";
import { zodResolver } from "@hookform/resolvers/zod";
import { ArrowLeft, ArrowRight, Eye, EyeOff, ShieldCheck } from "lucide-react";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { Link, useNavigate } from "react-router-dom";
import { z } from "zod";
import { authApi } from "@/features/auth/authApi";
import { Button, Input } from "@/shared/components/FormControls";
import { storeAuthSession } from "@/shared/api/client";

const loginSchema = z.object({
  email: z.string().email("Enter a valid institutional email."),
  password: z.string().min(4, "Password must be at least 4 characters."),
  mfaCode: z
    .union([
      z.literal(""),
      z.string().regex(/^\d{6}$/, "Enter the 6-digit authenticator code."),
    ])
    .optional(),
});
type LoginValues = z.infer<typeof loginSchema>;

export default function LoginPage() {
  const navigate = useNavigate();
  const client = useQueryClient();
  const [showPassword, setShowPassword] = useState(false);
  const [serverError, setServerError] = useState("");
  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<LoginValues>({ resolver: zodResolver(loginSchema) });
  async function submit(values: LoginValues): Promise<void> {
    setServerError("");
    try {
      const session = await authApi.login(
        values.email,
        values.password,
        values.mfaCode,
      );
      client.clear();
      storeAuthSession(session);
      navigate(
        ["student", "applicant"].includes(session.user.role)
          ? "/app/portal"
          : "/app",
        { replace: true },
      );
    } catch (error) {
      setServerError(
        error instanceof Error ? error.message : "Unable to sign in.",
      );
    }
  }
  return (
    <div className="auth-page">
      <section className="auth-image">
        <div className="auth-image-overlay">
          <div className="brand-mark">
            <span className="brand-symbol">T</span>
            <span>tersivanta</span>
          </div>
          <div>
            <p className="eyebrow">YOUR CONNECTED CAMPUS</p>
            <h1>
              Academic work
              <br />
              <em>in motion.</em>
            </h1>
            <p>One workspace for the people who make education possible.</p>
          </div>
          <small>Philippine higher education · Concept photography</small>
        </div>
      </section>
      <section className="auth-panel">
        <div className="auth-top">
          <Link to="/">
            <ArrowLeft size={15} /> Back to home
          </Link>
          <span>SECURE WORKSPACE</span>
        </div>
        <div className="auth-form-wrap">
          <p className="eyebrow">ACADEMIC MANAGEMENT</p>
          <h2>Welcome back.</h2>
          <p className="muted-copy">
            Sign in to continue to your institution workspace.
          </p>
          {serverError && <div className="login-error">{serverError}</div>}
          <form onSubmit={handleSubmit(submit)}>
            <label>
              Email address
              <Input
                {...register("email")}
                type="email"
                placeholder="name@institution.edu.ph"
                aria-invalid={Boolean(errors.email)}
              />
              {errors.email && (
                <small className="form-error">{errors.email.message}</small>
              )}
            </label>
            <label>
              Password
              <div className="password-input">
                <Input
                  {...register("password")}
                  type={showPassword ? "text" : "password"}
                  placeholder="Enter your password"
                  aria-invalid={Boolean(errors.password)}
                />
                <Button
                  type="button"
                  aria-label={showPassword ? "Hide password" : "Show password"}
                  onClick={() => setShowPassword((value) => !value)}
                >
                  {showPassword ? <EyeOff size={18} /> : <Eye size={18} />}
                </Button>
              </div>
              {errors.password && (
                <small className="form-error">{errors.password.message}</small>
              )}
            </label>
            <div className="form-row">
              <label className="checkbox">
                <Input type="checkbox" /> Remember this device
              </label>
              <Link to="/auth/forgot-password">Forgot password?</Link>
            </div>
            <label>
              Authenticator code{" "}
              <span className="muted-copy">(if enabled)</span>
              <Input
                {...register("mfaCode")}
                inputMode="numeric"
                autoComplete="one-time-code"
                placeholder="6-digit code"
                aria-invalid={Boolean(errors.mfaCode)}
              />
              {errors.mfaCode && (
                <small className="form-error">{errors.mfaCode.message}</small>
              )}
            </label>
            <Button
              className="button primary full"
              type="submit"
              disabled={isSubmitting}
            >
              {isSubmitting ? "Signing in…" : "Sign in to workspace"}{" "}
              <ArrowRight size={16} />
            </Button>
          </form>
          <div className="auth-note">
            <ShieldCheck size={17} />
            <span>
              Authentication, session management and permissions are enforced by
              the Tersivanta API.
            </span>
          </div>
          <Link
            className="block pt-3 text-sm text-indigo-600 dark:text-indigo-400"
            to="/auth/register-applicant"
          >
            Create an applicant account
          </Link>
        </div>
        <footer>
          <span>© 2026 Tersivanta</span>
          <span>Need access? Contact your institution administrator.</span>
        </footer>
      </section>
    </div>
  );
}
