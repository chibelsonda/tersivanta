import {
  ArrowRight,
  BarChart3,
  BookOpen,
  Check,
  ClipboardList,
  FileText,
  GraduationCap,
  LayoutDashboard,
  WalletCards,
} from "lucide-react";
import { Link } from "react-router-dom";
import { Button } from "@/shared/components/FormControls";
import "@/features/auth/landing.css";

const features = [
  {
    icon: ClipboardList,
    title: "Admissions & enrollment",
    description:
      "Manage applications, academic advising, subject selection and official registration.",
  },
  {
    icon: BookOpen,
    title: "Academic operations",
    description:
      "Connect versioned curricula, prerequisites, class schedules and faculty workloads.",
  },
  {
    icon: WalletCards,
    title: "Finance & scholarships",
    description:
      "Coordinate tuition assessments, student ledgers, payments and subsidy records.",
  },
  {
    icon: FileText,
    title: "Registrar & records",
    description:
      "Maintain student histories, transcripts, certificates and graduation evaluations.",
  },
  {
    icon: GraduationCap,
    title: "Grading & faculty",
    description:
      "Support class lists, grade encoding, academic standing and grade review.",
  },
  {
    icon: BarChart3,
    title: "Institutional reporting",
    description:
      "Explore enrollment, financial and academic insights with local reporting workflows.",
  },
];

const portals = [
  {
    icon: LayoutDashboard,
    title: "Administration",
    description: "Manage the institution, from admissions to reporting.",
    route: "/app",
  },
  {
    icon: GraduationCap,
    title: "Student",
    description: "Enroll, view grades and manage your academic journey.",
    route: "/app/portal",
  },
  {
    icon: BookOpen,
    title: "Faculty",
    description: "Manage teaching loads, classes and grades.",
    route: "/app/faculty",
  },
  {
    icon: ClipboardList,
    title: "Applicant",
    description: "Submit requirements and track your application.",
    route: "/app/admissions",
  },
];

const faqs = [
  [
    "Who is Tersivanta designed for?",
    "Philippine colleges and universities, including private institutions, SUCs and LUCs.",
  ],
  [
    "Can I explore without an account?",
    "Yes. The workspace is available with fictional sample records after signing in.",
  ],
  [
    "Does Tersivanta process real payments?",
    "No. Payments, authentication and academic transactions are simulated in this application.",
  ],
  [
    "Can the platform be customized?",
    "Yes. Shared design tokens and React components support future institutional customization and backend integration.",
  ],
];

function scrollToSection(id: string) {
  document.getElementById(id)?.scrollIntoView({
    behavior: window.matchMedia("(prefers-reduced-motion: reduce)").matches
      ? "auto"
      : "smooth",
  });
}

function PublicBrand() {
  return (
    <Link className="public-brand" to="/" aria-label="Tersivanta home">
      <span className="public-mark">T</span>
      <span>
        Tersivanta<span className="brand-period">.</span>
        <small>ACADEMIC MANAGEMENT</small>
      </span>
    </Link>
  );
}

export default function LandingPage() {
  return (
    <div className="public-site landing-reference">
      <header className="public-header">
        <div className="public-container public-nav">
          <PublicBrand />
          <nav className="public-links" aria-label="Public navigation">
            <Button onClick={() => scrollToSection("platform")} type="button">
              Platform
            </Button>
            <Button onClick={() => scrollToSection("features")} type="button">
              Capabilities
            </Button>
            <Button onClick={() => scrollToSection("portals")} type="button">
              Portals
            </Button>
          </nav>
          <div className="public-nav-actions">
            <Link className="public-signin" to="/auth/login">
              Sign in
            </Link>
            <Link className="p-button solid" to="/app">
              Explore demo <ArrowRight size={17} />
            </Link>
          </div>
        </div>
      </header>

      <main>
        <section className="public-hero">
          <div className="public-container hero-grid">
            <div className="hero-copy">
              <div className="public-kicker">
                BUILT FOR PHILIPPINE HIGHER EDUCATION
              </div>
              <h1>
                Connected campuses.
                <br />
                Better education.
              </h1>
              <p>
                One integrated platform for admissions, enrollment, academic
                operations and the entire student journey.
              </p>
              <div className="hero-actions">
                <Link className="p-button solid" to="/app">
                  Explore the platform <ArrowRight size={17} />
                </Link>
                <Link className="p-button outline" to="/auth/login">
                  Apply for admission
                </Link>
              </div>
              <div className="hero-note">
                Interactive product demo · No account required
              </div>
            </div>
            <div className="hero-photo-credit">
              CAMPUS LIFE / CONCEPT PHOTOGRAPHY
            </div>
          </div>
        </section>

        <section className="public-band">
          <div className="public-container band-grid">
            <div>
              <small>ONE CONNECTED SYSTEM</small>
              <strong>From admission to graduation.</strong>
            </div>
            <div className="band-number">
              <b>22</b>
              <span>Core modules</span>
            </div>
            <div className="band-number">
              <b>4</b>
              <span>Dedicated portals</span>
            </div>
            <div className="band-number">
              <b>6</b>
              <span>Primary workspaces</span>
            </div>
          </div>
        </section>

        <section className="public-section public-container" id="platform">
          <div className="section-intro">
            <div>
              <div className="public-kicker">01 / THE PLATFORM</div>
              <h2>
                Clarity across your
                <br />
                entire institution.
              </h2>
            </div>
            <p>
              Give administrators a shared view of enrollment, academic
              operations and student records. Connect the teams that make higher
              education work.
            </p>
          </div>
          <div className="showcase-frame">
            <div className="showcase-bar">
              <span>Tersivanta / Enrollment overview</span>
              <Link to="/app">
                Explore live demo <ArrowRight size={16} />
              </Link>
            </div>
            <img
              src="/images/dashboard-showcase.jpg"
              alt="Tersivanta administrative dashboard with enrollment analytics and navigation"
              loading="lazy"
            />
          </div>
        </section>

        <section className="public-features" id="features">
          <div className="public-section public-container">
            <div className="section-intro">
              <div>
                <div className="public-kicker">02 / CAPABILITIES</div>
                <h2>
                  Every department.
                  <br />
                  On the same page.
                </h2>
              </div>
              <p>
                Purpose-built workspaces for registrars, faculty, finance teams
                and students, with a shared academic foundation.
              </p>
            </div>
            <div className="feature-grid">
              {features.map(({ icon: Icon, title, description }, index) => (
                <article className="feature-card" key={title}>
                  <div className="feature-top">
                    <span className="feature-icon">
                      <Icon size={25} />
                    </span>
                    <small>{String(index + 1).padStart(2, "0")}</small>
                  </div>
                  <h3>{title}</h3>
                  <p>{description}</p>
                </article>
              ))}
            </div>
          </div>
        </section>

        <section className="public-section public-container local-section">
          <div
            className="local-photo"
            role="img"
            aria-label="Students collaborating in a modern university library"
          />
          <div>
            <div className="public-kicker">
              03 / DESIGNED FOR THE PHILIPPINES
            </div>
            <h2>
              Local workflows.
              <br />
              Connected by design.
            </h2>
            <p>
              Tersivanta supports configurable academic terms, Philippine
              admission documents, NSTP, tuition assessment, scholarship and
              subsidy records, and institutional reporting interfaces.
            </p>
            <div className="local-details">
              <span>
                <Check size={16} /> Regular and irregular enrollment
              </span>
              <span>
                <Check size={16} /> Curriculum versioning and subject crediting
              </span>
              <span>
                <Check size={16} /> Philippine peso financial workflows
              </span>
            </div>
            <small>
              Prototype interfaces; regulatory compliance requires institutional
              validation and backend implementation.
            </small>
          </div>
        </section>

        <section className="public-features" id="portals">
          <div className="public-section public-container">
            <div className="section-intro">
              <div>
                <div className="public-kicker">04 / YOUR WORKSPACE</div>
                <h2>A place for everyone.</h2>
              </div>
              <p>
                Explore four role-specific experiences with realistic, fictional
                academic records.
              </p>
            </div>
            <div className="portal-public-grid">
              {portals.map(({ icon: Icon, title, description, route }) => (
                <Link className="portal-public-card" key={title} to={route}>
                  <span className="feature-icon">
                    <Icon size={24} />
                  </span>
                  <h3>{title}</h3>
                  <p>{description}</p>
                  <span className="portal-arrow">
                    Open workspace <ArrowRight size={15} />
                  </span>
                </Link>
              ))}
            </div>
          </div>
        </section>

        <section className="public-section public-container faq-section">
          <div>
            <div className="public-kicker">05 / RESOURCES</div>
            <h2>
              Frequently asked
              <br />
              questions.
            </h2>
            <p>Understand what is included in the prototype.</p>
          </div>
          <div className="faq-list">
            {faqs.map(([question, answer]) => (
              <details key={question}>
                <summary>{question}</summary>
                <p>{answer}</p>
              </details>
            ))}
          </div>
        </section>

        <section className="public-cta">
          <div className="public-container cta-inner">
            <div>
              <div className="public-kicker">GET STARTED</div>
              <h2>One platform. A better academic experience.</h2>
              <p>Explore the system with sample data.</p>
            </div>
            <Link className="p-button solid" to="/app">
              Open demo workspace <ArrowRight size={17} />
            </Link>
          </div>
        </section>
      </main>

      <footer className="public-footer">
        <div className="public-container footer-grid">
          <div>
            <PublicBrand />
            <p>
              Connected academic management for Philippine higher education.
            </p>
          </div>
          <div>
            <b>Platform</b>
            <Link to="/app">Administration</Link>
            <Link to="/app/enrollment">Enrollment</Link>
            <Button onClick={() => scrollToSection("features")} type="button">
              Capabilities
            </Button>
          </div>
          <div>
            <b>Workspaces</b>
            {portals.map(({ title, route }) => (
              <Link key={title} to={route}>
                {title}
              </Link>
            ))}
          </div>
          <div>
            <b>Access</b>
            <Link to="/auth/login">Sign in</Link>
            <Link to="/auth/login">Apply for admission</Link>
            <Link to="/auth/forgot-password">Account recovery</Link>
          </div>
        </div>
        <div className="public-container footer-bottom">
          <span>© 2026 Tersivanta · Interactive prototype</span>
          <span>Built for Philippine higher education</span>
        </div>
      </footer>
    </div>
  );
}
