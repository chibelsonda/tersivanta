import { ArrowLeft, ShieldCheck } from "lucide-react";
import { Link } from "react-router-dom";
import type { ReactNode } from "react";

export default function AuthShell({
  eyebrow,
  title,
  description,
  children,
}: {
  eyebrow: string;
  title: string;
  description: string;
  children: ReactNode;
}) {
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
          <small>Philippine higher education · Secure account access</small>
        </div>
      </section>
      <section className="auth-panel">
        <div className="auth-top">
          <Link to="/auth/login">
            <ArrowLeft size={15} /> Back to sign in
          </Link>
          <span>SECURE WORKSPACE</span>
        </div>
        <div className="auth-form-wrap">
          <p className="eyebrow">{eyebrow}</p>
          <h2>{title}</h2>
          <p className="muted-copy">{description}</p>
          {children}
          <div className="auth-note">
            <ShieldCheck size={17} />
            <span>
              Account actions are verified by the Tersivanta API and expire
              automatically for your protection.
            </span>
          </div>
        </div>
        <footer>
          <span>© 2026 Tersivanta</span>
          <span>Need access? Contact your institution administrator.</span>
        </footer>
      </section>
    </div>
  );
}
