import { useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import AuthShell from "@/features/auth/AuthShell";
import { authApi } from "@/features/auth/authApi";
import { Button, Input } from "@/shared/components/FormControls";

export default function ResetPasswordPage() {
  const [searchParams] = useSearchParams();
  const [token, setToken] = useState(searchParams.get("token") ?? "");
  const [password, setPassword] = useState("");
  const [confirmation, setConfirmation] = useState("");
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError("");
    setMessage("");
    if (password.length < 8) {
      setError("Your password must be at least 8 characters.");
      return;
    }
    if (password !== confirmation) {
      setError("The password confirmation does not match.");
      return;
    }
    setBusy(true);
    try {
      const response = await authApi.resetPassword(token, password);
      setMessage(response.message);
      setPassword("");
      setConfirmation("");
    } catch (requestError) {
      setError(
        requestError instanceof Error
          ? requestError.message
          : "The reset link is invalid or expired.",
      );
    } finally {
      setBusy(false);
    }
  }

  return (
    <AuthShell
      eyebrow="ACCOUNT RECOVERY"
      title="Choose a new password."
      description="Use the secure reset token from your email. The token can only be used once."
    >
      {error && <div className="login-error">{error}</div>}
      {message && <div className="auth-note">{message}</div>}
      <form onSubmit={submit}>
        <label>
          Reset token
          <Input
            required
            value={token}
            onChange={(event) => setToken(event.target.value)}
            placeholder="Paste your reset token"
          />
        </label>
        <label>
          New password
          <Input
            required
            minLength={8}
            maxLength={128}
            type="password"
            value={password}
            onChange={(event) => setPassword(event.target.value)}
            placeholder="At least 8 characters"
          />
        </label>
        <label>
          Confirm new password
          <Input
            required
            minLength={8}
            maxLength={128}
            type="password"
            value={confirmation}
            onChange={(event) => setConfirmation(event.target.value)}
            placeholder="Enter the password again"
          />
        </label>
        <Button className="button primary full" disabled={busy} type="submit">
          {busy ? "Updating password…" : "Update password"}
        </Button>
      </form>
      {message && (
        <p
          className="form-row"
          style={{ justifyContent: "center", marginTop: 20 }}
        >
          <Link to="/auth/login">Continue to sign in</Link>
        </p>
      )}
    </AuthShell>
  );
}
