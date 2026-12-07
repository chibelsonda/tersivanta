import { useMemo, useState } from "react";
import {
  Download,
  FileText,
  Filter,
  Plus,
  Search,
  SlidersHorizontal,
  UsersRound,
} from "lucide-react";
import { Link } from "react-router-dom";
import { useQuery } from "@tanstack/react-query";
import {
  flexRender,
  getCoreRowModel,
  useReactTable,
  type ColumnDef,
} from "@tanstack/react-table";
import type { Student } from "@/shared/api/types";
import { studentsApi } from "@/features/students/studentsApi";
import { Button, Input } from "@/shared/components/FormControls";
import { PageHeading } from "@/shared/components/PageHeading";
import { initials } from "@/shared/utils/format";

export default function WorkspacePage({ kind }: { kind: string }) {
  const [search, setSearch] = useState("");
  const isStudents = kind === "students";
  const query = useQuery({
    queryKey: ["workspace", kind, search],
    queryFn: () => studentsApi.students(search),
    enabled: isStudents,
  });
  const copy = {
    students: {
      title: "Student directory",
      description:
        "View and manage student records within your authorized campus scope.",
      eyebrow: "STUDENTS",
      action: "Add student",
    },
    reports: {
      title: "Report center",
      description:
        "Generate scoped institutional reports using authoritative records.",
      eyebrow: "REPORTS",
      action: "Create report",
    },
    settings: {
      title: "Institution settings",
      description:
        "Configure policies, access, branding and operational preferences.",
      eyebrow: "ADMINISTRATION",
      action: "Save changes",
    },
  }[kind as "students" | "reports" | "settings"] ?? {
    title: "Workspace",
    description: "Institution operations workspace.",
    eyebrow: "WORKSPACE",
    action: "Create",
  };
  const students = query.data?.items ?? [];
  const columns = useMemo<ColumnDef<Student>[]>(
    () => [
      {
        accessorKey: "name",
        header: "Student",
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
        cell: ({ getValue }) => (
          <span className="status">{String(getValue())}</span>
        ),
      },
      {
        id: "actions",
        header: "",
        cell: ({ row }) => (
          <Link
            className="row-action"
            to={`/app/students/${row.original.publicId}`}
          >
            View
          </Link>
        ),
      },
    ],
    [],
  );
  const table = useReactTable({
    data: students,
    columns,
    getCoreRowModel: getCoreRowModel(),
  });
  return (
    <>
      <PageHeading
        eyebrow={copy.eyebrow}
        title={copy.title}
        description={copy.description}
        actions={
          <>
            <Button className="button secondary">
              <Download size={16} /> Export
            </Button>
            <Button className="button primary">
              <Plus size={16} /> {copy.action}
            </Button>
          </>
        }
      />
      <div className="workspace-nav">
        <Button className="workspace-nav-active">{copy.title}</Button>
        <Button>Activity</Button>
        <Button>Configuration</Button>
      </div>
      {isStudents ? (
        <section className="workspace-content">
          <div className="toolbar">
            <label className="field-search">
              <Search size={16} />
              <Input
                value={search}
                onChange={(event) => setSearch(event.target.value)}
                placeholder="Search by name or student number"
              />
            </label>
            <Button className="button secondary">
              <Filter size={16} /> Filters
            </Button>
            <Button className="icon-button">
              <SlidersHorizontal size={17} />
            </Button>
          </div>
          {query.isError ? (
            <div className="empty-state">
              <FileText size={30} />
              <h3>Connect the API to load records</h3>
              <p>
                This workspace does not use browser storage or fabricated
                records.
              </p>
            </div>
          ) : (
            <div className="table-card">
              <table>
                <thead>
                  {table.getHeaderGroups().map((headerGroup) => (
                    <tr key={headerGroup.id}>
                      {headerGroup.headers.map((header) => (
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
              <div className="table-footer">
                <span>{students.length} records</span>
                <span>Page 1 of 1</span>
              </div>
            </div>
          )}
        </section>
      ) : (
        <section className="empty-state large">
          <UsersRound size={34} />
          <h3>{copy.title} is ready for its API slice</h3>
          <p>
            The shared workspace is in place. Connect the module endpoint and
            its policy-specific actions without changing the approved layout.
          </p>
          <Button className="button secondary">
            <FileText size={16} /> View implementation plan
          </Button>
        </section>
      )}
    </>
  );
}
