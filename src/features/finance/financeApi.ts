import type {
  AssessmentInstallment,
  CheckoutAccount,
  CheckoutAccountIdentifiers,
  CheckoutAvailability,
  HostedCheckout,
  PaymentMethod,
  PaymentReceipt,
  FinanceAccountDetail,
  FinanceOverview,
  DailyCollections,
  CollectionReconciliation,
  PortalOption,
  TuitionSchedule,
  SaveCollectionReconciliation,
} from "@/services/api";
import { request } from "@/shared/api/client";

type CollectionQuery = {
  date: string;
  campusPublicId: string | null;
  departmentPublicId: string | null;
  page: number;
  pageSize: number;
};

function collectionQuery({
  date,
  campusPublicId,
  departmentPublicId,
  page,
  pageSize,
}: CollectionQuery) {
  const query = new URLSearchParams({
    page: String(page),
    pageSize: String(pageSize),
  });
  if (date) query.set("date", date);
  if (campusPublicId) query.set("campusPublicId", campusPublicId);
  if (departmentPublicId) query.set("departmentPublicId", departmentPublicId);
  return query;
}

export const financeApi = {
  checkoutAvailability: (signal: AbortSignal) =>
    request<CheckoutAvailability>("/finance/checkout-sessions/availability", {
      signal,
    }),
  checkoutAccount: (account: CheckoutAccountIdentifiers, signal: AbortSignal) =>
    request<CheckoutAccount>(
      `/finance/checkout-sessions?${new URLSearchParams(account)}`,
      { signal },
    ),
  beginCheckout: (
    payload: CheckoutAccountIdentifiers & { requestId: string; amount: number },
  ) =>
    request<HostedCheckout>("/finance/checkout-sessions", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
  updateCheckout: (
    id: string,
    action: "refresh" | "expire" | "recover",
    sessionId?: string,
  ) =>
    request<HostedCheckout>(`/finance/checkout-sessions/${id}/${action}`, {
      method: "POST",
      body: sessionId ? JSON.stringify({ sessionId }) : undefined,
    }),
  paymentMethods: (signal: AbortSignal) =>
    request<PaymentMethod[]>("/finance/payment-methods", { signal }),
  paymentMethodConfiguration: (signal: AbortSignal) =>
    request<PaymentMethod[]>("/finance/payment-methods/configuration", {
      signal,
    }),
  savePaymentMethod: (
    payload: Omit<PaymentMethod, "publicId"> & { publicId?: string },
  ) =>
    request<PaymentMethod>("/finance/payment-methods", {
      method: "PUT",
      body: JSON.stringify(payload),
    }),
  dailyCollections: (filter: CollectionQuery, signal: AbortSignal) =>
    request<DailyCollections>(
      `/finance/collections?${collectionQuery(filter)}`,
      { signal },
    ),
  reconciliationHistory: (filter: CollectionQuery, signal: AbortSignal) =>
    request<{ items: CollectionReconciliation[]; total: number }>(
      `/finance/collections/reconciliations?${collectionQuery(filter)}`,
      { signal },
    ),
  saveReconciliation: (payload: SaveCollectionReconciliation) =>
    request<CollectionReconciliation>("/finance/collections/reconciliations", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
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
    paymentMethodPublicId?: string;
  }) =>
    request<FinanceAccountDetail>("/finance/payments", {
      method: "POST",
      body: JSON.stringify(payload),
    }),
};
