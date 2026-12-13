import type { AssessmentInstallment, PaymentReceipt } from "@/services/api";
import type {
  FinanceAccountDetail,
  FinanceOverview,
  PortalOption,
  TuitionSchedule,
} from "@/services/api";
import { request } from "@/shared/api/client";

export const financeApi = {
  receipt: (id: string, signal: AbortSignal) =>
    request<PaymentReceipt>(`/payment-receipts/${id}`, { signal }),
  saveInstallments: (
    id: string,
    installments: { dueOn: string; amount: number }[],
  ) =>
    request<AssessmentInstallment[]>(
      `/finance/assessments/${id}/installments`,
      { method: "PUT", body: JSON.stringify({ installments }) },
    ),
  financeOverview: () => request<FinanceOverview>("/finance/overview"),
  financeAccount: (studentPublicId: string, termPublicId: string) =>
    request<FinanceAccountDetail>(
      `/finance/students/${studentPublicId}/accounts/${termPublicId}`,
    ),
  generateAssessment: (payload: {
    studentPublicId: string;
    academicTermPublicId: string;
  }) =>
    request<FinanceAccountDetail>("/finance/assessments", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  tuitionPrograms: (signal: AbortSignal) =>
    request<PortalOption[]>("/finance/tuition/programs", { signal }),
  tuition: (term: string, signal: AbortSignal) =>
    request<TuitionSchedule[]>(`/finance/terms/${term}/tuition`, { signal }),
  saveTuition: (
    term: string,
    payload: Omit<TuitionSchedule, "publicId" | "program">,
  ) =>
    request<TuitionSchedule>(`/finance/terms/${term}/tuition`, {
      method: "PUT",
      body: JSON.stringify(payload),
    }),
  correctPayment: (
    id: string,
    action: "refund" | "reverse",
    payload: { amount?: number; reason: string; idempotencyKey: string },
  ) =>
    request<FinanceAccountDetail>(`/finance/payments/${id}/${action}`, {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  postPayment: (payload: {
    studentPublicId: string;
    academicTermPublicId: string;
    amount: number;
    reference: string;
    idempotencyKey: string;
  }) =>
    request<FinanceAccountDetail>("/finance/payments", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  createPaymentIntent: (payload: {
    studentPublicId: string;
    academicTermPublicId: string;
    amount: number;
    provider: string;
    externalPaymentId: string;
    idempotencyKey: string;
  }) =>
    request<FinanceAccountDetail>("/finance/payment-intents", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
};
