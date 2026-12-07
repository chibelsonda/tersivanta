import type { AcademicCatalog } from "@/shared/api/types";
import { request } from "@/shared/api/client";

export const academicApi = {
  academicCatalog: () => request<AcademicCatalog>("/academics/catalog"),
  addCurriculumCourse: (payload: {
    programPublicId: string;
    subjectPublicId: string;
    yearLevel: string;
    semester: number;
    isRequired: boolean;
    sequence?: number;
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
  ) =>
    request<AcademicCatalog>("/academics/catalog/prerequisites", {
      method: "POST",
      body: JSON.stringify({ subjectPublicId, prerequisiteSubjectPublicId }),
    }),
  removeSubjectPrerequisite: (publicId: string) =>
    request<AcademicCatalog>(`/academics/catalog/prerequisites/${publicId}`, {
      method: "DELETE",
    }),
};
