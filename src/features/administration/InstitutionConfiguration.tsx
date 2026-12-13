import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useState, type FormEvent } from "react";
import { administrationApi } from "@/features/administration/administrationApi";
import type { AdministrationOverview } from "@/services/api";
import { Button, Input, Select } from "@/shared/components/FormControls";

const optional = (form: FormData, name: string) =>
  String(form.get(name) ?? "").trim() || null;

export default function InstitutionConfiguration({
  access,
}: {
  access: AdministrationOverview | undefined;
}) {
  const client = useQueryClient();
  const [unitType, setUnitType] = useState("campus");
  const [accountId, setAccountId] = useState("");
  const academic = useQuery({
    queryKey: ["academic-policy"],
    queryFn: administrationApi.academicPolicy,
  });
  const portals = useQuery({
    queryKey: ["portal-policy"],
    queryFn: administrationApi.portalPolicy,
  });
  const organization = useQuery({
    queryKey: ["organization"],
    queryFn: administrationApi.organization,
  });
  const account = access?.users.find((item) => item.publicId === accountId);
  const change = useMutation({
    mutationFn: (action: () => Promise<unknown>) => action(),
    async onSuccess() {
      await Promise.all([
        client.invalidateQueries({ queryKey: ["organization"] }),
        client.invalidateQueries({ queryKey: ["academic-policy"] }),
        client.invalidateQueries({ queryKey: ["portal-policy"] }),
        client.invalidateQueries({ queryKey: ["administration-overview"] }),
      ]);
    },
  });

  function submit(
    event: FormEvent<HTMLFormElement>,
    action: (form: FormData) => Promise<unknown>,
  ) {
    event.preventDefault();
    const form = new FormData(event.currentTarget);
    change.mutate(() => action(form));
  }

  const numberFields = [
    ["gradeMinimum", "Lowest numeric grade"],
    ["gradeMaximum", "Highest numeric grade"],
    ["passingGrade", "Passing grade"],
    ["maximumUnits", "Maximum enrollment units"],
    ["requiredNstpUnits", "Required NSTP units"],
    ["honorsGrade", "Honors threshold"],
  ] as const;

  return (
    <details className="panel mb-4 p-4">
      <summary className="cursor-pointer text-sm font-semibold">
        Institution policies and organization
      </summary>
      {(academic.error ||
        portals.error ||
        organization.error ||
        change.error) && (
        <p role="alert" className="mt-2 text-sm text-red-600">
          {
            (
              academic.error ||
              portals.error ||
              organization.error ||
              change.error
            )?.message
          }
        </p>
      )}
      {change.isSuccess && (
        <p
          role="status"
          className="mt-2 text-sm text-green-700 dark:text-green-300"
        >
          Configuration saved.
        </p>
      )}
      <div className="mt-4 grid gap-5 xl:grid-cols-2">
        {organization.data && (
          <section className="space-y-3">
            <h2 className="font-semibold">Organization</h2>
            <ul className="text-sm">
              {organization.data.units.map((item) => (
                <li key={item.publicId}>
                  {item.code} · {item.name} ({item.type})
                </li>
              ))}
            </ul>
            <form
              className="flex flex-wrap items-end gap-2"
              onSubmit={(event) =>
                submit(event, (form) =>
                  administrationApi.createUnit({
                    type: unitType,
                    name: String(form.get("name")),
                    code: String(form.get("code")),
                    parentPublicId: optional(form, "parent"),
                  }),
                )
              }
            >
              <label className="form-label">
                Unit type
                <Select
                  className="input"
                  value={unitType}
                  onChange={(event) => setUnitType(event.target.value)}
                >
                  <option value="campus">Campus</option>
                  <option value="college">College</option>
                  <option value="department">Department</option>
                </Select>
              </label>
              <label className="form-label">
                Code
                <Input
                  className="input max-w-24"
                  name="code"
                  required
                  maxLength={24}
                />
              </label>
              <label className="form-label">
                Name
                <Input className="input" name="name" required maxLength={160} />
              </label>
              {unitType !== "campus" && (
                <label className="form-label" key={unitType}>
                  Parent unit
                  <Select className="input" name="parent">
                    <option value="">None</option>
                    {organization.data.units
                      .filter(
                        (item) =>
                          item.type ===
                          (unitType === "college" ? "campus" : "college"),
                      )
                      .map((item) => (
                        <option key={item.publicId} value={item.publicId}>
                          {item.name}
                        </option>
                      ))}
                  </Select>
                </label>
              )}
              <Button
                className="button secondary"
                type="submit"
                disabled={change.isPending}
              >
                Add unit
              </Button>
            </form>
            <form
              className="flex flex-wrap items-end gap-2"
              onSubmit={(event) =>
                submit(event, (form) =>
                  administrationApi.assignProgram(
                    String(form.get("program")),
                    optional(form, "department"),
                  ),
                )
              }
            >
              <label className="form-label">
                Program
                <Select name="program" className="input" required>
                  <option value="">Select program</option>
                  {organization.data.programs.map((item) => (
                    <option key={item.publicId} value={item.publicId}>
                      {item.name}
                    </option>
                  ))}
                </Select>
              </label>
              <label className="form-label">
                Department
                <Select name="department" className="input">
                  <option value="">Unassigned</option>
                  {organization.data.units
                    .filter((item) => item.type === "department")
                    .map((item) => (
                      <option value={item.publicId} key={item.publicId}>
                        {item.name}
                      </option>
                    ))}
                </Select>
              </label>
              <Button
                className="button secondary"
                type="submit"
                disabled={change.isPending}
              >
                Assign program
              </Button>
            </form>
          </section>
        )}
        {academic.data && (
          <form
            className="space-y-3"
            key={academic.dataUpdatedAt}
            onSubmit={(event) =>
              submit(event, (form) =>
                administrationApi.saveAcademicPolicy({
                  gradeMinimum: Number(form.get("gradeMinimum")),
                  gradeMaximum: Number(form.get("gradeMaximum")),
                  passingGrade: Number(form.get("passingGrade")),
                  maximumUnits: Number(form.get("maximumUnits")),
                  requiredNstpUnits: Number(form.get("requiredNstpUnits")),
                  honorsGrade:
                    optional(form, "honorsGrade") === null
                      ? null
                      : Number(form.get("honorsGrade")),
                  lowerGradesAreBetter: form.has("lowerGradesAreBetter"),
                  requireGraduationClearance: form.has(
                    "requireGraduationClearance",
                  ),
                }),
              )
            }
          >
            <h2 className="font-semibold">Academic policy</h2>
            <div className="grid grid-cols-2 gap-2 sm:grid-cols-3">
              {numberFields.map(([name, label]) => (
                <label className="form-label" key={name}>
                  {label}
                  <Input
                    className="input max-w-28"
                    name={name}
                    type="number"
                    min="0"
                    step="0.01"
                    required={name !== "honorsGrade"}
                    defaultValue={academic.data[name] ?? ""}
                  />
                </label>
              ))}
            </div>
            <label className="block text-sm">
              <Input
                type="checkbox"
                name="lowerGradesAreBetter"
                defaultChecked={academic.data.lowerGradesAreBetter}
              />{" "}
              Lower grades are better
            </label>
            <label className="block text-sm">
              <Input
                type="checkbox"
                name="requireGraduationClearance"
                defaultChecked={academic.data.requireGraduationClearance}
              />{" "}
              Require graduation clearance
            </label>
            <Button
              className="button secondary"
              type="submit"
              disabled={change.isPending}
            >
              Save academic policy
            </Button>
          </form>
        )}
        {portals.data && (
          <form
            className="space-y-3"
            key={portals.dataUpdatedAt}
            onSubmit={(event) =>
              submit(event, (form) =>
                administrationApi.savePortalPolicy({
                  allowApplicantRegistration: form.has("registration"),
                  allowSelfEnrollment: form.has("enrollment"),
                }),
              )
            }
          >
            <h2 className="font-semibold">
              Public applications and self-enrollment
            </h2>
            <label className="block text-sm">
              <Input
                type="checkbox"
                name="registration"
                defaultChecked={portals.data.allowApplicantRegistration}
              />{" "}
              Allow online applicant registration
            </label>
            <label className="block text-sm">
              <Input
                type="checkbox"
                name="enrollment"
                defaultChecked={portals.data.allowSelfEnrollment}
              />{" "}
              Allow student self-enrollment
            </label>
            <Button
              className="button secondary"
              type="submit"
              disabled={change.isPending}
            >
              Save portal settings
            </Button>
          </form>
        )}
        {access && (
          <section className="space-y-3">
            <h2 className="font-semibold">Scoped account assignments</h2>
            <label className="form-label">
              Account
              <Select
                className="input"
                value={accountId}
                onChange={(event) => setAccountId(event.target.value)}
              >
                <option value="">Select account</option>
                {access.users
                  .filter((item) => item.role !== "admin")
                  .map((item) => (
                    <option value={item.publicId} key={item.publicId}>
                      {item.displayName}
                    </option>
                  ))}
              </Select>
            </label>
            {account && (
              <form
                className="flex flex-wrap items-end gap-2"
                key={accountId}
                onSubmit={(event) =>
                  submit(event, (form) =>
                    administrationApi.updateScope(accountId, {
                      campusPublicId: optional(form, "campus"),
                      departmentPublicId: optional(form, "department"),
                      clearanceOffice: optional(form, "office"),
                    }),
                  )
                }
              >
                <label className="form-label">
                  Campus
                  <Select
                    className="input"
                    name="campus"
                    defaultValue={account.campusPublicId ?? ""}
                  >
                    <option value="">All campuses</option>
                    {access.campuses.map((item) => (
                      <option value={item.publicId} key={item.publicId}>
                        {item.name}
                      </option>
                    ))}
                  </Select>
                </label>
                <label className="form-label">
                  Department
                  <Select
                    className="input"
                    name="department"
                    defaultValue={account.departmentPublicId ?? ""}
                  >
                    <option value="">All departments</option>
                    {access.departments.map((item) => (
                      <option value={item.publicId} key={item.publicId}>
                        {item.name}
                      </option>
                    ))}
                  </Select>
                </label>
                <label className="form-label">
                  Clearance office
                  <Input
                    className="input"
                    name="office"
                    maxLength={80}
                    defaultValue={account.clearanceOffice ?? ""}
                  />
                </label>
                <Button
                  className="button secondary"
                  type="submit"
                  disabled={change.isPending}
                >
                  Save scopes
                </Button>
              </form>
            )}
          </section>
        )}
      </div>
    </details>
  );
}
