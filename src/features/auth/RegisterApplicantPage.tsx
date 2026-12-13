import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation, useQuery } from "@tanstack/react-query";
import { useForm } from "react-hook-form";
import { Link } from "react-router-dom";
import { z } from "zod";
import AuthShell from "@/features/auth/AuthShell";
import { portalApi } from "@/features/portals/portalApi";
import { Button, Input, Select } from "@/shared/components/FormControls";

const schema = z.object({
  institutionPublicId: z.uuid("Select your institution"),
  firstName: z.string().trim().min(1, "Enter your first name").max(100),
  lastName: z.string().trim().min(1, "Enter your last name").max(100),
  email: z.email("Enter a valid email address").max(254),
  password: z.string().min(12, "Use at least 12 characters").max(128),
  phone: z.string().trim().max(30),
});

export default function RegisterApplicantPage() {
  const institutions = useQuery({
    queryKey: ["registration-institutions"],
    queryFn: ({ signal }) => portalApi.institutionOptions(signal),
  });
  const registration = useMutation({ mutationFn: portalApi.register });
  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<z.infer<typeof schema>>({ resolver: zodResolver(schema) });
  const fields = [
    ["firstName", "First name", "text"],
    ["lastName", "Last name", "text"],
    ["email", "Email", "email"],
    ["password", "Password", "password"],
    ["phone", "Phone (optional)", "tel"],
  ] as const;

  return (
    <AuthShell
      eyebrow="ADMISSIONS"
      title="Create an applicant account"
      description="Verify your email to submit and track your application."
    >
      {registration.isSuccess ? (
        <>
          <p className="auth-note">{registration.data.message}</p>
          <Link
            className="block py-3 text-indigo-600 dark:text-indigo-400"
            to={
              registration.data.developmentToken
                ? `/auth/verify-email?token=${encodeURIComponent(registration.data.developmentToken)}`
                : "/auth/verify-email"
            }
          >
            Open email verification
          </Link>
        </>
      ) : (
        <form
          noValidate
          onSubmit={handleSubmit((values) => registration.mutate(values))}
        >
          <label>
            Institution
            <Select
              aria-label="Institution"
              {...register("institutionPublicId")}
            >
              <option value="">Select an institution</option>
              {institutions.data?.map((item) => (
                <option key={item.publicId} value={item.publicId}>
                  {item.name}
                </option>
              ))}
            </Select>
            {errors.institutionPublicId && (
              <span className="field-error">
                {errors.institutionPublicId.message}
              </span>
            )}
          </label>
          {fields.map(([name, label, type]) => (
            <label key={name}>
              {label}
              <Input type={type} {...register(name)} />
              {errors[name] && (
                <span className="field-error">{errors[name]?.message}</span>
              )}
            </label>
          ))}
          {(registration.error || institutions.error) && (
            <p className="login-error" role="alert">
              {(registration.error || institutions.error)?.message}
            </p>
          )}
          {institutions.data?.length === 0 && (
            <p className="auth-note">
              No institutions are accepting online registration.
            </p>
          )}
          <Button
            className="button primary full"
            type="submit"
            disabled={registration.isPending || !institutions.data?.length}
          >
            Create account
          </Button>
        </form>
      )}
      <Link
        className="block pt-3 text-sm text-indigo-600 dark:text-indigo-400"
        to="/auth/login"
      >
        Back to sign in
      </Link>
    </AuthShell>
  );
}
