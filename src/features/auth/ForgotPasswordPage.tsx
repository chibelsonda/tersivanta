import { useState } from "react";
import { Link } from "react-router-dom";
import AuthShell from "@/features/auth/AuthShell";
import { authApi } from "@/features/auth/authApi";
import { Button, Input } from "@/shared/components/FormControls";

export default function ForgotPasswordPage() {
  const [email, setEmail] = useState("");
  const [developmentToken, setDevelopmentToken] = useState<string | null>(null);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setBusy(true);
    setError("");
    setDevelopmentToken(null);
    try {
      const response = await authApi.requestPasswordReset(email);
      setMessage(response.message);
      setDevelopmentToken(response.developmentToken ?? null);
    } catch (requestError) {
      setError(
        requestError instanceof Error
          ? requestError.message
          : "Unable to prepare password reset instructions.",
      );
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell
      eyebrow="ACCOUNT RECOVERY"
      title="Reset your password."
      description="Enter your institutional email and we’ll prepare a secure, time-limited reset link."
    >
      {error && <div className="login-error">{error}</div>}
      {message && <div className="auth-note">{message}</div>}
      <form onSubmit={submit}>
        <label>
          Email address
          <Input
            required
            type="email"
            value={email}
            onChange={(event) => setEmail(event.target.value)}
            placeholder="name@institution.edu.ph"
          />
        </label>
        <Button className="button primary full" disabled={busy} type="submit">
          {busy ? "Preparing instructions…" : "Request password reset"}
        </Button>
      </form>
      {developmentToken && (
        <p className="auth-note">
          Development mode:{" "}
          <Link
            to={
              "/auth/reset-password?token=" +
              encodeURIComponent(developmentToken)
            }
          >
            Continue to reset password
          </Link>
        </p>
      )}
      <p
        className="form-row"
        style={{ justifyContent: "center", marginTop: 20 }}
      >
        <Link to="/auth/login">Return to sign in</Link>
      </p>
    </AuthShell>
  );
}
