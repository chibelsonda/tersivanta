import {
  Dialog,
  DialogPanel,
  DialogTitle,
  Menu,
  MenuButton,
  MenuItem,
  MenuItems,
} from "@headlessui/react";
import { zodResolver } from "@hookform/resolvers/zod";
import {
  keepPreviousData,
  useMutation,
  useQuery,
  useQueryClient,
} from "@tanstack/react-query";
import {
  flexRender,
  getCoreRowModel,
  useReactTable,
} from "@tanstack/react-table";
import type { ColumnDef } from "@tanstack/react-table";
import { Columns3, Download, Plus, Search } from "lucide-react";
import { useEffect, useState } from "react";
import { useForm } from "react-hook-form";
import { Link, useNavigate } from "react-router-dom";
import { z } from "zod";
import { studentsApi } from "@/features/students/studentsApi";
import { getAuthenticatedUser } from "@/shared/api/client";
import type {
  Student,
  StudentDirectoryFilters,
  StudentDirectoryOptions,
} from "@/services/api";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import { Button, Input, Select } from "@/shared/components/FormControls";
import { PageHeading } from "@/shared/components/PageHeading";
import { initials } from "@/shared/utils/format";

const pageSize = 25;
const columns: ColumnDef<Student>[] = [
  {
    accessorKey: "name",
    header: "Student",
    enableHiding: false,
    cell: ({ row }) => (
      <div className="person-cell">
        <span className="avatar small">{initials(row.original.name)}</span>
        <span>
          <strong>{row.original.name}</strong>
          <small>
            {row.original.studentNumber} · {row.original.email}
          </small>
        </span>
      </div>
    ),
  },
  { accessorKey: "program", header: "Program" },
  { accessorKey: "yearLevel", header: "Year level" },
  { accessorKey: "campus", header: "Campus" },
  {
    accessorKey: "status",
    header: "Status",
    cell: ({ row }) => <span className="status">{row.original.status}</span>,
  },
  {
    id: "record",
    header: "Record",
    enableHiding: false,
    cell: ({ row }) => (
      <Link
        className="row-action"
        to={`/app/students/${row.original.publicId}`}
      >
        View
      </Link>
    ),
  },
];
const noStudents: Student[] = [];

export default function WorkspacePage() {
  const [search, setSearch] = useState("");
  const [filters, setFilters] = useState<StudentDirectoryFilters>({
    search: "",
    status: "",
    campusPublicId: "",
    programPublicId: "",
    sort: "name",
    page: 1,
  });
  const [adding, setAdding] = useState(false);
  const role = getAuthenticatedUser()?.role;
  const canManage = role === "admin" || role === "registrar";

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setFilters((current) =>
        current.search === search.trim()
          ? current
          : { ...current, search: search.trim(), page: 1 },
      );
    }, 250);
    return () => window.clearTimeout(timer);
  }, [search]);

  const directory = useQuery({
    queryKey: ["student-directory", filters],
    queryFn: ({ signal }) => studentsApi.students(filters, signal),
    placeholderData: keepPreviousData,
  });
  const options = useQuery({
    queryKey: ["student-directory-options"],
    queryFn: ({ signal }) => studentsApi.options(signal),
  });
  const csv = useMutation({
    mutationFn: () => studentsApi.export({ ...filters, search: search.trim() }),
    onSuccess(blob) {
      const url = URL.createObjectURL(blob);
      const link = document.createElement("a");
      link.href = url;
      link.download = "student-directory.csv";
      link.click();
      window.setTimeout(() => URL.revokeObjectURL(url), 1000);
    },
  });
  const table = useReactTable({
    data: directory.data?.items ?? noStudents,
    columns,
    getCoreRowModel: getCoreRowModel(),
    getRowId: (student) => student.publicId,
  });
  const total = directory.data?.total ?? 0;
  const pageCount = Math.max(1, Math.ceil(total / pageSize));

  function apply(
    name: Exclude<keyof StudentDirectoryFilters, "page" | "search">,
    value: string,
  ) {
    setFilters((current) => ({ ...current, [name]: value, page: 1 }));
  }

  return (
    <>
      <PageHeading
        eyebrow="STUDENTS"
        title="Student directory"
        description="Search student records and open their academic profiles."
      />
      <div className="mb-3 flex flex-wrap items-center justify-between gap-3">
        <div className="flex min-w-0 flex-wrap items-center gap-2">
          <label className="field-search">
            <Search size={16} />
            <Input
              aria-label="Search students"
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder="Name, email or student number"
            />
          </label>
          <Select
            aria-label="Campus"
            className="button secondary"
            value={filters.campusPublicId}
            onChange={(event) => apply("campusPublicId", event.target.value)}
          >
            <option value="">All campuses</option>
            {options.data?.campuses.map((campus) => (
              <option key={campus.publicId} value={campus.publicId}>
                {campus.label}
              </option>
            ))}
          </Select>
          <Select
            aria-label="Program"
            className="button secondary max-w-64"
            value={filters.programPublicId}
            onChange={(event) => apply("programPublicId", event.target.value)}
          >
            <option value="">All programs</option>
            {options.data?.programs.map((program) => (
              <option key={program.publicId} value={program.publicId}>
                {program.label}
              </option>
            ))}
          </Select>
          <Select
            aria-label="Status"
            className="button secondary"
            value={filters.status}
            onChange={(event) => apply("status", event.target.value)}
          >
            <option value="">All statuses</option>
            {options.data?.statuses.map((status) => (
              <option key={status}>{status}</option>
            ))}
          </Select>
          <Select
            aria-label="Sort students"
            className="button secondary"
            value={filters.sort}
            onChange={(event) => apply("sort", event.target.value)}
          >
            <option value="name">Name A–Z</option>
            <option value="name-desc">Name Z–A</option>
            <option value="number">Student number</option>
            <option value="program">Program</option>
          </Select>
        </div>
        <div className="ml-auto flex flex-wrap items-center gap-2">
          <Menu>
            <MenuButton as={Button} className="button secondary">
              <Columns3 size={16} /> Columns
            </MenuButton>
            <MenuItems
              anchor="bottom end"
              className="z-50 rounded border border-slate-200 bg-white p-1 text-sm shadow-md dark:border-slate-700 dark:bg-slate-900"
            >
              {table
                .getAllLeafColumns()
                .filter((column) => column.getCanHide())
                .map((column) => (
                  <MenuItem key={column.id}>
                    <Button
                      aria-pressed={column.getIsVisible()}
                      className="block w-full rounded px-3 py-2 text-left data-[focus]:bg-slate-100 dark:data-[focus]:bg-slate-800"
                      onClick={() => column.toggleVisibility()}
                    >
                      {column.getIsVisible() ? "Hide " : "Show "}
                      {String(column.columnDef.header).toLowerCase()}
                    </Button>
                  </MenuItem>
                ))}
            </MenuItems>
          </Menu>
          {canManage && (
            <>
              <Button
                className="button secondary"
                disabled={csv.isPending}
                onClick={() => csv.mutate()}
              >
                <Download size={16} /> Export CSV
              </Button>
              <Button
                className="button primary"
                disabled={!options.data}
                onClick={() => setAdding(true)}
              >
                <Plus size={16} /> Add student
              </Button>
            </>
          )}
        </div>
      </div>
      {options.isError && (
        <ErrorBanner
          title="Student filters are unavailable"
          message={options.error.message}
          onRetry={() => options.refetch()}
        />
      )}
      {csv.isError && (
        <ErrorBanner
          title="Export failed"
          message={csv.error.message}
          onRetry={() => csv.mutate()}
        />
      )}
      {directory.isError ? (
        <ErrorBanner
          title="Student records are unavailable"
          message={directory.error.message}
          onRetry={() => directory.refetch()}
        />
      ) : directory.isPending ? (
        <LoadingBlock />
      ) : (
        <div className="table-card" aria-busy={directory.isFetching}>
          <div className="overflow-x-auto">
            <table>
              <thead>
                {table.getHeaderGroups().map((group) => (
                  <tr key={group.id}>
                    {group.headers.map((header) => (
                      <th key={header.id}>
                        {flexRender(
                          header.column.columnDef.header,
                          header.getContext(),
                        )}
                      </th>
                    ))}
                  </tr>
                ))}
              </thead>
              <tbody>
                {table.getRowModel().rows.map((row) => (
                  <tr key={row.id}>
                    {row.getVisibleCells().map((cell) => (
                      <td key={cell.id}>
                        {flexRender(
                          cell.column.columnDef.cell,
                          cell.getContext(),
                        )}
                      </td>
                    ))}
                  </tr>
                ))}
              </tbody>
            </table>
            {table.getRowModel().rows.length === 0 && (
              <p className="p-5 text-center text-sm text-slate-600 dark:text-slate-300">
                No student records match these filters.
              </p>
            )}
          </div>
          <div className="table-footer flex-wrap gap-2">
            <span>
              {total.toLocaleString()} {total === 1 ? "record" : "records"}
            </span>
            <div className="flex flex-wrap items-center gap-2">
              <Button
                className="button secondary"
                disabled={filters.page <= 1 || directory.isFetching}
                onClick={() =>
                  setFilters((current) => ({
                    ...current,
                    page: current.page - 1,
                  }))
                }
              >
                Previous
              </Button>
              <span>
                Page {filters.page} of {pageCount}
              </span>
              <Button
                className="button secondary"
                disabled={filters.page >= pageCount || directory.isFetching}
                onClick={() =>
                  setFilters((current) => ({
                    ...current,
                    page: current.page + 1,
                  }))
                }
              >
                Next
              </Button>
            </div>
          </div>
        </div>
      )}
      {adding && options.data && (
        <NewStudentDialog
          options={options.data}
          close={() => setAdding(false)}
        />
      )}
    </>
  );
}

const studentForm = z.object({
  studentNumber: z.string().trim().min(1, "Enter a student number").max(40),
  firstName: z.string().trim().min(1, "Enter a first name").max(100),
  lastName: z.string().trim().min(1, "Enter a last name").max(100),
  email: z.email("Enter a valid email").max(254),
  campusPublicId: z.uuid("Select a campus"),
  programPublicId: z.uuid("Select a program"),
  yearLevel: z.string().trim().min(1, "Enter a year level").max(40),
});

function NewStudentDialog({
  options,
  close,
}: {
  options: StudentDirectoryOptions;
  close: () => void;
}) {
  const client = useQueryClient();
  const navigate = useNavigate();
  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<z.infer<typeof studentForm>>({
    resolver: zodResolver(studentForm),
  });
  const create = useMutation({
    mutationFn: studentsApi.create,
    async onSuccess(result) {
      await client.invalidateQueries({ queryKey: ["student-directory"] });
      navigate(`/app/students/${result.publicId}`);
    },
  });
  const fields = [
    ["studentNumber", "Student number"],
    ["firstName", "First name"],
    ["lastName", "Last name"],
    ["email", "Email"],
    ["yearLevel", "Year level"],
  ] as const;

  return (
    <Dialog
      open
      onClose={create.isPending ? () => undefined : close}
      className="relative z-50"
    >
      <div className="fixed inset-0 bg-slate-950/50" aria-hidden="true" />
      <div className="fixed inset-0 grid place-items-center overflow-y-auto p-4">
        <DialogPanel className="w-full max-w-lg rounded-lg border border-slate-200 bg-white p-5 shadow-lg dark:border-slate-700 dark:bg-slate-900 dark:text-slate-100">
          <DialogTitle className="mb-4 text-lg font-semibold">
            Add student
          </DialogTitle>
          <form
            className="grid gap-3"
            noValidate
            onSubmit={handleSubmit((values) => create.mutate(values))}
          >
            {fields.map(([name, label]) => (
              <label className="form-label" key={name}>
                {label}
                <Input className="input" {...register(name)} />
                {errors[name] && (
                  <span className="text-sm text-red-600">
                    {errors[name]?.message}
                  </span>
                )}
              </label>
            ))}
            {(
              [
                ["campusPublicId", "Campus", options.campuses],
                ["programPublicId", "Program", options.programs],
              ] as const
            ).map(([name, label, items]) => (
              <label className="form-label" key={name}>
                {label}
                <Select className="input" {...register(name)}>
                  <option value="">Select {label.toLowerCase()}</option>
                  {items.map((item) => (
                    <option key={item.publicId} value={item.publicId}>
                      {item.label}
                    </option>
                  ))}
                </Select>
                {errors[name] && (
                  <span className="text-sm text-red-600">
                    {errors[name]?.message}
                  </span>
                )}
              </label>
            ))}
            {create.isError && (
              <p role="alert" className="text-sm text-red-600">
                {create.error.message}
              </p>
            )}
            <div className="flex justify-end gap-2">
              <Button
                type="button"
                className="button secondary"
                disabled={create.isPending}
                onClick={close}
              >
                Cancel
              </Button>
              <Button
                type="submit"
                className="button primary"
                disabled={create.isPending}
              >
                {create.isPending ? "Saving…" : "Create student"}
              </Button>
            </div>
          </form>
        </DialogPanel>
      </div>
    </Dialog>
  );
}
