import type { Student, StudentDetail } from "@/shared/api/types";
import { request } from "@/shared/api/client";

export const studentsApi = {
  students: (search = "") =>
    request<{ items: Student[]; total: number }>(
      `/students?search=${encodeURIComponent(search)}&pageSize=25`,
    ),
  student: (publicId: string) =>
    request<StudentDetail>(`/students/${publicId}`),
};
