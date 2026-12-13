import type { AcademicCatalog } from "@/services/api";
import { request } from "@/shared/api/client";

export const academicApi = {
  academicCatalog: () => request<AcademicCatalog>("/academics/catalog"),
  createVersion: (payload: {
    programPublicId: string;
    label: string;
    copyFromPublicId?: string;
  }) =>
    request<AcademicCatalog>("/academics/catalog/curriculum/versions", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  publishVersion: (publicId: string) =>
    request<AcademicCatalog>(
      `/academics/catalog/curriculum/versions/${publicId}/publish`,
      { method: "POST" },
    ),
  addCurriculumCourse: (payload: {
    programPublicId: string;
    subjectPublicId: string;
    yearLevel: string;
    semester: number;
    isRequired: boolean;
    sequence?: number;
    curriculumVersionPublicId: string;
  }) =>
    request<AcademicCatalog>("/academics/catalog/curriculum", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  removeCurriculumCourse: (publicId: string) =>
    request<AcademicCatalog>(`/academics/catalog/curriculum/${publicId}`, {
      method: "DELETE",
    }),
  addSubjectPrerequisite: (
    subjectPublicId: string,
    prerequisiteSubjectPublicId: string,
    isCorequisite: boolean,
  ) =>
    request<AcademicCatalog>("/academics/catalog/prerequisites", {
      method: "POST",
      body: JSON.stringify({
        subjectPublicId,
        prerequisiteSubjectPublicId,
        isCorequisite,
      }),
    }),
  removeSubjectPrerequisite: (publicId: string) =>
    request<AcademicCatalog>(`/academics/catalog/prerequisites/${publicId}`, {
      method: "DELETE",
    }),
};
