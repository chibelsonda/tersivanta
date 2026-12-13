import { useState } from "react";
import {
  BookOpen,
  Building2,
  CalendarDays,
  ClipboardList,
  CircleAlert,
  GraduationCap,
  RefreshCw,
} from "lucide-react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { academicApi } from "@/features/academics/academicApi";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import { Button, Input, Select } from "@/shared/components/FormControls";
import { PageHeading } from "@/shared/components/PageHeading";

type Tab =
  | "programs"
  | "subjects"
  | "curriculum"
  | "prerequisites"
  | "terms"
  | "campuses";
export default function AcademicCatalogPage() {
  const [activeTab, setActiveTab] = useState<Tab>("programs");
  const [versionId, setVersionId] = useState("");
  const [versionName, setVersionName] = useState("");
  const [copyFrom, setCopyFrom] = useState("");
  const [isCorequisite, setIsCorequisite] = useState(false);
  const [selectedProgramId, setSelectedProgramId] = useState("");
  const [selectedSubjectId, setSelectedSubjectId] = useState("");
  const [curriculumSubjectId, setCurriculumSubjectId] = useState("");
  const [yearLevel, setYearLevel] = useState("1st year");
  const [semester, setSemester] = useState("1");
  const [isRequired, setIsRequired] = useState(true);
  const [prerequisiteSubjectId, setPrerequisiteSubjectId] = useState("");
  const [actionError, setActionError] = useState("");
  const client = useQueryClient();
  const query = useQuery({
    queryKey: ["academic-catalog"],
    queryFn: academicApi.academicCatalog,
  });
  const catalog = query.data;
  const versions =
    catalog?.curriculumVersions.filter(
      (item) => item.programPublicId === selectedProgramId,
    ) ?? [];
  const version = versions.find((item) => item.publicId === versionId);
  const canEditCourses = Boolean(version && !version.publishedAtUtc);
  const catalogMutation = useMutation({
    mutationFn: async (action: typeof academicApi.academicCatalog) => action(),
    onSuccess: (nextCatalog) => {
      client.setQueryData(["academic-catalog"], nextCatalog);
      setActionError("");
    },
  });
  const tabs = [
    { key: "programs" as const, label: "Programs", icon: GraduationCap },
    { key: "subjects" as const, label: "Subject catalog", icon: BookOpen },
    {
      key: "curriculum" as const,
      label: "Curriculum builder",
      icon: ClipboardList,
    },
    {
      key: "prerequisites" as const,
      label: "Prerequisites",
      icon: ClipboardList,
    },
    { key: "terms" as const, label: "Academic terms", icon: CalendarDays },
    { key: "campuses" as const, label: "Campuses", icon: Building2 },
  ];
  return (
    <>
      <PageHeading
        eyebrow="ACADEMICS"
        title="Academic catalog"
        description="Manage the academic structures that power admissions, advising and enrollment."
        actions={
          catalog && (
            <span className="workflow-state">
              <span className="live-dot" />
              {catalog.institution.name}
            </span>
          )
        }
      />
      {query.isError ? (
        <ErrorBanner
          title="Academic catalog is unavailable."
          message="Sign in with an institution-scoped account and connect the API to load configuration."
          onRetry={() => query.refetch()}
        />
      ) : query.isLoading ? (
        <LoadingBlock />
      ) : catalog ? (
        <>
          <div className="catalog-summary">
            <div>
              <span>Institution type</span>
              <strong>{catalog.institution.type}</strong>
            </div>
            <div>
              <span>Campuses</span>
              <strong>{catalog.campuses.length}</strong>
            </div>
            <div>
              <span>Programs</span>
              <strong>{catalog.programs.length}</strong>
            </div>
            <div>
              <span>Subjects</span>
              <strong>{catalog.subjects.length}</strong>
            </div>
          </div>
          <section className="workspace-content catalog-workspace">
            <div className="workspace-nav catalog-tabs">
              {tabs.map(({ key, label, icon: Icon }) => (
                <Button
                  key={key}
                  className={activeTab === key ? "workspace-nav-active" : ""}
                  onClick={() => setActiveTab(key)}
                >
                  <Icon size={15} /> {label}
                </Button>
              ))}
            </div>
            <div className="table-card">
              {actionError && (
                <div className="login-error m-4">{actionError}</div>
              )}
              {activeTab === "programs" && (
                <table>
                  <thead>
                    <tr>
                      <th>Program</th>
                      <th>Degree classification</th>
                      <th>Status</th>
                    </tr>
                  </thead>
                  <tbody>
                    {catalog.programs.map((program) => (
                      <tr key={program.publicId}>
                        <td>
                          <div className="person-cell">
                            <span className="catalog-icon">
                              <GraduationCap size={16} />
                            </span>
                            <span>
                              <strong>
                                {program.code} · {program.name}
                              </strong>
                              <small>Versioned curriculum configuration</small>
                            </span>
                          </div>
                        </td>
                        <td>{program.degree}</td>
                        <td>
                          <span className="status">Active</span>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
              {activeTab === "subjects" && (
                <table>
                  <thead>
                    <tr>
                      <th>Subject code</th>
                      <th>Title</th>
                      <th>Units</th>
                      <th>Curriculum use</th>
                    </tr>
                  </thead>
                  <tbody>
                    {catalog.subjects.map((subject) => (
                      <tr key={subject.publicId}>
                        <td>
                          <strong>{subject.code}</strong>
                        </td>
                        <td>{subject.title}</td>
                        <td>{subject.units}</td>
                        <td>
                          <span className="status">Cataloged</span>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
              {activeTab === "curriculum" && (
                <div className="p-5">
                  <form
                    className="grid gap-3 rounded-lg border border-slate-200 bg-slate-50 p-4 md:grid-cols-2 xl:grid-cols-5 dark:border-slate-700 dark:bg-slate-950/40"
                    onSubmit={async (event) => {
                      event.preventDefault();
                      if (
                        !selectedProgramId ||
                        !curriculumSubjectId ||
                        !canEditCourses
                      )
                        return;
                      try {
                        await catalogMutation.mutateAsync(() =>
                          academicApi.addCurriculumCourse({
                            programPublicId: selectedProgramId,
                            curriculumVersionPublicId: versionId,
                            subjectPublicId: curriculumSubjectId,
                            yearLevel,
                            semester: Number(semester),
                            isRequired,
                          }),
                        );
                      } catch (error) {
                        setActionError(
                          error instanceof Error
                            ? error.message
                            : "Unable to update the curriculum.",
                        );
                      }
                    }}
                  >
                    <label className="text-xs font-semibold text-slate-600 dark:text-slate-300">
                      Program
                      <Select
                        className="mt-2 w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-xs dark:border-slate-700 dark:bg-slate-900 dark:text-slate-100"
                        value={selectedProgramId}
                        onChange={(event) => {
                          setSelectedProgramId(event.target.value);
                          setVersionId("");
                          setCopyFrom("");
                        }}
                      >
                        <option value="">Select program</option>
                        {catalog.programs.map((program) => (
                          <option
                            key={program.publicId}
                            value={program.publicId}
                          >
                            {program.code} · {program.name}
                          </option>
                        ))}
                      </Select>
                    </label>
                    <label className="form-label">
                      Curriculum version
                      <Select
                        className="input"
                        value={versionId}
                        onChange={(event) => setVersionId(event.target.value)}
                      >
                        <option value="">Select version</option>
                        {versions.map((item) => (
                          <option key={item.publicId} value={item.publicId}>
                            {item.label}
                            {item.isCurrent
                              ? " (current)"
                              : item.publishedAtUtc
                                ? " (published)"
                                : " (draft)"}
                          </option>
                        ))}
                      </Select>
                    </label>
                    <label className="text-xs font-semibold text-slate-600 dark:text-slate-300">
                      Subject
                      <Select
                        className="mt-2 w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-xs dark:border-slate-700 dark:bg-slate-900 dark:text-slate-100"
                        value={curriculumSubjectId}
                        onChange={(event) =>
                          setCurriculumSubjectId(event.target.value)
                        }
                      >
                        <option value="">Select subject</option>
                        {catalog.subjects.map((subject) => (
                          <option
                            key={subject.publicId}
                            value={subject.publicId}
                          >
                            {subject.code} · {subject.title}
                          </option>
                        ))}
                      </Select>
                    </label>
                    <label className="text-xs font-semibold text-slate-600 dark:text-slate-300">
                      Year level
                      <Select
                        className="mt-2 w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-xs dark:border-slate-700 dark:bg-slate-900 dark:text-slate-100"
                        value={yearLevel}
                        onChange={(event) => setYearLevel(event.target.value)}
                      >
                        {[
                          "1st year",
                          "2nd year",
                          "3rd year",
                          "4th year",
                          "5th year",
                        ].map((level) => (
                          <option key={level} value={level}>
                            {level}
                          </option>
                        ))}
                      </Select>
                    </label>
                    <label className="text-xs font-semibold text-slate-600 dark:text-slate-300">
                      Semester
                      <Select
                        className="mt-2 w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-xs dark:border-slate-700 dark:bg-slate-900 dark:text-slate-100"
                        value={semester}
                        onChange={(event) => setSemester(event.target.value)}
                      >
                        <option value="1">1st semester</option>
                        <option value="2">2nd semester</option>
                        <option value="3">Summer</option>
                      </Select>
                    </label>
                    <div className="flex items-end gap-3">
                      <label className="flex items-center gap-2 pb-2 text-xs text-slate-600 dark:text-slate-300">
                        <Input
                          checked={isRequired}
                          onChange={(event) =>
                            setIsRequired(event.target.checked)
                          }
                          type="checkbox"
                        />
                        Required
                      </label>
                      <Button
                        className="button primary"
                        disabled={catalogMutation.isPending || !canEditCourses}
                        type="submit"
                      >
                        {catalogMutation.isPending ? "Adding…" : "Add course"}
                      </Button>
                    </div>
                  </form>
                  {selectedProgramId && (
                    <div className="mb-3 flex flex-wrap items-end gap-2">
                      <label className="form-label">
                        New version name
                        <Input
                          className="input"
                          value={versionName}
                          maxLength={80}
                          onChange={(event) =>
                            setVersionName(event.target.value)
                          }
                        />
                      </label>
                      <label className="form-label">
                        Copy from
                        <Select
                          className="input"
                          value={copyFrom}
                          onChange={(event) => setCopyFrom(event.target.value)}
                        >
                          <option value="">Start empty</option>
                          {versions.map((item) => (
                            <option key={item.publicId} value={item.publicId}>
                              {item.label}
                            </option>
                          ))}
                        </Select>
                      </label>
                      <Button
                        className="button secondary"
                        disabled={
                          !versionName.trim() || catalogMutation.isPending
                        }
                        onClick={() => {
                          void catalogMutation
                            .mutateAsync(() =>
                              academicApi.createVersion({
                                programPublicId: selectedProgramId,
                                label: versionName,
                                copyFromPublicId: copyFrom || undefined,
                              }),
                            )
                            .then((updated) => {
                              setVersionId(
                                updated.curriculumVersions.find(
                                  (item) =>
                                    item.label === versionName.trim() &&
                                    item.programPublicId === selectedProgramId,
                                )?.publicId ?? "",
                              );
                              setVersionName("");
                            })
                            .catch(() => undefined);
                        }}
                      >
                        Create draft version
                      </Button>
                      {version && !version.isCurrent && (
                        <Button
                          className="button primary"
                          disabled={catalogMutation.isPending}
                          onClick={() =>
                            catalogMutation.mutate(() =>
                              academicApi.publishVersion(version.publicId),
                            )
                          }
                        >
                          Publish for new students
                        </Button>
                      )}
                    </div>
                  )}
                  <div className="mt-5 overflow-x-auto">
                    <table>
                      <thead>
                        <tr>
                          <th>Program</th>
                          <th>Course</th>
                          <th>Placement</th>
                          <th>Type</th>
                          <th />
                        </tr>
                      </thead>
                      <tbody>
                        {catalog.curriculum
                          .filter(
                            (course) =>
                              course.curriculumVersionPublicId ===
                                (versionId || null) &&
                              (!selectedProgramId ||
                                course.programPublicId === selectedProgramId),
                          )
                          .map((course) => (
                            <tr key={course.publicId}>
                              <td>
                                {catalog.programs.find(
                                  (program) =>
                                    program.publicId === course.programPublicId,
                                )?.code ?? "—"}
                              </td>
                              <td>
                                <strong>{course.subjectCode}</strong>
                                <small className="ml-2">
                                  {course.subjectTitle}
                                </small>
                              </td>
                              <td>
                                {course.yearLevel} ·{" "}
                                {course.semester === 3
                                  ? "Summer"
                                  : `${course.semester}${course.semester === 1 ? "st" : "nd"} semester`}
                              </td>
                              <td>
                                <span className="status">
                                  {course.isRequired ? "Required" : "Elective"}
                                </span>
                              </td>
                              <td>
                                <Button
                                  className="text-xs font-semibold text-rose-600"
                                  onClick={async () => {
                                    try {
                                      await catalogMutation.mutateAsync(() =>
                                        academicApi.removeCurriculumCourse(
                                          course.publicId,
                                        ),
                                      );
                                    } catch (error) {
                                      setActionError(
                                        error instanceof Error
                                          ? error.message
                                          : "Unable to remove the curriculum course.",
                                      );
                                    }
                                  }}
                                  type="button"
                                >
                                  Remove
                                </Button>
                              </td>
                            </tr>
                          ))}
                      </tbody>
                    </table>
                  </div>
                </div>
              )}
              {activeTab === "prerequisites" && (
                <div className="p-5">
                  <form
                    className="grid gap-3 rounded-lg border border-slate-200 bg-slate-50 p-4 md:grid-cols-[1fr_1fr_auto] dark:border-slate-700 dark:bg-slate-950/40"
                    onSubmit={async (event) => {
                      event.preventDefault();
                      if (!selectedSubjectId || !prerequisiteSubjectId) return;
                      try {
                        await catalogMutation.mutateAsync(() =>
                          academicApi.addSubjectPrerequisite(
                            selectedSubjectId,
                            prerequisiteSubjectId,
                            isCorequisite,
                          ),
                        );
                        setPrerequisiteSubjectId("");
                      } catch (error) {
                        setActionError(
                          error instanceof Error
                            ? error.message
                            : "Unable to add the prerequisite.",
                        );
                      }
                    }}
                  >
                    <label className="text-xs font-semibold text-slate-600 dark:text-slate-300">
                      Subject
                      <Select
                        className="mt-2 w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-xs dark:border-slate-700 dark:bg-slate-900 dark:text-slate-100"
                        value={selectedSubjectId}
                        onChange={(event) =>
                          setSelectedSubjectId(event.target.value)
                        }
                      >
                        <option value="">Select subject</option>
                        {catalog.subjects.map((subject) => (
                          <option
                            key={subject.publicId}
                            value={subject.publicId}
                          >
                            {subject.code} · {subject.title}
                          </option>
                        ))}
                      </Select>
                    </label>
                    <label className="text-xs font-semibold text-slate-600 dark:text-slate-300">
                      Requires
                      <Select
                        className="mt-2 w-full rounded-lg border border-slate-200 bg-white px-3 py-2 text-xs dark:border-slate-700 dark:bg-slate-900 dark:text-slate-100"
                        value={prerequisiteSubjectId}
                        onChange={(event) =>
                          setPrerequisiteSubjectId(event.target.value)
                        }
                      >
                        <option value="">Select prerequisite</option>
                        {catalog.subjects.map((subject) => (
                          <option
                            key={subject.publicId}
                            value={subject.publicId}
                          >
                            {subject.code} · {subject.title}
                          </option>
                        ))}
                      </Select>
                    </label>
                    <label className="form-label">
                      Requirement type
                      <Select
                        className="input"
                        value={isCorequisite ? "corequisite" : "prerequisite"}
                        onChange={(event) =>
                          setIsCorequisite(event.target.value === "corequisite")
                        }
                      >
                        <option value="prerequisite">Prerequisite</option>
                        <option value="corequisite">Corequisite</option>
                      </Select>
                    </label>
                    <Button
                      className="button primary self-end"
                      disabled={catalogMutation.isPending}
                      type="submit"
                    >
                      Add requirement
                    </Button>
                  </form>
                  <div className="mt-5 overflow-x-auto">
                    <table>
                      <thead>
                        <tr>
                          <th>Subject</th>
                          <th>Prerequisite</th>
                          <th />
                        </tr>
                      </thead>
                      <tbody>
                        {catalog.prerequisites.map((prerequisite) => (
                          <tr key={prerequisite.publicId}>
                            <td>
                              <strong>{prerequisite.subjectCode}</strong>
                            </td>
                            <td>
                              {prerequisite.prerequisiteSubjectCode} ·{" "}
                              {prerequisite.isCorequisite
                                ? "Corequisite"
                                : "Prerequisite"}
                            </td>
                            <td>
                              <Button
                                className="text-xs font-semibold text-rose-600"
                                onClick={async () => {
                                  try {
                                    await catalogMutation.mutateAsync(() =>
                                      academicApi.removeSubjectPrerequisite(
                                        prerequisite.publicId,
                                      ),
                                    );
                                  } catch (error) {
                                    setActionError(
                                      error instanceof Error
                                        ? error.message
                                        : "Unable to remove the prerequisite.",
                                    );
                                  }
                                }}
                                type="button"
                              >
                                Remove
                              </Button>
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </div>
              )}
              {activeTab === "terms" && (
                <table>
                  <thead>
                    <tr>
                      <th>Academic term</th>
                      <th>Code</th>
                      <th>Current</th>
                    </tr>
                  </thead>
                  <tbody>
                    {catalog.terms.map((term) => (
                      <tr key={term.publicId}>
                        <td>
                          <strong>{term.label}</strong>
                        </td>
                        <td>{term.code}</td>
                        <td>
                          <span
                            className={`status ${term.isCurrent ? "" : "pending"}`}
                          >
                            {term.isCurrent ? "Current" : "Historical"}
                          </span>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
              {activeTab === "campuses" && (
                <table>
                  <thead>
                    <tr>
                      <th>Campus</th>
                      <th>Code</th>
                      <th>Scope</th>
                    </tr>
                  </thead>
                  <tbody>
                    {catalog.campuses.map((campus) => (
                      <tr key={campus.publicId}>
                        <td>
                          <div className="person-cell">
                            <span className="catalog-icon">
                              <Building2 size={16} />
                            </span>
                            <strong>{campus.name}</strong>
                          </div>
                        </td>
                        <td>{campus.code}</td>
                        <td>
                          <span className="status">Institution campus</span>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
            </div>
            <div className="table-footer">
              <span>Authoritative configuration from the institution API</span>
              <span>Read-only catalog view</span>
            </div>
          </section>
        </>
      ) : (
        <div className="empty-state">
          <CircleAlert size={30} />
          <h3>No catalog data</h3>
          <Button className="button secondary" onClick={() => query.refetch()}>
            <RefreshCw size={15} /> Retry
          </Button>
        </div>
      )}
    </>
  );
}
