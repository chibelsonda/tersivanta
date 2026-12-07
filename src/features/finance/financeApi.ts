import type { FinanceAccountDetail, FinanceOverview } from "@/shared/api/types";
import { request } from "@/shared/api/client";

export const financeApi = {
  financeOverview: () => request<FinanceOverview>("/finance/overview"),
  financeAccount: (studentPublicId: string, termPublicId: string) =>
    request<FinanceAccountDetail>(
      `/finance/students/${studentPublicId}/accounts/${termPublicId}`,
    ),
  generateAssessment: (payload: {
    studentPublicId: string;
    academicTermPublicId: string;
    tuitionPerUnit: number;
    miscellaneousFee: number;
  }) =>
    request<FinanceAccountDetail>("/finance/assessments", {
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
