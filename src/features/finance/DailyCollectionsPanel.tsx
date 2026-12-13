import {
  Disclosure,
  DisclosureButton,
  DisclosurePanel,
} from "@headlessui/react";
import { useQuery } from "@tanstack/react-query";
import {
  createColumnHelper,
  flexRender,
  getCoreRowModel,
  useReactTable,
} from "@tanstack/react-table";
import { ChevronDown } from "lucide-react";
import { useState } from "react";
import { Link } from "react-router-dom";
import CollectionReconciliationPanel from "@/features/finance/CollectionReconciliationPanel";
import { financeApi } from "@/features/finance/financeApi";
import type { DailyCollectionEntry } from "@/services/api";
import { ErrorBanner, LoadingBlock } from "@/shared/components/AsyncState";
import { Button, Input, Select } from "@/shared/components/FormControls";
import { money } from "@/shared/utils/format";

const pageSize = 25;
const column = createColumnHelper<DailyCollectionEntry>();
const manilaTime = new Intl.DateTimeFormat("en-PH", {
  timeZone: "Asia/Manila",
  hour: "numeric",
  minute: "2-digit",
});
const columns = [
  column.accessor("postedAtUtc", {
    header: "Time",
    cell: (cell) => manilaTime.format(new Date(cell.getValue())),
  }),
  column.accessor("studentNumber", { header: "Student number" }),
  column.accessor("term", { header: "Term" }),
  column.accessor("entryType", { header: "Type" }),
  column.accessor("paymentMethod", {
    header: "Method",
    cell: (cell) => cell.getValue() || "—",
  }),
  column.accessor("reference", {
    header: "Reference",
    cell: (cell) =>
      cell.row.original.entryType === "Payment" ? (
        <Link
          className="font-medium text-indigo-700 underline dark:text-indigo-300"
          to={`/app/payment-receipts/${cell.row.original.publicId}`}
        >
          {cell.getValue() || "Payment receipt"}
        </Link>
      ) : (
        cell.getValue() || "—"
      ),
  }),
  column.accessor("amount", {
    header: "Amount",
    cell: (cell) => money(cell.getValue()),
  }),
];

function DailyCollections() {
  const [date, setDate] = useState("");
  const [campus, setCampus] = useState("");
  const [department, setDepartment] = useState("");
  const [page, setPage] = useState(1);
  const query = useQuery({
    queryKey: ["daily-collections", date, campus, department, page],
    queryFn: ({ signal }) =>
      financeApi.dailyCollections(
        {
          date,
          campusPublicId: campus || null,
          departmentPublicId: department || null,
          page,
          pageSize,
        },
        signal,
      ),
  });
  const report = query.data;
  const table = useReactTable({
    columns,
    data: report?.items ?? [],
    getRowId: (row) => row.publicId,
    getCoreRowModel: getCoreRowModel(),
  });
  function movePage(nextPage: number) {
    if (report) setDate(report.date);
    setPage(nextPage);
  }

  return (
    <div className="space-y-4 px-4 pb-4 pt-2">
      <div className="flex flex-wrap items-end gap-3">
        <label className="form-label max-w-64">
          Posting date (Philippine time)
          <Input
            type="date"
            min="0001-01-02"
            max="9999-12-30"
            value={date || report?.date || ""}
            onChange={(event) => {
              setDate(event.target.value);
              setPage(1);
            }}
          />
        </label>
        {report &&
          !report.scope.campusRestricted &&
          report.scope.campuses.length > 0 && (
            <label className="form-label max-w-64">
              Campus
              <Select
                aria-label="Collection campus"
                value={campus}
                onChange={(event) => {
                  setCampus(event.target.value);
                  setDepartment("");
                  setPage(1);
                }}
              >
                <option value="">All campuses</option>
                {report.scope.campuses.map((option) => (
                  <option key={option.publicId} value={option.publicId}>
                    {option.name}
                  </option>
                ))}
              </Select>
            </label>
          )}
        {report?.scope.campusRestricted && (
          <p className="pb-1 text-sm">{report.scope.campuses[0]?.name}</p>
        )}
        {report?.scope.departmentRestricted && (
          <p className="pb-1 text-sm">{report.scope.departments[0]?.name}</p>
        )}
        {report &&
          !report.scope.departmentRestricted &&
          report.scope.departments.length > 0 && (
            <label className="form-label max-w-64">
              Department
              <Select
                aria-label="Collection department"
                value={department}
                onChange={(event) => {
                  setDepartment(event.target.value);
                  setPage(1);
                }}
              >
                <option value="">All departments</option>
                {report.scope.departments.map((option) => (
                  <option key={option.publicId} value={option.publicId}>
                    {option.name}
                  </option>
                ))}
              </Select>
            </label>
          )}
      </div>
      {query.isLoading && <LoadingBlock />}
      {query.error && (
        <ErrorBanner
          title="Daily collections are unavailable."
          message={query.error.message}
          onRetry={() => void query.refetch()}
        />
      )}
      {report && (
        <>
          <dl className="grid grid-cols-2 gap-3 sm:grid-cols-4">
            {(
              [
                ["Payments", report.payments],
                ["Refunds", report.refunds],
                ["Reversals", report.reversals],
                ["Net collections", report.net],
              ] as const
            ).map(([label, amount]) => (
              <div
                key={label}
                className="rounded-lg border border-slate-200 p-3 dark:border-slate-700"
              >
                <dt className="text-sm text-slate-600 dark:text-slate-300">
                  {label}
                </dt>
                <dd className="font-semibold tabular-nums">{money(amount)}</dd>
              </div>
            ))}
          </dl>
          {report.items.length > 0 && (
            <div className="table-card overflow-x-auto">
              <table aria-label="Posted collection entries">
                <thead>
                  {table.getHeaderGroups().map((group) => (
                    <tr key={group.id}>
                      {group.headers.map((header) => (
                        <th key={header.id} scope="col">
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
            </div>
          )}
          {report.total === 0 && (
            <p className="text-sm">
              No payments, refunds, or reversals were posted on this date.
            </p>
          )}
          {(page > 1 || report.total > pageSize) && (
            <div className="flex flex-wrap items-center justify-end gap-2 text-sm">
              <Button
                className="button secondary"
                disabled={page === 1}
                onClick={() => movePage(page - 1)}
              >
                Previous
              </Button>
              <span>
                Page {page} · {report.total} entries
              </span>
              <Button
                className="button secondary"
                disabled={page * pageSize >= report.total}
                onClick={() => movePage(page + 1)}
              >
                Next
              </Button>
            </div>
          )}
          <CollectionReconciliationPanel
            key={`${report.date}:${report.scope.campusPublicId ?? ""}:${report.scope.departmentPublicId ?? ""}`}
            report={report}
          />
        </>
      )}
    </div>
  );
}

export default function DailyCollectionsPanel() {
  return (
    <Disclosure as="section" className="panel mb-4">
      <DisclosureButton className="group flex w-full items-center justify-between gap-2 p-4 text-left font-semibold">
        Daily collections
        <ChevronDown
          size={16}
          className="transition group-data-open:rotate-180"
          aria-hidden="true"
        />
      </DisclosureButton>
      <DisclosurePanel>
        <DailyCollections />
      </DisclosurePanel>
    </Disclosure>
  );
}
