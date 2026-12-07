import type {
  DocumentDownload,
  DocumentRequest,
  DocumentRequestOverview,
} from "@/shared/api/types";
import { request } from "@/shared/api/client";

export const registrarApi = {
  registrarDocumentRequests: () =>
    request<DocumentRequestOverview>("/registrar/document-requests"),
  createDocumentRequest: (payload: {
    studentPublicId: string;
    documentType: string;
    purpose: string;
  }) =>
    request<DocumentRequest>("/registrar/document-requests", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  issueDocumentRequest: (publicId: string, notes?: string) =>
    request<DocumentRequest>(`/registrar/document-requests/${publicId}/issue`, {
      method: "POST",
      body: JSON.stringify({ notes }),
    }),
  downloadDocumentRequest: (publicId: string) =>
    request<DocumentDownload>(
      `/registrar/document-requests/${publicId}/download`,
    ),
};
