import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import type { FormEvent } from "react";
import { schedulingApi } from "@/features/scheduling/schedulingApi";
import { Button, Input, Select } from "@/shared/components/FormControls";

export default function SchedulingSetup() {
  const client = useQueryClient();
  const options = useQuery({
    queryKey: ["scheduling-options"],
    queryFn: ({ signal }) => schedulingApi.options(signal),
  });
  const save = useMutation({
    mutationFn: (action: () => Promise<unknown>) => action(),
    async onSuccess() {
      await client.invalidateQueries({ queryKey: ["scheduling-options"] });
      await client.invalidateQueries({ queryKey: ["scheduling-offerings"] });
    },
  });
  function form(event: FormEvent<HTMLFormElement>, type: "room" | "offering") {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    const values = {
      campusPublicId: String(data.get("campus")),
      capacity: Number(data.get("capacity")),
    };
    save.mutate(() =>
      type === "room"
        ? schedulingApi.createRoom({
            ...values,
            code: String(data.get("code")),
            isLaboratory: data.has("laboratory"),
          })
        : schedulingApi.createOffering({
            ...values,
            subjectPublicId: String(data.get("subject")),
            section: String(data.get("section")),
            requiresLaboratory: data.has("laboratory"),
          }),
    );
  }
  return (
    <details className="panel mb-4 p-4">
      <summary className="cursor-pointer text-sm font-semibold">
        Rooms and class offerings
      </summary>
      {(save.error || options.error) && (
        <p role="alert" className="pt-2 text-sm text-red-600">
          {(save.error || options.error)?.message}
        </p>
      )}
      {save.isSuccess && (
        <p role="status" className="pt-2 text-sm">
          Configuration saved.
        </p>
      )}
      <div className="mt-3 grid gap-4 lg:grid-cols-2">
        <div className="space-y-2">
          <h2 className="font-semibold">Rooms</h2>
          <ul className="text-sm">
            {options.data?.rooms.map((room) => (
              <li key={room.publicId}>
                {room.code} ·{" "}
                {
                  options.data?.campuses.find(
                    (campus) => campus.publicId === room.campusPublicId,
                  )?.label
                }{" "}
                · {room.capacity} seats
                {room.isLaboratory ? " · Laboratory" : ""}
              </li>
            ))}
          </ul>
          <form
            className="flex flex-wrap items-end gap-2"
            onSubmit={(event) => form(event, "room")}
          >
            <label className="form-label">
              Campus
              <Select className="input" name="campus" required>
                <option value="">Select</option>
                {options.data?.campuses.map((item) => (
                  <option value={item.publicId} key={item.publicId}>
                    {item.label}
                  </option>
                ))}
              </Select>
            </label>
            <label className="form-label">
              Room code
              <Input
                className="input max-w-32"
                name="code"
                required
                maxLength={40}
              />
            </label>
            <label className="form-label">
              Capacity
              <Input
                className="input max-w-24"
                name="capacity"
                type="number"
                min="1"
                max="1000"
                required
              />
            </label>
            <label className="text-sm">
              <Input name="laboratory" type="checkbox" /> Laboratory
            </label>
            <Button
              className="button secondary"
              type="submit"
              disabled={save.isPending}
            >
              Add room
            </Button>
          </form>
        </div>
        <form
          className="flex flex-wrap items-end gap-2"
          onSubmit={(event) => form(event, "offering")}
        >
          <h2 className="w-full font-semibold">Create current-term offering</h2>
          <label className="form-label">
            Campus
            <Select className="input" name="campus" required>
              <option value="">Select</option>
              {options.data?.campuses.map((item) => (
                <option value={item.publicId} key={item.publicId}>
                  {item.label}
                </option>
              ))}
            </Select>
          </label>
          <label className="form-label">
            Subject
            <Select className="input max-w-60" name="subject" required>
              <option value="">Select</option>
              {options.data?.subjects.map((item) => (
                <option value={item.publicId} key={item.publicId}>
                  {item.label}
                </option>
              ))}
            </Select>
          </label>
          <label className="form-label">
            Section
            <Input
              className="input max-w-32"
              name="section"
              required
              maxLength={40}
            />
          </label>
          <label className="form-label">
            Capacity
            <Input
              className="input max-w-24"
              name="capacity"
              type="number"
              min="1"
              max="1000"
              required
            />
          </label>
          <label className="text-sm">
            <Input name="laboratory" type="checkbox" /> Requires laboratory
          </label>
          <Button
            className="button secondary"
            type="submit"
            disabled={save.isPending}
          >
            Create offering
          </Button>
        </form>
      </div>
    </details>
  );
}
