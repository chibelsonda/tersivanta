import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useState, type FormEvent } from "react";
import type {
  ImportHistoryEntry,
  ImportResult,
  ImportTemplate,
} from "@/services/api";
import { request } from "@/shared/api/client";
import { Button, Input, Select } from "@/shared/components/FormControls";
import { date } from "@/shared/utils/format";
import { downloadFile } from "@/shared/utils/download";

export default function InstitutionImports() {
  const client = useQueryClient();
  const [dataset, setDataset] = useState("students");
  const [inputRevision, setInputRevision] = useState(0);
  const templates = useQuery({
    queryKey: ["import-templates"],
    queryFn: ({ signal }) =>
      request<ImportTemplate[]>("/imports/templates", { signal }),
  });
  const history = useQuery({
    queryKey: ["import-history"],
    queryFn: ({ signal }) =>
      request<ImportHistoryEntry[]>("/imports/history", { signal }),
  });
  const template = templates.data?.find((item) => item.dataset === dataset);
  const run = useMutation({
    mutationFn: ({
      file,
      mode,
    }: {
      file: File;
      mode: "preview" | "commit";
    }) => {
      const body = new FormData();
      body.set("file", file);
      return request<ImportResult>(`/imports/${dataset}/${mode}`, {
        method: "POST",
        body,
      });
    },
    async onSuccess(result) {
      if (result.importedRows > 0)
        await client.invalidateQueries({ queryKey: ["import-history"] });
    },
  });

  function preview(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const file = new FormData(event.currentTarget).get("file");
    if (file instanceof File && file.size > 0)
      run.mutate({ file, mode: "preview" });
  }

  return (
    <details className="panel mb-4 p-4">
      <summary className="cursor-pointer text-sm font-semibold">
        Institutional imports
      </summary>
      <form className="mt-3 flex flex-wrap items-end gap-3" onSubmit={preview}>
        <label className="form-label">
          Dataset
          <Select
            className="input"
            value={dataset}
            disabled={run.isPending}
            onChange={(event) => {
              setDataset(event.target.value);
              setInputRevision((value) => value + 1);
              run.reset();
            }}
          >
            {templates.data?.map((item) => (
              <option key={item.dataset}>{item.dataset}</option>
            ))}
          </Select>
        </label>
        <label className="form-label">
          CSV or Excel file
          <Input
            name="file"
            key={inputRevision}
            type="file"
            accept=".csv,.xlsx"
            required
            disabled={run.isPending}
            onChange={() => run.reset()}
          />
        </label>
        <Button
          className="button secondary"
          type="button"
          disabled={!template}
          onClick={() =>
            template &&
            downloadFile(
              new Blob([`${template.columns.join(",")}\r\n`], {
                type: "text/csv",
              }),
              `${dataset}-template.csv`,
            )
          }
        >
          Download template
        </Button>
        <Button
          className="button secondary"
          type="submit"
          disabled={run.isPending || !template}
        >
          Preview import
        </Button>
      </form>
      <p className="mt-2 text-sm">
        Up to 500 rows. Use existing campus, program, and subject codes where
        the template asks for them.
      </p>
      {(run.error || templates.error || history.error) && (
        <p role="alert" className="mt-2 text-sm text-red-600">
          {(run.error || templates.error || history.error)?.message}
        </p>
      )}
      {run.data && (
        <section className="mt-4 space-y-2" aria-label="Import results">
          <p role="status" className="text-sm">
            {run.data.importedRows > 0
              ? `Imported ${run.data.importedRows} records.`
              : `${run.data.rowCount} rows, ${run.data.errors.length} with errors.`}
          </p>
          {run.data.errors.length > 0 && (
            <ul className="text-sm text-red-700 dark:text-red-300">
              {run.data.errors.map((item) => (
                <li key={item.row}>
                  Row {item.row} · {item.message}
                </li>
              ))}
            </ul>
          )}
          <div className="table-card overflow-x-auto">
            <table>
              <thead>
                <tr>
                  {template?.columns.map((column) => (
                    <th key={column}>{column}</th>
                  ))}
                </tr>
              </thead>
              <tbody>
                {run.data.sample.map((row, index) => (
                  <tr key={index}>
                    {row.map((cell, column) => (
                      <td key={column}>{cell}</td>
                    ))}
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          {run.data.errors.length === 0 &&
            run.data.importedRows === 0 &&
            run.variables?.mode === "preview" && (
              <Button
                className="button primary"
                disabled={run.isPending}
                onClick={() =>
                  run.mutate({ file: run.variables!.file, mode: "commit" })
                }
              >
                Import {run.data.rowCount} records
              </Button>
            )}
        </section>
      )}
      <h2 className="mt-4 text-sm font-semibold">Import history</h2>
      {history.data?.length === 0 && (
        <p className="text-sm">No completed imports.</p>
      )}
      {history.data?.map((item) => (
        <p key={item.publicId} className="mt-1 text-sm">
          {date(item.importedAtUtc)} · {item.dataset} · {item.importedRows}{" "}
          records
        </p>
      ))}
    </details>
  );
}
