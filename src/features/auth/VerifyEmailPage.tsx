import { useEffect, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import AuthShell from "@/features/auth/AuthShell";
import { authApi } from "@/features/auth/authApi";
import { Button, Input } from "@/shared/components/FormControls";

export default function VerifyEmailPage() {
  const [searchParams] = useSearchParams();
  const [token, setToken] = useState(searchParams.get("token") ?? "");
  const [email, setEmail] = useState("");
  const [message, setMessage] = useState("");
  const [developmentToken, setDevelopmentToken] = useState<string | null>(null);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    const initialToken = searchParams.get("token");
    if (!initialToken) return;
    void verify(initialToken);
  }, [searchParams]);

  async function verify(value: string) {
    setBusy(true);
    setError("");
    try {
      const response = await authApi.verifyEmail(value);
      setMessage(response.message);
    } catch (requestError) {
      setError(
        requestError instanceof Error
          ? requestError.message
          : "The verification link is invalid or expired.",
      );
    } finally {
      setBusy(false);
    }
  }

  async function submitToken(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    await verify(token);
  }

  async function resend(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setBusy(true);
    setError("");
    setDevelopmentToken(null);
    try {
      const response = await authApi.resendEmailVerification(email);
      setMessage(response.message);
      setDevelopmentToken(response.developmentToken ?? null);
    } catch (requestError) {
      setError(
        requestError instanceof Error
          ? requestError.message
          : "Unable to prepare verification instructions.",
      );
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell
      eyebrow="EMAIL VERIFICATION"
      title="Verify your email."
      description="Confirm your institutional email address to keep account recovery and notifications secure."
    >
      {error && <div className="login-error">{error}</div>}
      {message && <div className="auth-note">{message}</div>}
      <form onSubmit={submitToken}>
        <label>
          Verification token
          <Input
            required
            value={token}
            onChange={(event) => setToken(event.target.value)}
            placeholder="Paste your verification token"
          />
        </label>
        <Button className="button primary full" disabled={busy} type="submit">
          {busy ? "Verifying…" : "Verify email"}
        </Button>
      </form>
      <div className="auth-note" style={{ marginTop: 18 }}>
        <form onSubmit={resend} style={{ width: "100%" }}>
          <label>
            Need a new link?
            <Input
              required
              type="email"
              value={email}
              onChange={(event) => setEmail(event.target.value)}
              placeholder="name@institution.edu.ph"
            />
          </label>
          <Button
            className="button secondary full"
            disabled={busy}
            type="submit"
          >
            Resend verification email
          </Button>
        </form>
      </div>
      {developmentToken && (
        <p className="auth-note">
          Development mode:{" "}
          <Link
            to={
              "/auth/verify-email?token=" + encodeURIComponent(developmentToken)
            }
          >
            Open verification link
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
