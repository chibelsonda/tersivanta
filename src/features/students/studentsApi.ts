import type {
  Student,
  StudentDetail,
  StudentDirectoryFilters,
  StudentDirectoryOptions,
  StudentAcademicHistory,
} from "@/services/api";
import { request, requestBlob } from "@/shared/api/client";

function directoryParams(filters: StudentDirectoryFilters) {
  const params = new URLSearchParams({ pageSize: "25" });
  for (const [name, value] of Object.entries(filters)) {
    if (value) params.set(name, String(value));
  }
  return params;
}

export const studentsApi = {
  academicHistory: (id: string, signal: AbortSignal) =>
    request<StudentAcademicHistory>(`/students/${id}/academic-history`, {
      signal,
    }),
  transfer: (
    id: string,
    payload: {
      campusPublicId: string;
      programPublicId: string;
      reason: string;
    },
  ) =>
    requestBlob(`/students/${id}/transfer`, {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  credit: (
    id: string,
    payload: { subjectPublicId: string; origin: string; reference: string },
  ) =>
    request(`/students/${id}/credits`, {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  students: (
    filters: StudentDirectoryFilters = {
      search: "",
      status: "",
      campusPublicId: "",
      programPublicId: "",
      sort: "name",
      page: 1,
    },
    signal?: AbortSignal,
  ) =>
    request<{ items: Student[]; total: number }>(
      `/students?${directoryParams(filters)}`,
      { signal },
    ),
  options: (signal: AbortSignal) =>
    request<StudentDirectoryOptions>("/students/options", { signal }),
  export: (filters: StudentDirectoryFilters) =>
    requestBlob(`/students/export.csv?${directoryParams(filters)}`),
  create: (values: {
    studentNumber: string;
    firstName: string;
    lastName: string;
    email: string;
    campusPublicId: string;
    programPublicId: string;
    yearLevel: string;
  }) =>
    request<{ publicId: string }>("/students", {
      method: "POST",
      body: JSON.stringify(values),
    }),
  student: (publicId: string, signal?: AbortSignal) =>
    request<StudentDetail>(`/students/${publicId}`, { signal }),
};
