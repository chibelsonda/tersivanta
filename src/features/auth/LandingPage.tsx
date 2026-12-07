import {
  ArrowRight,
  BookOpen,
  CheckCircle2,
  ClipboardList,
  GraduationCap,
  LayoutDashboard,
  ShieldCheck,
  WalletCards,
} from "lucide-react";
import { Link } from "react-router-dom";

export default function LandingPage() {
  return (
    <div className="public-site">
      <header className="public-nav">
        <div className="brand-mark">
          <span className="brand-symbol">T</span>
          <span>tersivanta</span>
        </div>
        <nav>
          <a href="#platform">Platform</a>
          <a href="#capabilities">Capabilities</a>
          <a href="#portals">Portals</a>
          <Link to="/auth/login" className="button secondary">
            Sign in <ArrowRight size={15} />
          </Link>
        </nav>
      </header>
      <main>
        <section className="hero">
          <div className="hero-copy">
            <p className="eyebrow">CONNECTED HIGHER EDUCATION</p>
            <h1>
              One campus.
              <br />
              <em>Every journey.</em>
            </h1>
            <p className="hero-lead">
              Tersivanta brings admissions, academics, enrollment and student
              services together in one calm, connected workspace for Philippine
              higher education.
            </p>
            <div className="hero-actions">
              <Link to="/app" className="button primary">
                Explore workspace <ArrowRight size={16} />
              </Link>
              <a className="text-link" href="#capabilities">
                See what’s inside <ArrowRight size={15} />
              </a>
            </div>
            <div className="hero-proof">
              <CheckCircle2 size={16} /> Built for colleges, universities, SUCs
              and LUCs
            </div>
          </div>
          <div className="hero-art">
            <img
              src="/images/campus-hero.jpg"
              alt="Students walking across a university campus"
            />
            <div className="hero-card">
              <span className="live-dot" />
              <div>
                <strong>Academic year 2026–2027</strong>
                <small>Enrollment is in motion</small>
              </div>
              <ArrowRight size={16} />
            </div>
          </div>
        </section>
        <section id="platform" className="statement">
          <p className="eyebrow">THE TERSIVANTA PLATFORM</p>
          <h2>
            The work of education,
            <br />
            <em>in one rhythm.</em>
          </h2>
          <p>
            From the first application to graduation day, every record, decision
            and next step stays connected.
          </p>
        </section>
        <section id="capabilities" className="capability-grid">
          <article>
            <ClipboardList size={23} />
            <h3>Admissions & enrollment</h3>
            <p>
              Guide applications, eligibility, subject selection and official
              registration with clear workflows.
            </p>
          </article>
          <article>
            <BookOpen size={23} />
            <h3>Academic operations</h3>
            <p>
              Keep programs, curricula, prerequisites, schedules and faculty
              work in sync.
            </p>
          </article>
          <article>
            <WalletCards size={23} />
            <h3>Finance & scholarships</h3>
            <p>
              Connect assessments, ledgers, collections and configurable student
              aid policies.
            </p>
          </article>
          <article>
            <ShieldCheck size={23} />
            <h3>Secure by design</h3>
            <p>
              Scope every record, action and export to the authorized
              institution and campus.
            </p>
          </article>
        </section>
        <section id="portals" className="portal-band">
          <div>
            <p className="eyebrow">ONE PLATFORM, MANY PERSPECTIVES</p>
            <h2>
              Designed for the people
              <br />
              who move learning forward.
            </h2>
          </div>
          <div className="portal-list">
            <div>
              <LayoutDashboard size={20} />
              <span>
                <strong>Administration</strong>
                <small>See the institution clearly.</small>
              </span>
            </div>
            <div>
              <GraduationCap size={20} />
              <span>
                <strong>Students</strong>
                <small>Own every next step.</small>
              </span>
            </div>
            <div>
              <BookOpen size={20} />
              <span>
                <strong>Faculty</strong>
                <small>Teach with context.</small>
              </span>
            </div>
          </div>
        </section>
      </main>
      <footer>
        <span>© 2026 Tersivanta</span>
        <span>
          Connected academic management for Philippine higher education.
        </span>
      </footer>
    </div>
  );
}
