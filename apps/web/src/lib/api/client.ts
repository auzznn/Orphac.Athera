import createClient from "openapi-fetch";
import type { components, paths } from "./schema";

export type CurrentUserResponse = components["schemas"]["CurrentUserResponse"];
export type AuthSessionResponse = components["schemas"]["AuthSessionResponse"];
export type StepUpResponse = components["schemas"]["StepUpResponse"];
export type HealthResponse = components["schemas"]["HealthResponse"];
export type WorkspacesResponse = components["schemas"]["WorkspacesResponse"];
export type AuthorizedTenantDto = components["schemas"]["AuthorizedTenantDto"];
export type LegalEntityDto = components["schemas"]["LegalEntityDto"];
export type TenantEntitiesResponse = components["schemas"]["TenantEntitiesResponse"];
export type EntityWorkspaceDetailResponse = components["schemas"]["EntityWorkspaceDetailResponse"];
export type ModuleNavigationItemDto = components["schemas"]["ModuleNavigationItemDto"];

export type MfaSetupResponse = components["schemas"]["MfaSetupResponse"];
export type RecoveryCodesResponse = components["schemas"]["RecoveryCodesResponse"];
export type PasskeyListResponse = components["schemas"]["PasskeyListResponse"];
export type PasskeyItemResponse = components["schemas"]["PasskeyItemResponse"];
export type PasskeyOptionsResponse = components["schemas"]["PasskeyOptionsResponse"];
export type AuthSessionListResponse = components["schemas"]["AuthSessionListResponse"];
export type AuthSessionItemResponse = components["schemas"]["AuthSessionItemResponse"];
export type SecurityEventListResponse = components["schemas"]["SecurityEventListResponse"];
export type SecurityEventItemResponse = components["schemas"]["SecurityEventItemResponse"];
export type MfaVerifyResponse = components["schemas"]["MfaVerifyResponse"];
export type AdminOverviewResponse = components["schemas"]["AdminOverviewResponse"];
export type EntityMemberDto = components["schemas"]["EntityMemberDto"];
export type InvitationDto = components["schemas"]["InvitationDto"];
export type ApprovalPolicyDto = components["schemas"]["ApprovalPolicyDto"];
export type AuditEventDto = components["schemas"]["AuditEventDto"];
export type OutboxSummaryDto = components["schemas"]["OutboxSummaryDto"];
export type CreateInvitationRequest = components["schemas"]["CreateInvitationRequest"];
export type CreateInvitationResponse = components["schemas"]["CreateInvitationResponse"];
export type AcceptInvitationResponse = components["schemas"]["AcceptInvitationResponse"];
export type ApprovalCaseDto = components["schemas"]["ApprovalCaseDto"];
export type ApprovalCasesResponse = components["schemas"]["ApprovalCasesResponse"];
export type CreateApprovalCaseRequest = components["schemas"]["CreateApprovalCaseRequest"];
export type DecideApprovalCaseRequest = components["schemas"]["DecideApprovalCaseRequest"];
export type OutboxDispatchResponse = components["schemas"]["OutboxDispatchResponse"];

export type DevConsoleWorkspacesResponse = components["schemas"]["DevConsoleWorkspacesResponse"];
export type CreateDevUserRequest = components["schemas"]["CreateDevUserRequest"];
export type CreateDevUserResponse = components["schemas"]["CreateDevUserResponse"];
export type DevSubscriptionResponse = components["schemas"]["DevSubscriptionResponse"];

export type OperatorPartnerListResponse = components["schemas"]["OperatorPartnerListResponse"];
export type OperatorPartnerDetailResponse = components["schemas"]["OperatorPartnerDetailResponse"];
export type OperatorUserListResponse = components["schemas"]["OperatorUserListResponse"];
export type OperatorUserDetailResponse = components["schemas"]["OperatorUserDetailResponse"];
export type OperatorActivityResponse = components["schemas"]["OperatorActivityResponse"];
export type CreateOperatorPartnerRequest = components["schemas"]["CreateOperatorPartnerRequest"];
export type CreateOperatorPartnerResponse = components["schemas"]["CreateOperatorPartnerResponse"];
export type OperatorLifecycleResponse = components["schemas"]["OperatorLifecycleResponse"];
export type UpdateOperatorProfileRequest = components["schemas"]["UpdateOperatorProfileRequest"];
export type OperatorUserActionResponse = components["schemas"]["OperatorUserActionResponse"];
export type OperatorRevokeSessionsResponse = components["schemas"]["OperatorRevokeSessionsResponse"];
export type OperatorUserSetupLinkResponse = components["schemas"]["OperatorUserSetupLinkResponse"];
export type OperatorWorkspaceProfile = components["schemas"]["OperatorWorkspaceProfile"];
export type OperatorSubscriptionItem = components["schemas"]["OperatorSubscriptionItem"];
export type OperatorSubscriptionHistoryItem = components["schemas"]["OperatorSubscriptionHistoryItem"];
export type RecordOperatorSubscriptionRequest = components["schemas"]["RecordOperatorSubscriptionRequest"];
export type RecordOperatorSubscriptionResponse = components["schemas"]["RecordOperatorSubscriptionResponse"];
export type AddOperatorEntityAdminResponse = components["schemas"]["AddOperatorEntityAdminResponse"];
export type OperatorRosterResponse = components["schemas"]["OperatorRosterResponse"];
export type OperatorRosterItem = components["schemas"]["OperatorRosterItem"];
export type SuperAdminRequestItem = components["schemas"]["SuperAdminRequestItem"];
export type CreateOperatorResponse = components["schemas"]["CreateOperatorResponse"];
export type OperatorActionDoneResponse = components["schemas"]["OperatorActionDoneResponse"];
export type OperatorSetupLinkResponse = components["schemas"]["OperatorSetupLinkResponse"];
export type CreateSuperAdminRequestResponse = components["schemas"]["CreateSuperAdminRequestResponse"];

export type PartnerContactDto = components["schemas"]["PartnerContactDto"];
export type PartnerEntityProfileDto = components["schemas"]["PartnerEntityProfileDto"];
export type PartnerListItemDto = components["schemas"]["PartnerListItemDto"];
export type PartnerDetailDto = components["schemas"]["PartnerDetailDto"];
export type PagedPartnersResponse = components["schemas"]["PagedPartnersResponse"];
export type CreatePartnerRequest = components["schemas"]["CreatePartnerRequest"];
export type UpdatePartnerRequest = components["schemas"]["UpdatePartnerRequest"];
export type CreatePartnerContactRequest = components["schemas"]["CreatePartnerContactRequest"];
export type UpsertPartnerEntityProfileRequest = components["schemas"]["UpsertPartnerEntityProfileRequest"];

export type UnitOfMeasureDto = components["schemas"]["UnitOfMeasureDto"];
export type UomListResponse = components["schemas"]["UomListResponse"];
export type CreateUomRequest = components["schemas"]["CreateUomRequest"];
export type ItemUomDto = components["schemas"]["ItemUomDto"];
export type ItemEntityPolicyDto = components["schemas"]["ItemEntityPolicyDto"];
export type ItemListItemDto = components["schemas"]["ItemListItemDto"];
export type ItemDetailDto = components["schemas"]["ItemDetailDto"];
export type PagedItemsResponse = components["schemas"]["PagedItemsResponse"];
export type CreateItemRequest = components["schemas"]["CreateItemRequest"];
export type UpdateItemRequest = components["schemas"]["UpdateItemRequest"];
export type UpsertItemUomRequest = components["schemas"]["UpsertItemUomRequest"];
export type UpsertItemEntityPolicyRequest = components["schemas"]["UpsertItemEntityPolicyRequest"];
export type ConvertQuantityPreviewRequest = components["schemas"]["ConvertQuantityPreviewRequest"];
export type ConvertQuantityPreviewResponse = components["schemas"]["ConvertQuantityPreviewResponse"];

export type GlAccountDto = components["schemas"]["GlAccountDto"];
export type GlAccountListResponse = components["schemas"]["GlAccountListResponse"];
export type CreateGlAccountRequest = components["schemas"]["CreateGlAccountRequest"];
export type UpdateGlAccountRequest = components["schemas"]["UpdateGlAccountRequest"];
export type FinancialPeriodDto = components["schemas"]["FinancialPeriodDto"];
export type FinancialPeriodListResponse = components["schemas"]["FinancialPeriodListResponse"];
export type CreateFinancialPeriodRequest = components["schemas"]["CreateFinancialPeriodRequest"];
export type CloseFinancialPeriodRequest = components["schemas"]["CloseFinancialPeriodRequest"];
export type FiscalYearDto = components["schemas"]["FiscalYearDto"];
export type FiscalYearListResponse = components["schemas"]["FiscalYearListResponse"];
export type AccountingBookDto = components["schemas"]["AccountingBookDto"];
export type AccountingBookPeriodDto = components["schemas"]["AccountingBookPeriodDto"];
export type CreateAccountingBookRequest = components["schemas"]["CreateAccountingBookRequest"];
export type AccountMappingDto = components["schemas"]["AccountMappingDto"];
export type AccountMappingListResponse = components["schemas"]["AccountMappingListResponse"];
export type UpsertAccountMappingRequest = components["schemas"]["UpsertAccountMappingRequest"];
export type TaxCodeDto = components["schemas"]["TaxCodeDto"];
export type TaxCodeListResponse = components["schemas"]["TaxCodeListResponse"];
export type CreateTaxCodeRequest = components["schemas"]["CreateTaxCodeRequest"];
export type EvaluateTaxPreviewRequest = components["schemas"]["EvaluateTaxPreviewRequest"];
export type EvaluateTaxPreviewResponse = components["schemas"]["EvaluateTaxPreviewResponse"];
export type JournalLineInputDto = components["schemas"]["JournalLineInputDto"];
export type SubmitJournalRequestRequest = components["schemas"]["SubmitJournalRequestRequest"];
export type SubmitJournalReversalRequest = components["schemas"]["SubmitJournalReversalRequest"];
export type DecideJournalRequestRequest = components["schemas"]["DecideJournalRequestRequest"];
export type JournalRequestDetailDto = components["schemas"]["JournalRequestDetailDto"];
export type JournalRequestListItemDto = components["schemas"]["JournalRequestListItemDto"];
export type PagedJournalRequestsResponse = components["schemas"]["PagedJournalRequestsResponse"];
export type JournalListItemDto = components["schemas"]["JournalListItemDto"];
export type PagedJournalsResponse = components["schemas"]["PagedJournalsResponse"];
export type JournalLineDto = components["schemas"]["JournalLineDto"];
export type JournalDetailDto = components["schemas"]["JournalDetailDto"];

export type ProcurementReferenceDataResponse = components["schemas"]["ProcurementReferenceDataResponse"];
export type ProcurementSupplierOptionDto = components["schemas"]["ProcurementSupplierOptionDto"];
export type ProcurementItemOptionDto = components["schemas"]["ProcurementItemOptionDto"];
export type ProcurementItemUomOptionDto = components["schemas"]["ProcurementItemUomOptionDto"];
export type ProcurementTaxOptionDto = components["schemas"]["ProcurementTaxOptionDto"];
export type DeliveryTolerancePolicyDto = components["schemas"]["DeliveryTolerancePolicyDto"];
export type PurchaseOrderListResponse = components["schemas"]["PurchaseOrderListResponse"];
export type PurchaseOrderSummaryDto = components["schemas"]["PurchaseOrderSummaryDto"];
export type PurchaseOrderDetailDto = components["schemas"]["PurchaseOrderDetailDto"];
export type PurchaseOrderRevisionDto = components["schemas"]["PurchaseOrderRevisionDto"];
export type PurchaseOrderLineDto = components["schemas"]["PurchaseOrderLineDto"];
export type DocumentApprovalDto = components["schemas"]["DocumentApprovalDto"];
export type PoRevisionDiffReportDto = components["schemas"]["PoRevisionDiffReportDto"];
export type PoHeaderFieldDiffDto = components["schemas"]["PoHeaderFieldDiffDto"];
export type PoLineDiffItemDto = components["schemas"]["PoLineDiffItemDto"];
export type PoLineInputDto = components["schemas"]["PoLineInputDto"];
export type CreatePurchaseOrderRequest = components["schemas"]["CreatePurchaseOrderRequest"];
export type UpdatePurchaseOrderRevisionRequest = components["schemas"]["UpdatePurchaseOrderRevisionRequest"];
export type CreatePoAmendmentRequest = components["schemas"]["CreatePoAmendmentRequest"];
export type SubmitPoRevisionRequest = components["schemas"]["SubmitPoRevisionRequest"];
export type DecidePoRevisionRequest = components["schemas"]["DecidePoRevisionRequest"];
export type CloseOrCancelPoRequest = components["schemas"]["CloseOrCancelPoRequest"];
export type EligiblePoReceivingUomDto = components["schemas"]["EligiblePoReceivingUomDto"];
export type EligiblePoReceivingLineDto = components["schemas"]["EligiblePoReceivingLineDto"];
export type EligiblePurchaseOrderForReceivingDto =
  components["schemas"]["EligiblePurchaseOrderForReceivingDto"];
export type EligibleReceivingPosResponse = components["schemas"]["EligibleReceivingPosResponse"];
export type GoodsReceiptSummaryDto = components["schemas"]["GoodsReceiptSummaryDto"];
export type GoodsReceiptListResponse = components["schemas"]["GoodsReceiptListResponse"];
export type GoodsReceiptLineDto = components["schemas"]["GoodsReceiptLineDto"];
export type DockCheckHistoryDto = components["schemas"]["DockCheckHistoryDto"];
export type GoodsReceiptDetailDto = components["schemas"]["GoodsReceiptDetailDto"];
export type ArrivalLineRequest = components["schemas"]["ArrivalLineRequest"];
export type RecordGoodsReceiptRequest = components["schemas"]["RecordGoodsReceiptRequest"];
export type RecordDockCheckRequest = components["schemas"]["RecordDockCheckRequest"];

export type GoodsReceiptLinkedAcceptanceDto =
  components["schemas"]["GoodsReceiptLinkedAcceptanceDto"];
export type AcceptReceiptLineRequest = components["schemas"]["AcceptReceiptLineRequest"];
export type PreviewReceiptAcceptanceRequest =
  components["schemas"]["PreviewReceiptAcceptanceRequest"];
export type AcceptReceiptRequest = components["schemas"]["AcceptReceiptRequest"];
export type AcceptancePreviewLineDto = components["schemas"]["AcceptancePreviewLineDto"];
export type PreviewJournalSuggestionDto = components["schemas"]["PreviewJournalSuggestionDto"];
export type AcceptancePreviewDto = components["schemas"]["AcceptancePreviewDto"];
export type ValuedAcceptanceLineDto = components["schemas"]["ValuedAcceptanceLineDto"];
export type ValuedAcceptanceSummaryDto = components["schemas"]["ValuedAcceptanceSummaryDto"];
export type ValuedAcceptanceListResponse = components["schemas"]["ValuedAcceptanceListResponse"];
export type ValuedAcceptanceDetailDto = components["schemas"]["ValuedAcceptanceDetailDto"];
export type StockPositionOverviewDto = components["schemas"]["StockPositionOverviewDto"];
export type StockMovementSummaryDto = components["schemas"]["StockMovementSummaryDto"];
export type ReceiptAccrualOverviewDto = components["schemas"]["ReceiptAccrualOverviewDto"];
export type InventoryOverviewResponse = components["schemas"]["InventoryOverviewResponse"];
export type ValuationEntryLedgerDto = components["schemas"]["ValuationEntryLedgerDto"];
export type ItemValuationLedgerResponse = components["schemas"]["ItemValuationLedgerResponse"];
export type WarehouseDto = components["schemas"]["WarehouseDto"];
export type WarehouseLocationDto = components["schemas"]["WarehouseLocationDto"];
export type WarehouseListResponse = components["schemas"]["WarehouseListResponse"];
export type CreateWarehouseRequest = components["schemas"]["CreateWarehouseRequest"];
export type CreateWarehouseLocationRequest = components["schemas"]["CreateWarehouseLocationRequest"];
export type StockLotSummaryDto = components["schemas"]["StockLotSummaryDto"];
export type StockLocationBalanceDto = components["schemas"]["StockLocationBalanceDto"];
export type StockReservationDto = components["schemas"]["StockReservationDto"];
export type InspectionDispositionDto = components["schemas"]["InspectionDispositionDto"];
export type ReceiptInspectionSummaryDto = components["schemas"]["ReceiptInspectionSummaryDto"];
export type ItemReconciliationDto = components["schemas"]["ItemReconciliationDto"];
export type ItemMovementTraceDto = components["schemas"]["ItemMovementTraceDto"];
export type ItemStockDetailResponse = components["schemas"]["ItemStockDetailResponse"];
export type TransferStockLocationRequest = components["schemas"]["TransferStockLocationRequest"];
export type StockStatusTransitionRequest = components["schemas"]["StockStatusTransitionRequest"];
export type RecordInspectionDispositionRequest =
  components["schemas"]["RecordInspectionDispositionRequest"];
export type InspectionDispositionOutcomeDto = components["schemas"]["InspectionDispositionOutcomeDto"];
export type CreateStockReservationRequest = components["schemas"]["CreateStockReservationRequest"];
export type ReleaseStockReservationRequest = components["schemas"]["ReleaseStockReservationRequest"];
export type StockReservationOutcomeDto = components["schemas"]["StockReservationOutcomeDto"];
export type InventoryMovementResultDto = components["schemas"]["InventoryMovementResultDto"];
export type CreateOperationalIssueRequest = components["schemas"]["CreateOperationalIssueRequest"];
export type OperationalIssueOutcomeDto = components["schemas"]["OperationalIssueOutcomeDto"];

export type BillLineInputRequest = components["schemas"]["BillLineInputRequest"];
export type PreviewSupplierBillRequest = components["schemas"]["PreviewSupplierBillRequest"];
export type CreateSupplierBillRequest = components["schemas"]["CreateSupplierBillRequest"];
export type UpdateSupplierBillRequest = components["schemas"]["UpdateSupplierBillRequest"];
export type DecideSupplierBillRequest = components["schemas"]["DecideSupplierBillRequest"];
export type PostSupplierBillRequest = components["schemas"]["PostSupplierBillRequest"];
export type UpdateBillPaymentBlockRequest = components["schemas"]["UpdateBillPaymentBlockRequest"];
export type UpdateInvoiceMatchPolicyRequest = components["schemas"]["UpdateInvoiceMatchPolicyRequest"];
export type InvoiceMatchPolicyDto = components["schemas"]["InvoiceMatchPolicyDto"];
export type PayableTaxCodeDto = components["schemas"]["PayableTaxCodeDto"];
export type EligibleAccrualLineDto = components["schemas"]["EligibleAccrualLineDto"];
export type MatchedLineComparisonDto = components["schemas"]["MatchedLineComparisonDto"];
export type BillJournalSuggestionDto = components["schemas"]["BillJournalSuggestionDto"];
export type SupplierBillPreviewResponse = components["schemas"]["SupplierBillPreviewResponse"];
export type SupplierBillSummaryDto = components["schemas"]["SupplierBillSummaryDto"];
export type SupplierBillLineDto = components["schemas"]["SupplierBillLineDto"];
export type InvoiceMatchEvaluationDto = components["schemas"]["InvoiceMatchEvaluationDto"];
export type SupplierBillReceiptMatchDto = components["schemas"]["SupplierBillReceiptMatchDto"];
export type InvoicePriceAdjustmentDto = components["schemas"]["InvoicePriceAdjustmentDto"];
export type TaxDeterminationDto = components["schemas"]["TaxDeterminationDto"];
export type PayableItemDto = components["schemas"]["PayableItemDto"];
export type SupplierBillDetailResponse = components["schemas"]["SupplierBillDetailResponse"];
export type PayablesOverviewResponse = components["schemas"]["PayablesOverviewResponse"];
export type ReturnMatrixRuleDto = components["schemas"]["ReturnMatrixRuleDto"];
export type ReturnStockBalanceOptionDto = components["schemas"]["ReturnStockBalanceOptionDto"];
export type QueuedUnvaluedRejectionDto = components["schemas"]["QueuedUnvaluedRejectionDto"];
export type QueuedValuedUnbilledLineDto = components["schemas"]["QueuedValuedUnbilledLineDto"];
export type QueuedValuedBilledLineDto = components["schemas"]["QueuedValuedBilledLineDto"];
export type SupplierReturnSummaryDto = components["schemas"]["SupplierReturnSummaryDto"];
export type SupplierReturnLineDto = components["schemas"]["SupplierReturnLineDto"];
export type SupplierReturnEvaluatedLineDto = components["schemas"]["SupplierReturnEvaluatedLineDto"];
export type SupplierReturnJournalSuggestionDto = components["schemas"]["SupplierReturnJournalSuggestionDto"];
export type SupplierReturnPreviewResponse = components["schemas"]["SupplierReturnPreviewResponse"];
export type ReplacementAuthorizationDto = components["schemas"]["ReplacementAuthorizationDto"];
export type SupplierCreditDto = components["schemas"]["SupplierCreditDto"];
export type SupplierReturnDetailResponse = components["schemas"]["SupplierReturnDetailResponse"];
export type ReturnsOverviewResponse = components["schemas"]["ReturnsOverviewResponse"];
export type ReturnLineInputRequest = components["schemas"]["ReturnLineInputRequest"];
export type PreviewSupplierReturnRequest = components["schemas"]["PreviewSupplierReturnRequest"];
export type CreateSupplierReturnRequest = components["schemas"]["CreateSupplierReturnRequest"];
export type UpdateSupplierReturnRequest = components["schemas"]["UpdateSupplierReturnRequest"];
export type DecideSupplierReturnRequest = components["schemas"]["DecideSupplierReturnRequest"];
export type ExecuteSupplierReturnRequest = components["schemas"]["ExecuteSupplierReturnRequest"];
export type ReceiveReplacementRequest = components["schemas"]["ReceiveReplacementRequest"];
export type UpsertBankAccountRequest = components["schemas"]["UpsertBankAccountRequest"];
export type PaymentAllocationInputRequest = components["schemas"]["PaymentAllocationInputRequest"];
export type CreateSupplierPaymentProposalRequest = components["schemas"]["CreateSupplierPaymentProposalRequest"];
export type UpdateSupplierPaymentProposalRequest = components["schemas"]["UpdateSupplierPaymentProposalRequest"];
export type SimulatePaymentInstructionRequest = components["schemas"]["SimulatePaymentInstructionRequest"];
export type ReleaseSupplierPaymentRequest = components["schemas"]["ReleaseSupplierPaymentRequest"];
export type RejectReleasedPaymentRequest = components["schemas"]["RejectReleasedPaymentRequest"];
export type BankStatementLineImportRequest = components["schemas"]["BankStatementLineImportRequest"];
export type ImportBankStatementRequest = components["schemas"]["ImportBankStatementRequest"];
export type ReconcileBankStatementLineRequest = components["schemas"]["ReconcileBankStatementLineRequest"];
export type ReverseBankMatchRequest = components["schemas"]["ReverseBankMatchRequest"];
export type BankAccountDto = components["schemas"]["BankAccountDto"];
export type BankCsvProfile = components["schemas"]["BankCsvProfile"];
export type BankMatchingRule = components["schemas"]["BankMatchingRule"];
export type BankMatchingRuleState = components["schemas"]["BankMatchingRuleState"];
export type PaymentAllocationDto = components["schemas"]["PaymentAllocationDto"];
export type PaymentInstructionDto = components["schemas"]["PaymentInstructionDto"];
export type SupplierPaymentSummaryDto = components["schemas"]["SupplierPaymentSummaryDto"];
export type BankStatementDto = components["schemas"]["BankStatementDto"];
export type BankStatementLineDto = components["schemas"]["BankStatementLineDto"];
export type BankPaymentMatchDto = components["schemas"]["BankPaymentMatchDto"];
export type ClearingReconciliationProofDto = components["schemas"]["ClearingReconciliationProofDto"];
export type PaymentsGlAccountOptionDto = components["schemas"]["PaymentsGlAccountOptionDto"];
export type PaymentsOverviewResponse = components["schemas"]["PaymentsOverviewResponse"];
export type SupplierPaymentDetailResponse = components["schemas"]["SupplierPaymentDetailResponse"];

export interface ApiProblemError {
  status: number;
  errorCode: string;
  title: string;
  detail: string;
  traceId?: string;
}

const rawClient = createClient<paths>({
  baseUrl: "",
  credentials: "include",
});

let cachedCsrfToken: string | null = null;

export function setCsrfToken(token: string | null): void {
  cachedCsrfToken = token;
}

export const STEP_UP_REQUIRED_EVENT = "athera:step-up-required";

export function extractProblemError(error: unknown, fallbackStatus: number): ApiProblemError {
  const problem = ((): ApiProblemError => {
    if (error && typeof error === "object") {
      const rec = error as Record<string, unknown>;
      return {
        status: typeof rec.status === "number" ? rec.status : fallbackStatus,
        errorCode: typeof rec.errorCode === "string" ? rec.errorCode : "unknown",
        title: typeof rec.title === "string" ? rec.title : "Request failed",
        detail: typeof rec.detail === "string" ? rec.detail : "Unexpected API response.",
        traceId: typeof rec.traceId === "string" ? rec.traceId : undefined,
      };
    }

    return {
      status: fallbackStatus,
      errorCode: "unknown",
      title: "Request failed",
      detail: "Unexpected API response.",
    };
  })();

  if (problem.errorCode === "step_up_required" && typeof window !== "undefined") {
    window.dispatchEvent(new CustomEvent(STEP_UP_REQUIRED_EVENT));
  }

  return problem;
}

export async function ensureCsrfToken(): Promise<string> {
  if (cachedCsrfToken) {
    return cachedCsrfToken;
  }

  const { data, error, response } = await rawClient.GET("/api/auth/csrf", {
    cache: "no-store",
  });

  if (error || !data) {
    throw extractProblemError(error, (response as Response).status);
  }

  cachedCsrfToken = data.requestToken;
  return data.requestToken;
}

function handleCsrfFailure(status: number): void {
  if (status === 403) {
    cachedCsrfToken = null;
  }
}

export async function fetchHealth(): Promise<HealthResponse> {
  const { data, error, response } = await rawClient.GET("/api/health", { cache: "no-store" });
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function fetchCurrentUser(): Promise<CurrentUserResponse | null> {
  const { data, error, response } = await rawClient.GET("/api/auth/me", { cache: "no-store" });
  if (response.status === 401) return null;
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function fetchWorkspaces(): Promise<WorkspacesResponse> {
  const { data, error, response } = await rawClient.GET("/api/workspaces", { cache: "no-store" });
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function fetchTenantEntities(tenantId: string): Promise<TenantEntitiesResponse> {
  const { data, error, response } = await rawClient.GET("/api/workspaces/{tenantId}/entities", {
    params: { path: { tenantId } },
    cache: "no-store",
  });
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function fetchEntityWorkspaceDetail(
  tenantId: string,
  entityId: string,
  requirePermission?: string,
): Promise<EntityWorkspaceDetailResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}",
    {
      params: {
        path: { tenantId, entityId },
        query: requirePermission ? { requirePermission } : undefined,
      },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function loginWithPassword(
  email: string,
  password: string,
  rememberMe: boolean,
): Promise<AuthSessionResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST("/api/auth/login", {
    headers: { "X-CSRF-Token": csrf },
    body: { email, password, rememberMe },
    cache: "no-store",
  });

  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }

  cachedCsrfToken = data.csrfToken;
  return data;
}

export async function completeMfaLogin(
  code: string,
  method: "totp" | "recovery" = "totp",
): Promise<AuthSessionResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST("/api/auth/mfa/challenge", {
    headers: { "X-CSRF-Token": csrf },
    body: method === "recovery" ? { recoveryCode: code } : { code },
    cache: "no-store",
  });

  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }

  cachedCsrfToken = data.csrfToken;
  return data;
}

export type StepUpProof =
  | { method: "password"; password: string }
  | { method: "totp"; code: string }
  | { method: "passkey"; credential: unknown };

export async function stepUp(proof: StepUpProof): Promise<StepUpResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST("/api/auth/step-up", {
    headers: { "X-CSRF-Token": csrf },
    body:
      proof.method === "password"
        ? { method: "password", password: proof.password }
        : proof.method === "totp"
          ? { method: "totp", code: proof.code }
          : { method: "passkey", credential: proof.credential },
    cache: "no-store",
  });

  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }

  return data;
}

export async function logoutSession(): Promise<void> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST("/api/auth/logout", {
    headers: { "X-CSRF-Token": csrf },
    cache: "no-store",
  });

  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }

  cachedCsrfToken = data.csrfToken;
}

export async function setupMfa(): Promise<MfaSetupResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST("/api/auth/mfa/setup", {
    headers: { "X-CSRF-Token": csrf },
    cache: "no-store",
  });
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function verifyMfa(code: string): Promise<MfaVerifyResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST("/api/auth/mfa/verify", {
    headers: { "X-CSRF-Token": csrf },
    body: { code },
    cache: "no-store",
  });
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function fetchEntityAdminOverview(
  tenantId: string,
  entityId: string,
): Promise<AdminOverviewResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/admin/overview",
    {
      params: { path: { tenantId, entityId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export interface OperatorDirectoryQuery {
  subscription?: string;
  search?: string;
  status?: string;
  page?: number;
  pageSize?: number;
}

function operatorQuery(query: OperatorDirectoryQuery | undefined, includeStatus = false) {
  return {
    search: query?.search || undefined,
    status: includeStatus ? query?.status || undefined : undefined,
    subscription: includeStatus ? query?.subscription || undefined : undefined,
    page: query?.page ?? 1,
    pageSize: query?.pageSize ?? 25,
  };
}

export async function fetchOperatorPartners(query?: OperatorDirectoryQuery): Promise<OperatorPartnerListResponse> {
  const { data, error, response } = await rawClient.GET("/api/operator/partners", {
    params: { query: operatorQuery(query, true) },
    cache: "no-store",
  });
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function fetchOperatorPartner(tenantId: string): Promise<OperatorPartnerDetailResponse> {
  const { data, error, response } = await rawClient.GET("/api/operator/partners/{tenantId}", {
    params: { path: { tenantId } },
    cache: "no-store",
  });
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function fetchOperatorUsers(query?: OperatorDirectoryQuery): Promise<OperatorUserListResponse> {
  const { data, error, response } = await rawClient.GET("/api/operator/users", {
    params: { query: operatorQuery(query) },
    cache: "no-store",
  });
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function fetchOperatorUser(userId: string): Promise<OperatorUserDetailResponse> {
  const { data, error, response } = await rawClient.GET("/api/operator/users/{userId}", {
    params: { path: { userId } },
    cache: "no-store",
  });
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function fetchOperatorActivity(query?: OperatorDirectoryQuery): Promise<OperatorActivityResponse> {
  const { data, error, response } = await rawClient.GET("/api/operator/activity", {
    params: { query: operatorQuery(query) },
    cache: "no-store",
  });
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function createOperatorPartner(request: CreateOperatorPartnerRequest): Promise<CreateOperatorPartnerResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST("/api/operator/partners", {
    headers: { "X-CSRF-Token": csrf },
    body: request,
    cache: "no-store",
  });
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function transitionOperatorPartner(
  tenantId: string,
  action: "suspend" | "resume",
  reason: string,
): Promise<OperatorLifecycleResponse> {
  const csrf = await ensureCsrfToken();
  const path = action === "suspend"
    ? "/api/operator/partners/{tenantId}/suspend"
    : "/api/operator/partners/{tenantId}/resume";
  const { data, error, response } = await rawClient.POST(path, {
    params: { path: { tenantId } },
    headers: { "X-CSRF-Token": csrf },
    body: { reason },
    cache: "no-store",
  });
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function operatorUserAction(
  userId: string,
  action: "deactivate" | "reactivate",
  reason: string,
): Promise<OperatorUserActionResponse> {
  const csrf = await ensureCsrfToken();
  const path = action === "deactivate"
    ? "/api/operator/users/{userId}/deactivate"
    : "/api/operator/users/{userId}/reactivate";
  const { data, error, response } = await rawClient.POST(path, {
    params: { path: { userId } },
    headers: { "X-CSRF-Token": csrf },
    body: { reason },
    cache: "no-store",
  });
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function revokeOperatorUserSessions(
  userId: string,
  reason: string,
): Promise<OperatorRevokeSessionsResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST("/api/operator/users/{userId}/revoke-sessions", {
    params: { path: { userId } },
    headers: { "X-CSRF-Token": csrf },
    body: { reason },
    cache: "no-store",
  });
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function issueOperatorUserSetupLink(
  userId: string,
  reason: string,
): Promise<OperatorUserSetupLinkResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST("/api/operator/users/{userId}/setup-link", {
    params: { path: { userId } },
    headers: { "X-CSRF-Token": csrf },
    body: { reason },
    cache: "no-store",
  });
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function updateOperatorPartnerProfile(
  tenantId: string,
  request: UpdateOperatorProfileRequest,
): Promise<void> {
  const csrf = await ensureCsrfToken();
  const { error, response } = await rawClient.PUT("/api/operator/partners/{tenantId}/profile", {
    params: { path: { tenantId } },
    headers: { "X-CSRF-Token": csrf },
    body: request,
    cache: "no-store",
  });
  if (error) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
}

export async function fetchOperatorOperators(): Promise<OperatorRosterResponse> {
  const { data, error, response } = await rawClient.GET("/api/operator/operators", { cache: "no-store" });
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function createOperator(
  email: string,
  displayName: string,
  role: string,
  reason: string,
): Promise<CreateOperatorResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST("/api/operator/operators", {
    headers: { "X-CSRF-Token": csrf },
    body: { email, displayName, role, reason },
    cache: "no-store",
  });
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function changeOperatorRole(
  userId: string,
  role: string,
  expectedVersion: number,
  reason: string,
): Promise<OperatorActionDoneResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST("/api/operator/operators/{userId}/role", {
    params: { path: { userId } },
    headers: { "X-CSRF-Token": csrf },
    body: { role, expectedVersion, reason },
    cache: "no-store",
  });
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function setOperatorState(
  userId: string,
  action: "disable" | "enable",
  expectedVersion: number,
  reason: string,
): Promise<OperatorActionDoneResponse> {
  const csrf = await ensureCsrfToken();
  const headers = { "X-CSRF-Token": csrf };
  const body = { expectedVersion, reason };
  const result = action === "disable"
    ? await rawClient.POST("/api/operator/operators/{userId}/disable", {
        params: { path: { userId } },
        headers,
        body,
        cache: "no-store",
      })
    : await rawClient.POST("/api/operator/operators/{userId}/enable", {
        params: { path: { userId } },
        headers,
        body,
        cache: "no-store",
      });
  const { data, error, response } = result;
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function issueOperatorSetupLink(
  userId: string,
  reason: string,
): Promise<OperatorSetupLinkResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST("/api/operator/operators/{userId}/setup-link", {
    params: { path: { userId } },
    headers: { "X-CSRF-Token": csrf },
    body: { reason },
    cache: "no-store",
  });
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function requestSuperAdmin(
  userId: string,
  reason: string,
): Promise<CreateSuperAdminRequestResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST("/api/operator/operators/{userId}/super-admin-requests", {
    params: { path: { userId } },
    headers: { "X-CSRF-Token": csrf },
    body: { reason },
    cache: "no-store",
  });
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function decideSuperAdminRequest(
  requestId: string,
  decision: "approve" | "reject" | "cancel",
  reason: string,
): Promise<OperatorActionDoneResponse> {
  const csrf = await ensureCsrfToken();
  const headers = { "X-CSRF-Token": csrf };
  const body = { reason };
  const result = decision === "approve"
    ? await rawClient.POST("/api/operator/super-admin-requests/{requestId}/approve", {
        params: { path: { requestId } },
        headers,
        body,
        cache: "no-store",
      })
    : decision === "reject"
      ? await rawClient.POST("/api/operator/super-admin-requests/{requestId}/reject", {
          params: { path: { requestId } },
          headers,
          body,
          cache: "no-store",
        })
      : await rawClient.POST("/api/operator/super-admin-requests/{requestId}/cancel", {
          params: { path: { requestId } },
          headers,
          body,
          cache: "no-store",
        });
  const { data, error, response } = result;
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function addOperatorEntityAdmin(
  tenantId: string,
  entityId: string,
  email: string,
  displayName: string,
  reason: string,
): Promise<AddOperatorEntityAdminResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST("/api/operator/partners/{tenantId}/entities/{entityId}/admins", {
    params: { path: { tenantId, entityId } },
    headers: { "X-CSRF-Token": csrf },
    body: { email, displayName, reason },
    cache: "no-store",
  });
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function recordOperatorSubscription(
  tenantId: string,
  request: RecordOperatorSubscriptionRequest,
): Promise<RecordOperatorSubscriptionResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST("/api/operator/partners/{tenantId}/subscription", {
    params: { path: { tenantId } },
    headers: { "X-CSRF-Token": csrf },
    body: request,
    cache: "no-store",
  });
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function submitAccountSetup(token: string, newPassword: string): Promise<void> {
  const csrf = await ensureCsrfToken();
  const { error, response } = await rawClient.POST("/api/auth/account-setup", {
    headers: { "X-CSRF-Token": csrf },
    body: { token, newPassword },
    cache: "no-store",
  });
  if (error) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
}

export async function fetchDevConsoleWorkspaces(): Promise<DevConsoleWorkspacesResponse> {
  const { data, error, response } = await rawClient.GET("/api/dev-admin/workspaces", {
    cache: "no-store",
  });
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function updateDevWorkspaceSubscription(
  tenantId: string,
  active: boolean,
): Promise<DevSubscriptionResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/dev-admin/workspaces/{tenantId}/subscription",
    {
      params: { path: { tenantId } },
      headers: { "X-CSRF-Token": csrf },
      body: { active },
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function createDevConsoleUser(
  tenantId: string,
  entityId: string,
  payload: CreateDevUserRequest,
): Promise<CreateDevUserResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/dev-admin/workspaces/{tenantId}/entities/{entityId}/users",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function createEntityInvitation(
  tenantId: string,
  entityId: string,
  payload: CreateInvitationRequest,
): Promise<CreateInvitationResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/admin/invitations",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function revokeEntityInvitation(
  tenantId: string,
  entityId: string,
  invitationId: string,
): Promise<void> {
  const csrf = await ensureCsrfToken();
  const { error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/admin/invitations/{invitationId}/revoke",
    {
      params: { path: { tenantId, entityId, invitationId } },
      headers: { "X-CSRF-Token": csrf },
      cache: "no-store",
    },
  );
  if (error) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
}

export async function acceptInvitation(token: string): Promise<AcceptInvitationResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST("/api/invitations/accept", {
    headers: { "X-CSRF-Token": csrf },
    body: { token },
    cache: "no-store",
  });
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function grantEntityPermission(
  tenantId: string,
  entityId: string,
  targetUserId: string,
  permissionCode: string,
): Promise<void> {
  const csrf = await ensureCsrfToken();
  const { error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/admin/grants",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: { targetUserId, permissionCode },
      cache: "no-store",
    },
  );
  if (error) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
}

export async function updateMemberStatus(
  tenantId: string,
  entityId: string,
  targetUserId: string,
  action: "suspend" | "revoke",
): Promise<void> {
  const csrf = await ensureCsrfToken();
  const path =
    action === "revoke"
      ? "/api/workspaces/{tenantId}/entities/{entityId}/admin/members/{targetUserId}/revoke"
      : "/api/workspaces/{tenantId}/entities/{entityId}/admin/members/{targetUserId}/suspend";
  const { error, response } = await rawClient.POST(path, {
    params: { path: { tenantId, entityId, targetUserId } },
    headers: { "X-CSRF-Token": csrf },
    cache: "no-store",
  });
  if (error) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
}

export async function fetchApprovalCases(
  tenantId: string,
  entityId: string,
): Promise<ApprovalCasesResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/approvals/cases",
    {
      params: { path: { tenantId, entityId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function createApprovalCase(
  tenantId: string,
  entityId: string,
  payload: CreateApprovalCaseRequest,
  idempotencyKey: string,
): Promise<ApprovalCaseDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/approvals/cases",
    {
      params: { path: { tenantId, entityId } },
      headers: {
        "X-CSRF-Token": csrf,
        "Idempotency-Key": idempotencyKey,
      },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function decideApprovalCase(
  tenantId: string,
  entityId: string,
  caseId: string,
  payload: DecideApprovalCaseRequest,
): Promise<ApprovalCaseDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/approvals/cases/{caseId}/decide",
    {
      params: { path: { tenantId, entityId, caseId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function dispatchEntityOutbox(
  tenantId: string,
  entityId: string,
): Promise<OutboxDispatchResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/admin/outbox/dispatch",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function fetchPartners(
  tenantId: string,
  entityId: string,
  filters?: {
    q?: string;
    role?: string;
    status?: string;
    eligibleOnly?: boolean;
    page?: number;
    pageSize?: number;
  },
): Promise<PagedPartnersResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/partners",
    {
      params: {
        path: { tenantId, entityId },
        query: {
          q: filters?.q || undefined,
          role: filters?.role || undefined,
          status: filters?.status || undefined,
          eligibleOnly: filters?.eligibleOnly || undefined,
          page: filters?.page ?? 1,
          pageSize: filters?.pageSize ?? 50,
        },
      },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function fetchPartnerDetail(
  tenantId: string,
  entityId: string,
  partnerId: string,
): Promise<PartnerDetailDto> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/partners/{partnerId}",
    {
      params: { path: { tenantId, entityId, partnerId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function createPartner(
  tenantId: string,
  entityId: string,
  payload: CreatePartnerRequest,
): Promise<PartnerDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/partners",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function updatePartner(
  tenantId: string,
  entityId: string,
  partnerId: string,
  payload: UpdatePartnerRequest,
): Promise<PartnerDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.PUT(
    "/api/workspaces/{tenantId}/entities/{entityId}/partners/{partnerId}",
    {
      params: { path: { tenantId, entityId, partnerId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function createPartnerContact(
  tenantId: string,
  entityId: string,
  partnerId: string,
  payload: CreatePartnerContactRequest,
): Promise<PartnerDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/partners/{partnerId}/contacts",
    {
      params: { path: { tenantId, entityId, partnerId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function upsertPartnerEntityProfile(
  tenantId: string,
  entityId: string,
  partnerId: string,
  payload: UpsertPartnerEntityProfileRequest,
): Promise<PartnerDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.PUT(
    "/api/workspaces/{tenantId}/entities/{entityId}/partners/{partnerId}/entity-profile",
    {
      params: { path: { tenantId, entityId, partnerId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function fetchUnitsOfMeasure(
  tenantId: string,
  entityId: string,
): Promise<UomListResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/catalog/uoms",
    {
      params: { path: { tenantId, entityId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function createUnitOfMeasure(
  tenantId: string,
  entityId: string,
  payload: CreateUomRequest,
): Promise<UnitOfMeasureDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/catalog/uoms",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function fetchCatalogItems(
  tenantId: string,
  entityId: string,
  filters?: {
    q?: string;
    itemKind?: string;
    status?: string;
    eligibleOnly?: boolean;
    page?: number;
    pageSize?: number;
  },
): Promise<PagedItemsResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/catalog/items",
    {
      params: {
        path: { tenantId, entityId },
        query: {
          q: filters?.q || undefined,
          itemKind: filters?.itemKind || undefined,
          status: filters?.status || undefined,
          eligibleOnly: filters?.eligibleOnly || undefined,
          page: filters?.page ?? 1,
          pageSize: filters?.pageSize ?? 50,
        },
      },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function fetchCatalogItemDetail(
  tenantId: string,
  entityId: string,
  itemId: string,
): Promise<ItemDetailDto> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/catalog/items/{itemId}",
    {
      params: { path: { tenantId, entityId, itemId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function createCatalogItem(
  tenantId: string,
  entityId: string,
  payload: CreateItemRequest,
): Promise<ItemDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/catalog/items",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function updateCatalogItem(
  tenantId: string,
  entityId: string,
  itemId: string,
  payload: UpdateItemRequest,
): Promise<ItemDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.PUT(
    "/api/workspaces/{tenantId}/entities/{entityId}/catalog/items/{itemId}",
    {
      params: { path: { tenantId, entityId, itemId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function upsertItemUomConversion(
  tenantId: string,
  entityId: string,
  itemId: string,
  payload: UpsertItemUomRequest,
): Promise<ItemDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/catalog/items/{itemId}/conversions",
    {
      params: { path: { tenantId, entityId, itemId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function upsertItemEntityPolicy(
  tenantId: string,
  entityId: string,
  itemId: string,
  payload: UpsertItemEntityPolicyRequest,
): Promise<ItemDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.PUT(
    "/api/workspaces/{tenantId}/entities/{entityId}/catalog/items/{itemId}/entity-policy",
    {
      params: { path: { tenantId, entityId, itemId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function previewItemUomConversion(
  tenantId: string,
  entityId: string,
  itemId: string,
  payload: ConvertQuantityPreviewRequest,
): Promise<ConvertQuantityPreviewResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/catalog/items/{itemId}/convert-preview",
    {
      params: { path: { tenantId, entityId, itemId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function fetchGlAccounts(
  tenantId: string,
  entityId: string,
): Promise<GlAccountListResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/accounts",
    {
      params: { path: { tenantId, entityId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function createGlAccount(
  tenantId: string,
  entityId: string,
  payload: CreateGlAccountRequest,
): Promise<GlAccountDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/accounts",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function updateGlAccount(
  tenantId: string,
  entityId: string,
  accountId: string,
  payload: UpdateGlAccountRequest,
): Promise<GlAccountDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.PUT(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/accounts/{accountId}",
    {
      params: { path: { tenantId, entityId, accountId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function fetchFinancialPeriods(
  tenantId: string,
  entityId: string,
): Promise<FinancialPeriodListResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/periods",
    {
      params: { path: { tenantId, entityId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function createFinancialPeriod(
  tenantId: string,
  entityId: string,
  payload: CreateFinancialPeriodRequest,
): Promise<FinancialPeriodDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/periods",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function fetchFiscalYears(tenantId: string, entityId: string): Promise<FiscalYearListResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/fiscal-years",
    { params: { path: { tenantId, entityId } }, cache: "no-store" },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function createFiscalYear(tenantId: string, entityId: string, fiscalYear: number): Promise<FiscalYearDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/fiscal-years",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: { fiscalYear },
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function closeFiscalYear(
  tenantId: string,
  entityId: string,
  fiscalYear: number,
  note: string | null,
): Promise<FiscalYearDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/fiscal-years/{fiscalYear}/close",
    {
      params: { path: { tenantId, entityId, fiscalYear } },
      headers: { "X-CSRF-Token": csrf },
      body: { note },
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function reopenFiscalYear(
  tenantId: string,
  entityId: string,
  fiscalYear: number,
  reason: string,
): Promise<ReopenRequestDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/fiscal-years/{fiscalYear}/reopen",
    {
      params: { path: { tenantId, entityId, fiscalYear } },
      headers: { "X-CSRF-Token": csrf },
      body: { reason },
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function closeFinancialPeriod(
  tenantId: string,
  entityId: string,
  periodId: string,
  payload: CloseFinancialPeriodRequest,
): Promise<FinancialPeriodDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/periods/{periodId}/close",
    {
      params: { path: { tenantId, entityId, periodId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function fetchAccountMappings(
  tenantId: string,
  entityId: string,
): Promise<AccountMappingListResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/account-mappings",
    {
      params: { path: { tenantId, entityId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function upsertAccountMapping(
  tenantId: string,
  entityId: string,
  payload: UpsertAccountMappingRequest,
): Promise<AccountMappingDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.PUT(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/account-mappings",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function fetchTaxCodes(
  tenantId: string,
  entityId: string,
): Promise<TaxCodeListResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/tax-codes",
    {
      params: { path: { tenantId, entityId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function createTaxCode(
  tenantId: string,
  entityId: string,
  payload: CreateTaxCodeRequest,
): Promise<TaxCodeDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/tax-codes",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function decideTaxCode(
  tenantId: string,
  entityId: string,
  taxCodeId: string,
  payload: components["schemas"]["DecideTaxCodeRequest"],
): Promise<TaxCodeDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/tax-codes/{taxCodeId}/decision",
    {
      params: { path: { tenantId, entityId, taxCodeId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export type TaxPeriodDto = components["schemas"]["TaxPeriodDto"];

export function taxPeriodApi(tenantId: string, entityId: string) {
  const scope = { tenantId, entityId };
  const collection = "/api/workspaces/{tenantId}/entities/{entityId}/finance/tax-periods";
  async function writeOptions() {
    return { headers: { "X-CSRF-Token": await ensureCsrfToken() }, cache: "no-store" as const };
  }
  function unwrap<T>(result: { data?: T; error?: unknown; response: Response }): T {
    if (!result.data) {
      handleCsrfFailure(result.response.status);
      throw extractProblemError(result.error, result.response.status);
    }
    return result.data;
  }
  return {
    async list(signal: AbortSignal) {
      return unwrap(await rawClient.GET(collection, { params: { path: scope }, cache: "no-store", signal }));
    },
    async prepare(body: components["schemas"]["PrepareTaxPeriodRequest"]) {
      return unwrap(await rawClient.POST(collection, { params: { path: scope }, body, ...await writeOptions() }));
    },
    async request(taxPeriodId: string, body: components["schemas"]["RequestTaxPeriodStatus"]) {
      return unwrap(await rawClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/finance/tax-periods/{taxPeriodId}/request",
        { params: { path: { ...scope, taxPeriodId } }, body, ...await writeOptions() }));
    },
    async decide(taxPeriodId: string, body: components["schemas"]["DecideTaxPeriodRequest"]) {
      return unwrap(await rawClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/finance/tax-periods/{taxPeriodId}/decision",
        { params: { path: { ...scope, taxPeriodId } }, body, ...await writeOptions() }));
    },
  };
}

export type TaxRegisterPage = components["schemas"]["TaxRegisterPage"];
export type TaxRegisterFilter = { periodId?: string; from?: string; to?: string; evidenceStatus?: string };

export async function listTaxRegister(tenantId: string, entityId: string, register: string, filters: TaxRegisterFilter,
  page: number, signal: AbortSignal): Promise<TaxRegisterPage> {
  const result = await rawClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/finance/tax-registers/{register}", {
    params: { path: { tenantId, entityId, register }, query: {
      PeriodId: filters.periodId, From: filters.from, To: filters.to, EvidenceStatus: filters.evidenceStatus, page,
    } }, signal, cache: "no-store",
  });
  if (!result.data) throw extractProblemError(result.error, result.response.status);
  return result.data;
}

export function taxRegisterCsvUrl(tenantId: string, entityId: string, register: string, filters: TaxRegisterFilter): string {
  const query = new URLSearchParams();
  for (const [key, value] of Object.entries(filters)) if (value) query.set(key, value);
  return `/api/workspaces/${encodeURIComponent(tenantId)}/entities/${encodeURIComponent(entityId)}/finance/tax-registers/${encodeURIComponent(register)}/export.csv?${query}`;
}

export async function evaluateTaxPreview(
  tenantId: string,
  entityId: string,
  payload: EvaluateTaxPreviewRequest,
): Promise<EvaluateTaxPreviewResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/tax-codes/evaluate-preview",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function fetchJournals(
  tenantId: string,
  entityId: string,
  filters?: {
    bookId?: string;
    periodId?: string;
    entryKind?: string;
    q?: string;
    page?: number;
    pageSize?: number;
  },
): Promise<PagedJournalsResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/journals",
    {
      params: {
        path: { tenantId, entityId },
        query: {
          bookId: filters?.bookId,
          periodId: filters?.periodId || undefined,
          entryKind: filters?.entryKind || undefined,
          q: filters?.q || undefined,
          page: filters?.page ?? 1,
          pageSize: filters?.pageSize ?? 25,
        },
      },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function fetchJournalDetail(
  tenantId: string,
  entityId: string,
  journalId: string,
): Promise<JournalDetailDto> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/journals/{journalId}",
    {
      params: { path: { tenantId, entityId, journalId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function submitJournalRequest(
  tenantId: string,
  entityId: string,
  payload: SubmitJournalRequestRequest,
): Promise<JournalRequestDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/journal-requests",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function submitJournalReversalRequest(
  tenantId: string,
  entityId: string,
  journalId: string,
  payload: SubmitJournalReversalRequest,
): Promise<JournalRequestDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/journals/{journalId}/reversal-requests",
    {
      params: { path: { tenantId, entityId, journalId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function listJournalRequests(
  tenantId: string,
  entityId: string,
  filters?: {
    bookId?: string;
    status?: string;
    page?: number;
    pageSize?: number;
  },
): Promise<PagedJournalRequestsResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/journal-requests",
    {
      params: {
        path: { tenantId, entityId },
        query: {
          bookId: filters?.bookId,
          status: filters?.status || undefined,
          page: filters?.page ?? 1,
          pageSize: filters?.pageSize ?? 25,
        },
      },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function getJournalRequest(
  tenantId: string,
  entityId: string,
  journalRequestId: string,
): Promise<JournalRequestDetailDto> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/journal-requests/{journalRequestId}",
    {
      params: { path: { tenantId, entityId, journalRequestId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function decideJournalRequest(
  tenantId: string,
  entityId: string,
  journalRequestId: string,
  payload: DecideJournalRequestRequest,
): Promise<JournalRequestDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/journal-requests/{journalRequestId}/decision",
    {
      params: { path: { tenantId, entityId, journalRequestId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function cancelJournalRequest(
  tenantId: string,
  entityId: string,
  journalRequestId: string,
): Promise<JournalRequestDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/journal-requests/{journalRequestId}/cancel",
    {
      params: { path: { tenantId, entityId, journalRequestId } },
      headers: { "X-CSRF-Token": csrf },
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function fetchProcurementReferenceData(
  tenantId: string,
  entityId: string,
): Promise<ProcurementReferenceDataResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/procurement/reference-data",
    {
      params: { path: { tenantId, entityId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function fetchPurchaseOrders(
  tenantId: string,
  entityId: string,
  filters?: { status?: string; search?: string },
): Promise<PurchaseOrderListResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/procurement/purchase-orders",
    {
      params: {
        path: { tenantId, entityId },
        query: {
          status: filters?.status || undefined,
          search: filters?.search || undefined,
        },
      },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function fetchPurchaseOrderDetail(
  tenantId: string,
  entityId: string,
  poId: string,
): Promise<PurchaseOrderDetailDto> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/procurement/purchase-orders/{poId}",
    {
      params: { path: { tenantId, entityId, poId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function createPurchaseOrder(
  tenantId: string,
  entityId: string,
  payload: CreatePurchaseOrderRequest,
): Promise<PurchaseOrderDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/procurement/purchase-orders",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function updatePurchaseOrderDraftRevision(
  tenantId: string,
  entityId: string,
  poId: string,
  revisionId: string,
  payload: UpdatePurchaseOrderRevisionRequest,
): Promise<PurchaseOrderDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.PUT(
    "/api/workspaces/{tenantId}/entities/{entityId}/procurement/purchase-orders/{poId}/revisions/{revisionId}",
    {
      params: { path: { tenantId, entityId, poId, revisionId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function createPurchaseOrderAmendment(
  tenantId: string,
  entityId: string,
  poId: string,
  payload: CreatePoAmendmentRequest,
): Promise<PurchaseOrderDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/procurement/purchase-orders/{poId}/revisions",
    {
      params: { path: { tenantId, entityId, poId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function submitPurchaseOrderRevision(
  tenantId: string,
  entityId: string,
  poId: string,
  revisionId: string,
  payload?: SubmitPoRevisionRequest,
): Promise<PurchaseOrderDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/procurement/purchase-orders/{poId}/revisions/{revisionId}/submit",
    {
      params: { path: { tenantId, entityId, poId, revisionId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload ?? { poNumberOverride: null },
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function decidePurchaseOrderRevision(
  tenantId: string,
  entityId: string,
  poId: string,
  revisionId: string,
  payload: DecidePoRevisionRequest,
): Promise<PurchaseOrderDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/procurement/purchase-orders/{poId}/revisions/{revisionId}/decide",
    {
      params: { path: { tenantId, entityId, poId, revisionId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function cancelPurchaseOrder(
  tenantId: string,
  entityId: string,
  poId: string,
  payload: CloseOrCancelPoRequest,
): Promise<PurchaseOrderDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/procurement/purchase-orders/{poId}/cancel",
    {
      params: { path: { tenantId, entityId, poId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function shortClosePurchaseOrder(
  tenantId: string,
  entityId: string,
  poId: string,
  payload: CloseOrCancelPoRequest,
): Promise<PurchaseOrderDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/procurement/purchase-orders/{poId}/short-close",
    {
      params: { path: { tenantId, entityId, poId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function fetchEligibleReceivingPos(
  tenantId: string,
  entityId: string,
): Promise<EligibleReceivingPosResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/receiving/eligible-pos",
    {
      params: { path: { tenantId, entityId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function fetchGoodsReceipts(
  tenantId: string,
  entityId: string,
  filters?: { status?: string; purchaseOrderId?: string; search?: string },
): Promise<GoodsReceiptListResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/receiving/receipts",
    {
      params: {
        path: { tenantId, entityId },
        query: {
          status: filters?.status || undefined,
          purchaseOrderId: filters?.purchaseOrderId || undefined,
          search: filters?.search || undefined,
        },
      },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function fetchGoodsReceiptDetail(
  tenantId: string,
  entityId: string,
  receiptId: string,
): Promise<GoodsReceiptDetailDto> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/receiving/receipts/{receiptId}",
    {
      params: { path: { tenantId, entityId, receiptId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function recordGoodsReceiptArrival(
  tenantId: string,
  entityId: string,
  payload: RecordGoodsReceiptRequest,
): Promise<GoodsReceiptDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/receiving/receipts",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function recordGoodsReceiptDockCheck(
  tenantId: string,
  entityId: string,
  receiptId: string,
  lineId: string,
  payload: RecordDockCheckRequest,
): Promise<GoodsReceiptDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/receiving/receipts/{receiptId}/lines/{lineId}/dock-checks",
    {
      params: { path: { tenantId, entityId, receiptId, lineId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function previewReceiptAcceptance(
  tenantId: string,
  entityId: string,
  receiptId: string,
  payload: PreviewReceiptAcceptanceRequest,
): Promise<AcceptancePreviewDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/receiving/receipts/{receiptId}/accept-preview",
    {
      params: { path: { tenantId, entityId, receiptId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function acceptGoodsReceiptValued(
  tenantId: string,
  entityId: string,
  receiptId: string,
  payload: AcceptReceiptRequest,
): Promise<ValuedAcceptanceDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/receiving/receipts/{receiptId}/accept",
    {
      params: { path: { tenantId, entityId, receiptId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function fetchValuedAcceptances(
  tenantId: string,
  entityId: string,
  receiptId?: string,
): Promise<ValuedAcceptanceListResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/receiving/acceptances",
    {
      params: {
        path: { tenantId, entityId },
        query: { receiptId: receiptId || undefined },
      },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function fetchInventoryOverview(
  tenantId: string,
  entityId: string,
  filters?: { search?: string; stockStatus?: string },
): Promise<InventoryOverviewResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/inventory/overview",
    {
      params: {
        path: { tenantId, entityId },
        query: {
          search: filters?.search || undefined,
          stockStatus: filters?.stockStatus || undefined,
        },
      },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function fetchItemValuationLedger(
  tenantId: string,
  entityId: string,
  itemId: string,
): Promise<ItemValuationLedgerResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/inventory/items/{itemId}/ledger",
    {
      params: { path: { tenantId, entityId, itemId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function listInventoryWarehouses(
  tenantId: string,
  entityId: string,
): Promise<WarehouseListResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/inventory/warehouses",
    {
      params: { path: { tenantId, entityId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function createWarehouse(
  tenantId: string,
  entityId: string,
  payload: CreateWarehouseRequest,
): Promise<WarehouseDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/inventory/warehouses",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function createWarehouseLocation(
  tenantId: string,
  entityId: string,
  warehouseId: string,
  payload: CreateWarehouseLocationRequest,
): Promise<WarehouseLocationDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/inventory/warehouses/{warehouseId}/locations",
    {
      params: { path: { tenantId, entityId, warehouseId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function getItemStockDetail(
  tenantId: string,
  entityId: string,
  itemId: string,
): Promise<ItemStockDetailResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/inventory/items/{itemId}/detail",
    {
      params: { path: { tenantId, entityId, itemId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function transferInventoryLocation(
  tenantId: string,
  entityId: string,
  payload: TransferStockLocationRequest,
): Promise<InventoryMovementResultDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/inventory/transfers",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function recordInspectionDisposition(
  tenantId: string,
  entityId: string,
  inspectionId: string,
  payload: RecordInspectionDispositionRequest,
): Promise<InspectionDispositionOutcomeDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/inventory/inspections/{inspectionId}/dispositions",
    {
      params: { path: { tenantId, entityId, inspectionId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function transitionInventoryStockStatus(
  tenantId: string,
  entityId: string,
  payload: StockStatusTransitionRequest,
): Promise<InventoryMovementResultDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/inventory/status-transitions",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function createStockReservation(
  tenantId: string,
  entityId: string,
  payload: CreateStockReservationRequest,
): Promise<StockReservationOutcomeDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/inventory/reservations",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function releaseStockReservation(
  tenantId: string,
  entityId: string,
  reservationId: string,
  payload: ReleaseStockReservationRequest,
): Promise<StockReservationOutcomeDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/inventory/reservations/{reservationId}/release",
    {
      params: { path: { tenantId, entityId, reservationId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function postInventoryIssue(
  tenantId: string,
  entityId: string,
  payload: CreateOperationalIssueRequest,
): Promise<OperationalIssueOutcomeDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/inventory/issues",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function fetchPayablesOverview(
  tenantId: string,
  entityId: string,
): Promise<PayablesOverviewResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/payables/overview",
    {
      params: { path: { tenantId, entityId } },
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    throw extractProblemError(error, status);
  }
  return data;
}

export async function fetchSupplierBillDetail(
  tenantId: string,
  entityId: string,
  billId: string,
): Promise<SupplierBillDetailResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/payables/bills/{billId}",
    {
      params: { path: { tenantId, entityId, billId } },
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    throw extractProblemError(error, status);
  }
  return data;
}

export async function previewSupplierBill(
  tenantId: string,
  entityId: string,
  payload: PreviewSupplierBillRequest,
): Promise<SupplierBillPreviewResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/payables/bills/preview",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function createSupplierBill(
  tenantId: string,
  entityId: string,
  payload: CreateSupplierBillRequest,
): Promise<SupplierBillDetailResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/payables/bills",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function updateSupplierBill(
  tenantId: string,
  entityId: string,
  billId: string,
  payload: UpdateSupplierBillRequest,
): Promise<SupplierBillDetailResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.PUT(
    "/api/workspaces/{tenantId}/entities/{entityId}/payables/bills/{billId}",
    {
      params: { path: { tenantId, entityId, billId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function submitSupplierBill(
  tenantId: string,
  entityId: string,
  billId: string,
): Promise<SupplierBillDetailResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/payables/bills/{billId}/submit",
    {
      params: { path: { tenantId, entityId, billId } },
      headers: { "X-CSRF-Token": csrf },
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function decideSupplierBill(
  tenantId: string,
  entityId: string,
  billId: string,
  payload: DecideSupplierBillRequest,
): Promise<SupplierBillDetailResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/payables/bills/{billId}/decision",
    {
      params: { path: { tenantId, entityId, billId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function postSupplierBill(
  tenantId: string,
  entityId: string,
  billId: string,
  payload: PostSupplierBillRequest,
): Promise<SupplierBillDetailResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/payables/bills/{billId}/post",
    {
      params: { path: { tenantId, entityId, billId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function updateSupplierBillPaymentBlock(
  tenantId: string,
  entityId: string,
  billId: string,
  payload: UpdateBillPaymentBlockRequest,
): Promise<SupplierBillDetailResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/payables/bills/{billId}/payment-block",
    {
      params: { path: { tenantId, entityId, billId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function updateInvoiceMatchPolicy(
  tenantId: string,
  entityId: string,
  payload: UpdateInvoiceMatchPolicyRequest,
): Promise<InvoiceMatchPolicyDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.PUT(
    "/api/workspaces/{tenantId}/entities/{entityId}/payables/match-policy",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function fetchReturnsOverview(
  tenantId: string,
  entityId: string,
): Promise<ReturnsOverviewResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/returns/overview",
    {
      params: { path: { tenantId, entityId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function fetchSupplierReturnDetail(
  tenantId: string,
  entityId: string,
  returnId: string,
): Promise<SupplierReturnDetailResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/returns/{returnId}",
    {
      params: { path: { tenantId, entityId, returnId } },
      cache: "no-store",
    },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function previewSupplierReturn(
  tenantId: string,
  entityId: string,
  payload: PreviewSupplierReturnRequest,
): Promise<SupplierReturnPreviewResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/returns/preview",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function createSupplierReturnDraft(
  tenantId: string,
  entityId: string,
  payload: CreateSupplierReturnRequest,
): Promise<SupplierReturnDetailResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/returns",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function updateSupplierReturnDraft(
  tenantId: string,
  entityId: string,
  returnId: string,
  payload: UpdateSupplierReturnRequest,
): Promise<SupplierReturnDetailResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.PUT(
    "/api/workspaces/{tenantId}/entities/{entityId}/returns/{returnId}",
    {
      params: { path: { tenantId, entityId, returnId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function submitSupplierReturn(
  tenantId: string,
  entityId: string,
  returnId: string,
): Promise<SupplierReturnDetailResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/returns/{returnId}/submit",
    {
      params: { path: { tenantId, entityId, returnId } },
      headers: { "X-CSRF-Token": csrf },
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function decideSupplierReturn(
  tenantId: string,
  entityId: string,
  returnId: string,
  payload: DecideSupplierReturnRequest,
): Promise<SupplierReturnDetailResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/returns/{returnId}/decision",
    {
      params: { path: { tenantId, entityId, returnId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function executeSupplierReturn(
  tenantId: string,
  entityId: string,
  returnId: string,
  payload: ExecuteSupplierReturnRequest,
): Promise<SupplierReturnDetailResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/returns/{returnId}/execute",
    {
      params: { path: { tenantId, entityId, returnId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function receiveLinkedReplacement(
  tenantId: string,
  entityId: string,
  authorizationId: string,
  payload: ReceiveReplacementRequest,
): Promise<GoodsReceiptDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/returns/replacements/{authorizationId}/receive",
    {
      params: { path: { tenantId, entityId, authorizationId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function fetchPaymentsOverview(
  tenantId: string,
  entityId: string,
  pages?: { statementPage: number; linePage: number; matchPage: number },
): Promise<PaymentsOverviewResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/payments/overview",
    {
      params: { path: { tenantId, entityId }, query: pages },
      cache: "no-store",
    },
  );
  if (error || !data) {
    throw extractProblemError(error, (response as Response).status);
  }
  return data;
}

export type EligibleBankPaymentDto = components["schemas"]["EligibleBankPaymentDto"];
export type EligibleBankPaymentSearch = { amount?: string; paymentDate?: string; reference?: string; page?: number };

export async function fetchEligibleBankPayments(tenantId: string, entityId: string, lineId: string, query: EligibleBankPaymentSearch) {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/payments/bank-statement-lines/{lineId}/eligible-payments",
    { params: { path: { tenantId, entityId, lineId }, query }, cache: "no-store" },
  );
  if (error || !data) throw extractProblemError(error, response.status);
  return data;
}

export async function fetchSupplierPaymentDetail(
  tenantId: string,
  entityId: string,
  paymentId: string,
): Promise<SupplierPaymentDetailResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/payments/{paymentId}",
    {
      params: { path: { tenantId, entityId, paymentId } },
      cache: "no-store",
    },
  );
  if (error || !data) {
    throw extractProblemError(error, (response as Response).status);
  }
  return data;
}

const bankCsvProfilePath = "/api/workspaces/{tenantId}/entities/{entityId}/payments/bank-accounts/{bankAccountId}/csv-profile";

export async function fetchBankCsvProfile(tenantId: string, entityId: string, bankAccountId: string) {
  const { data, error, response } = await rawClient.GET(bankCsvProfilePath, {
    params: { path: { tenantId, entityId, bankAccountId } }, cache: "no-store",
  });
  if (!data || error) throw extractProblemError(error, response.status);
  return data.profile ?? null;
}

export async function saveBankCsvProfile(tenantId: string, entityId: string, bankAccountId: string, profile: BankCsvProfile | null) {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.PUT(bankCsvProfilePath, {
    params: { path: { tenantId, entityId, bankAccountId } },
    headers: { "X-CSRF-Token": csrf },
    body: { profile },
  });
  if (!data || error) {
    handleCsrfFailure(response.status);
    throw extractProblemError(error, response.status);
  }
  return data.profile ?? null;
}

const bankRulesPath = "/api/workspaces/{tenantId}/entities/{entityId}/payments/bank-accounts/{bankAccountId}/matching-rules";

export type BankEntryReview = components["schemas"]["BankEntryReviewDto"];
export type BankEntryProposal = components["schemas"]["BankEntryProposalDto"];
const bankEntriesPath = "/api/workspaces/{tenantId}/entities/{entityId}/payments/bank-statement-lines/{lineId}/entries";

export function bankEntriesApi(tenantId: string, entityId: string, lineId: string) {
  const path = { tenantId, entityId, lineId };
  return {
    async load() {
      const { data, error, response } = await rawClient.GET(bankEntriesPath, { params: { path }, cache: "no-store" });
      if (!data || error) throw extractProblemError(error, response.status);
      return data;
    },
    async propose(body: components["schemas"]["ProposeBankEntryRequest"]) {
      const { data, error, response } = await rawClient.POST(bankEntriesPath, {
        params: { path }, headers: { "X-CSRF-Token": await ensureCsrfToken() }, body,
      });
      if (!data || error) {
        handleCsrfFailure(response.status);
        throw extractProblemError(error, response.status);
      }
      return data;
    },
    async decide(proposalId: string, approve: boolean, reason: string) {
      const { data, error, response } = await rawClient.POST(`${bankEntriesPath}/{proposalId}/decision`, {
        params: { path: { ...path, proposalId } }, headers: { "X-CSRF-Token": await ensureCsrfToken() }, body: { approve, reason },
      });
      if (!data || error) {
        handleCsrfFailure(response.status);
        throw extractProblemError(error, response.status);
      }
      return data;
    },
  };
}

export async function reconcileBankStatement(tenantId: string, entityId: string, statementId: string, reason: string) {
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/payments/bank-statements/{statementId}/reconcile",
    { params: { path: { tenantId, entityId, statementId } }, headers: { "X-CSRF-Token": await ensureCsrfToken() }, body: { reason } },
  );
  if (!data || error) {
    handleCsrfFailure(response.status);
    throw extractProblemError(error, response.status);
  }
  return data;
}

export function bankMatchingRulesApi(tenantId: string, entityId: string, bankAccountId: string) {
  const path = { tenantId, entityId, bankAccountId };
  return {
    async load() {
      const { data, error, response } = await rawClient.GET(bankRulesPath, { params: { path }, cache: "no-store" });
      if (!data || error) throw extractProblemError(error, response.status);
      return data;
    },
    async propose(rules: BankMatchingRule[]) {
      const { data, error, response } = await rawClient.POST(bankRulesPath, {
        params: { path }, headers: { "X-CSRF-Token": await ensureCsrfToken() }, body: { rules },
      });
      if (!data || error) {
        handleCsrfFailure(response.status);
        throw extractProblemError(error, response.status);
      }
      return data;
    },
    async decide(ruleSetId: string, approve: boolean, reason: string) {
      const { data, error, response } = await rawClient.POST(`${bankRulesPath}/{ruleSetId}/decision`, {
        params: { path: { ...path, ruleSetId } }, headers: { "X-CSRF-Token": await ensureCsrfToken() }, body: { approve, reason },
      });
      if (!data || error) {
        handleCsrfFailure(response.status);
        throw extractProblemError(error, response.status);
      }
      return data;
    },
  };
}

export async function upsertBankAccount(
  tenantId: string,
  entityId: string,
  payload: UpsertBankAccountRequest,
): Promise<BankAccountDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/payments/bank-accounts",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function createSupplierPaymentProposal(
  tenantId: string,
  entityId: string,
  payload: CreateSupplierPaymentProposalRequest,
): Promise<SupplierPaymentDetailResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/payments",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function updateSupplierPaymentProposal(
  tenantId: string,
  entityId: string,
  paymentId: string,
  payload: UpdateSupplierPaymentProposalRequest,
): Promise<SupplierPaymentDetailResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.PUT(
    "/api/workspaces/{tenantId}/entities/{entityId}/payments/{paymentId}",
    {
      params: { path: { tenantId, entityId, paymentId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function simulateSupplierPaymentFile(
  tenantId: string,
  entityId: string,
  paymentId: string,
  payload: SimulatePaymentInstructionRequest = { formatCode: null },
): Promise<SupplierPaymentDetailResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/payments/{paymentId}/simulate-file",
    {
      params: { path: { tenantId, entityId, paymentId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function submitSupplierPaymentForRelease(
  tenantId: string,
  entityId: string,
  paymentId: string,
): Promise<SupplierPaymentDetailResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/payments/{paymentId}/submit",
    {
      params: { path: { tenantId, entityId, paymentId } },
      headers: { "X-CSRF-Token": csrf },
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function releaseSupplierPayment(
  tenantId: string,
  entityId: string,
  paymentId: string,
  payload: ReleaseSupplierPaymentRequest,
): Promise<SupplierPaymentDetailResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/payments/{paymentId}/release",
    {
      params: { path: { tenantId, entityId, paymentId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function rejectReleasedSupplierPayment(
  tenantId: string,
  entityId: string,
  paymentId: string,
  payload: RejectReleasedPaymentRequest,
): Promise<SupplierPaymentDetailResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/payments/{paymentId}/reject-released",
    {
      params: { path: { tenantId, entityId, paymentId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function importBankStatement(
  tenantId: string,
  entityId: string,
  payload: ImportBankStatementRequest,
): Promise<BankStatementDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/payments/bank-statements",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function reconcileBankStatementLine(
  tenantId: string,
  entityId: string,
  payload: ReconcileBankStatementLineRequest,
): Promise<BankPaymentMatchDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/payments/reconcile",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function reverseBankPaymentMatch(
  tenantId: string,
  entityId: string,
  matchId: string,
  payload: ReverseBankMatchRequest,
): Promise<BankPaymentMatchDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/payments/matches/{matchId}/reverse",
    {
      params: { path: { tenantId, entityId, matchId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

// ---------- S12 Customer Sales Orders & Commercial Commitments ----------

export type SalesCustomerOptionDto = components["schemas"]["SalesCustomerOptionDto"];
export type SalesItemUomOptionDto = components["schemas"]["SalesItemUomOptionDto"];
export type SalesItemAvailabilityDto = components["schemas"]["SalesItemAvailabilityDto"];
export type SalesItemOptionDto = components["schemas"]["SalesItemOptionDto"];
export type SalesTaxOptionDto = components["schemas"]["SalesTaxOptionDto"];
export type SalesOrdersReferenceDataResponse = components["schemas"]["SalesOrdersReferenceDataResponse"];
export type SalesOrderSummaryDto = components["schemas"]["SalesOrderSummaryDto"];
export type SalesOrderListResponse = components["schemas"]["SalesOrderListResponse"];
export type SalesOrderLineDto = components["schemas"]["SalesOrderLineDto"];
export type SoHeaderFieldDiffDto = components["schemas"]["SoHeaderFieldDiffDto"];
export type SoLineDiffItemDto = components["schemas"]["SoLineDiffItemDto"];
export type SoRevisionDiffReportDto = components["schemas"]["SoRevisionDiffReportDto"];
export type SalesOrderRevisionDto = components["schemas"]["SalesOrderRevisionDto"];
export type SalesOrderDetailDto = components["schemas"]["SalesOrderDetailDto"];
export type SoLineInputDto = components["schemas"]["SoLineInputDto"];
export type CreateSalesOrderRequest = components["schemas"]["CreateSalesOrderRequest"];
export type UpdateSalesOrderRevisionRequest = components["schemas"]["UpdateSalesOrderRevisionRequest"];
export type CreateSoAmendmentRequest = components["schemas"]["CreateSoAmendmentRequest"];
export type DecideSoRevisionRequest = components["schemas"]["DecideSoRevisionRequest"];
export type CloseOrCancelSoRequest = components["schemas"]["CloseOrCancelSoRequest"];

export async function fetchSalesOrdersReferenceData(
  tenantId: string,
  entityId: string,
): Promise<SalesOrdersReferenceDataResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/sales-orders/reference-data",
    {
      params: { path: { tenantId, entityId } },
      cache: "no-store",
    },
  );
  if (error || !data) {
    throw extractProblemError(error, (response as Response).status);
  }
  return data;
}

export async function fetchSalesOrders(
  tenantId: string,
  entityId: string,
  options?: { status?: string; search?: string },
): Promise<SalesOrderListResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/sales-orders",
    {
      params: {
        path: { tenantId, entityId },
        query: { status: options?.status || undefined, search: options?.search || undefined },
      },
      cache: "no-store",
    },
  );
  if (error || !data) {
    throw extractProblemError(error, (response as Response).status);
  }
  return data;
}

export async function fetchSalesOrderDetail(
  tenantId: string,
  entityId: string,
  salesOrderId: string,
): Promise<SalesOrderDetailDto> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/sales-orders/{salesOrderId}",
    {
      params: { path: { tenantId, entityId, salesOrderId } },
      cache: "no-store",
    },
  );
  if (error || !data) {
    throw extractProblemError(error, (response as Response).status);
  }
  return data;
}

export async function createSalesOrder(
  tenantId: string,
  entityId: string,
  payload: CreateSalesOrderRequest,
): Promise<SalesOrderDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/sales-orders",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function updateSalesOrderRevision(
  tenantId: string,
  entityId: string,
  salesOrderId: string,
  revisionId: string,
  payload: UpdateSalesOrderRevisionRequest,
): Promise<SalesOrderDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.PUT(
    "/api/workspaces/{tenantId}/entities/{entityId}/sales-orders/{salesOrderId}/revisions/{revisionId}",
    {
      params: { path: { tenantId, entityId, salesOrderId, revisionId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function createSalesOrderAmendment(
  tenantId: string,
  entityId: string,
  salesOrderId: string,
  payload: CreateSoAmendmentRequest,
): Promise<SalesOrderDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/sales-orders/{salesOrderId}/revisions",
    {
      params: { path: { tenantId, entityId, salesOrderId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function submitSalesOrderRevision(
  tenantId: string,
  entityId: string,
  salesOrderId: string,
  revisionId: string,
): Promise<SalesOrderDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/sales-orders/{salesOrderId}/revisions/{revisionId}/submit",
    {
      params: { path: { tenantId, entityId, salesOrderId, revisionId } },
      headers: { "X-CSRF-Token": csrf },
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function decideSalesOrderRevision(
  tenantId: string,
  entityId: string,
  salesOrderId: string,
  revisionId: string,
  payload: DecideSoRevisionRequest,
): Promise<SalesOrderDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/sales-orders/{salesOrderId}/revisions/{revisionId}/decide",
    {
      params: { path: { tenantId, entityId, salesOrderId, revisionId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function cancelSalesOrder(
  tenantId: string,
  entityId: string,
  salesOrderId: string,
  payload: CloseOrCancelSoRequest,
): Promise<SalesOrderDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/sales-orders/{salesOrderId}/cancel",
    {
      params: { path: { tenantId, entityId, salesOrderId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function closeSalesOrder(
  tenantId: string,
  entityId: string,
  salesOrderId: string,
  payload: CloseOrCancelSoRequest,
): Promise<SalesOrderDetailDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/sales-orders/{salesOrderId}/close",
    {
      params: { path: { tenantId, entityId, salesOrderId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export type FulfillmentEligibleBalanceDto = components["schemas"]["FulfillmentEligibleBalanceDto"];
export type FulfillableSalesOrderLineDto = components["schemas"]["FulfillableSalesOrderLineDto"];
export type FulfillableSalesOrderDto = components["schemas"]["FulfillableSalesOrderDto"];
export type SalesReservationDto = components["schemas"]["SalesReservationDto"];
export type PickLineDto = components["schemas"]["PickLineDto"];
export type PickOrderDto = components["schemas"]["PickOrderDto"];
export type SalesShipmentLineDto = components["schemas"]["SalesShipmentLineDto"];
export type SalesShipmentDto = components["schemas"]["SalesShipmentDto"];
export type FulfillmentOverviewResponse = components["schemas"]["FulfillmentOverviewResponse"];
export type ReserveSalesOrderLineRequest = components["schemas"]["ReserveSalesOrderLineRequest"];
export type ReleaseSalesReservationRequest = components["schemas"]["ReleaseSalesReservationRequest"];
export type PickLineInputDto = components["schemas"]["PickLineInputDto"];
export type CreatePickOrderRequest = components["schemas"]["CreatePickOrderRequest"];
export type ConfirmPickLineInputDto = components["schemas"]["ConfirmPickLineInputDto"];
export type ConfirmPickOrderRequest = components["schemas"]["ConfirmPickOrderRequest"];
export type DispatchShipmentLineInputDto = components["schemas"]["DispatchShipmentLineInputDto"];
export type DispatchSalesShipmentRequest = components["schemas"]["DispatchSalesShipmentRequest"];
export type ConfirmShipmentDeliveryRequest = components["schemas"]["ConfirmShipmentDeliveryRequest"];

export type BillingOutputTaxCodeDto = components["schemas"]["BillingOutputTaxCodeDto"];
export type BillableShipmentLineDto = components["schemas"]["BillableShipmentLineDto"];
export type CustomerInvoiceLineDto = components["schemas"]["CustomerInvoiceLineDto"];
export type CustomerInvoiceDto = components["schemas"]["CustomerInvoiceDto"];
export type CustomerReceivableDto = components["schemas"]["CustomerReceivableDto"];
export type BillingSummaryStatsDto = components["schemas"]["BillingSummaryStatsDto"];
export type BillingOverviewResponse = components["schemas"]["BillingOverviewResponse"];
export type CreateCustomerInvoiceRequest = components["schemas"]["CreateCustomerInvoiceRequest"];
export type PostCustomerInvoiceRequest = components["schemas"]["PostCustomerInvoiceRequest"];
export type CreateCreditNoteRequest = components["schemas"]["CreateCreditNoteRequest"];

export type ReceivablesBankAccountDto = components["schemas"]["ReceivablesBankAccountDto"];
export type InboundBankCreditLineDto = components["schemas"]["InboundBankCreditLineDto"];
export type ReceivablesCustomerOptionDto = components["schemas"]["ReceivablesCustomerOptionDto"];
export type ReceiptAllocationDto = components["schemas"]["ReceiptAllocationDto"];
export type CustomerReceiptDto = components["schemas"]["CustomerReceiptDto"];
export type ArAgingCustomerRowDto = components["schemas"]["ArAgingCustomerRowDto"];
export type ArAgingSummaryDto = components["schemas"]["ArAgingSummaryDto"];
export type ReceivablesOverviewResponse = components["schemas"]["ReceivablesOverviewResponse"];
export type ImportInboundBankStatementRequest = components["schemas"]["ImportInboundBankStatementRequest"];
export type ImportInboundBankStatementResponse = components["schemas"]["ImportInboundBankStatementResponse"];
export type ConfirmCustomerReceiptRequest = components["schemas"]["ConfirmCustomerReceiptRequest"];
export type AllocateCustomerReceiptRequest = components["schemas"]["AllocateCustomerReceiptRequest"];
export type ReverseCustomerReceiptRequest = components["schemas"]["ReverseCustomerReceiptRequest"];

export async function fetchFulfillmentOverview(
  tenantId: string,
  entityId: string,
): Promise<FulfillmentOverviewResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/fulfillment/overview",
    {
      params: { path: { tenantId, entityId } },
      cache: "no-store",
    },
  );
  if (error || !data) {
    throw extractProblemError(error, (response as Response).status);
  }
  return data;
}

export async function reserveSalesOrderLine(
  tenantId: string,
  entityId: string,
  payload: ReserveSalesOrderLineRequest,
): Promise<SalesReservationDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/fulfillment/reservations",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function releaseSalesOrderReservation(
  tenantId: string,
  entityId: string,
  reservationId: string,
  payload: ReleaseSalesReservationRequest = {},
): Promise<SalesReservationDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/fulfillment/reservations/{reservationId}/release",
    {
      params: { path: { tenantId, entityId, reservationId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function createPickOrder(
  tenantId: string,
  entityId: string,
  payload: CreatePickOrderRequest,
): Promise<PickOrderDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/fulfillment/picks",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function confirmPickOrder(
  tenantId: string,
  entityId: string,
  pickOrderId: string,
  payload: ConfirmPickOrderRequest,
): Promise<PickOrderDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/fulfillment/picks/{pickOrderId}/confirm",
    {
      params: { path: { tenantId, entityId, pickOrderId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function dispatchSalesShipment(
  tenantId: string,
  entityId: string,
  payload: DispatchSalesShipmentRequest,
): Promise<SalesShipmentDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/fulfillment/shipments",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function confirmSalesShipmentDelivery(
  tenantId: string,
  entityId: string,
  shipmentId: string,
  payload: ConfirmShipmentDeliveryRequest,
): Promise<SalesShipmentDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/fulfillment/shipments/{shipmentId}/confirm-delivery",
    {
      params: { path: { tenantId, entityId, shipmentId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function fetchBillingOverview(
  tenantId: string,
  entityId: string,
): Promise<BillingOverviewResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/billing/overview",
    {
      params: { path: { tenantId, entityId } },
      cache: "no-store",
    },
  );
  if (error || !data) {
    throw extractProblemError(error, (response as Response).status);
  }
  return data;
}

export async function createCustomerInvoiceDraft(
  tenantId: string,
  entityId: string,
  payload: CreateCustomerInvoiceRequest,
): Promise<CustomerInvoiceDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/billing/invoices",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function submitCustomerInvoice(
  tenantId: string,
  entityId: string,
  invoiceId: string,
): Promise<void> {
  const csrf = await ensureCsrfToken();
  const { error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/billing/invoices/{invoiceId}/submit",
    {
      params: { path: { tenantId, entityId, invoiceId } },
      headers: { "X-CSRF-Token": csrf },
      cache: "no-store",
    },
  );
  if (error) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
}

export async function cancelCustomerInvoice(
  tenantId: string,
  entityId: string,
  invoiceId: string,
): Promise<void> {
  const csrf = await ensureCsrfToken();
  const { error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/billing/invoices/{invoiceId}/cancel",
    {
      params: { path: { tenantId, entityId, invoiceId } },
      headers: { "X-CSRF-Token": csrf },
      cache: "no-store",
    },
  );
  if (error) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
}

export async function postCustomerInvoice(
  tenantId: string,
  entityId: string,
  invoiceId: string,
  payload: PostCustomerInvoiceRequest,
): Promise<CustomerInvoiceDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/billing/invoices/{invoiceId}/post",
    {
      params: { path: { tenantId, entityId, invoiceId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function createAndPostCreditNote(
  tenantId: string,
  entityId: string,
  payload: CreateCreditNoteRequest,
): Promise<CustomerInvoiceDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/billing/credit-notes",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function fetchReceivablesOverview(
  tenantId: string,
  entityId: string,
  asOfDate?: string,
): Promise<ReceivablesOverviewResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/receivables/overview",
    {
      params: {
        path: { tenantId, entityId },
        query: asOfDate ? { asOfDate } : undefined,
      },
      cache: "no-store",
    },
  );
  if (error || !data) {
    throw extractProblemError(error, (response as Response).status);
  }
  return data;
}

export async function importInboundBankStatement(
  tenantId: string,
  entityId: string,
  payload: ImportInboundBankStatementRequest,
): Promise<ImportInboundBankStatementResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/receivables/bank-statements/import",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function confirmCustomerReceipt(
  tenantId: string,
  entityId: string,
  payload: ConfirmCustomerReceiptRequest,
): Promise<CustomerReceiptDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/receivables/receipts",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function allocateCustomerReceipt(
  tenantId: string,
  entityId: string,
  receiptId: string,
  payload: AllocateCustomerReceiptRequest,
): Promise<CustomerReceiptDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/receivables/receipts/{receiptId}/allocate",
    {
      params: { path: { tenantId, entityId, receiptId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function reverseCustomerReceipt(
  tenantId: string,
  entityId: string,
  receiptId: string,
  payload: ReverseCustomerReceiptRequest,
): Promise<CustomerReceiptDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/receivables/receipts/{receiptId}/reverse",
    {
      params: { path: { tenantId, entityId, receiptId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

// ── S16: Accounting Reports, Reconciliations and Period Close ──

export type TrialBalanceRowDto = components["schemas"]["TrialBalanceRowDto"];
export type TrialBalanceReportDto = components["schemas"]["TrialBalanceReportDto"];
export type StatementAccountLineDto = components["schemas"]["StatementAccountLineDto"];
export type ProfitAndLossReportDto = components["schemas"]["ProfitAndLossReportDto"];
export type BalanceSheetReportDto = components["schemas"]["BalanceSheetReportDto"];
export type CashFlowReportDto = components["schemas"]["CashFlowReportDto"];
export type ControlReconciliationRowDto = components["schemas"]["ControlReconciliationRowDto"];
export type AgingBucketTotalsDto = components["schemas"]["AgingBucketTotalsDto"];
export type ReportPeriodDto = components["schemas"]["ReportPeriodDto"];
export type PeriodCloseReviewDto = components["schemas"]["PeriodCloseReviewDto"];
export type AccountingReportsOverviewResponse =
  components["schemas"]["AccountingReportsOverviewResponse"];
export type AccountLedgerEntryDto = components["schemas"]["AccountLedgerEntryDto"];
export type AccountLedgerDrilldownResponse =
  components["schemas"]["AccountLedgerDrilldownResponse"];
export type ClosePeriodRequest = components["schemas"]["ClosePeriodRequest"];
export type LockPeriodRequest = components["schemas"]["LockPeriodRequest"];
export type ReopenPeriodRequest = components["schemas"]["ReopenPeriodRequest"];
export type ReopenRequestDto = components["schemas"]["ReopenRequestDto"];
export type ReopenRequestListResponse = components["schemas"]["ReopenRequestListResponse"];
export type CloseChecklistDto = components["schemas"]["CloseChecklistDto"];
export type CloseChecklistItemDto = components["schemas"]["CloseChecklistItemDto"];
export type DispatchedUninvoicedLineDto = components["schemas"]["DispatchedUninvoicedLineDto"];

export type DimensionPnlRowDto = components["schemas"]["DimensionPnlRowDto"];
export type DimensionValueDto = components["schemas"]["DimensionValueDto"];
export type DimensionsOverviewResponse = components["schemas"]["DimensionsOverviewResponse"];

export async function fetchAccountingReportsOverview(
  tenantId: string,
  entityId: string,
  options?: {
    periodId?: string;
    fromPeriodId?: string;
    toPeriodId?: string;
    asOfDate?: string;
    departmentId?: string;
    branchId?: string;
    projectId?: string;
    groupByDimension?: string;
  },
): Promise<AccountingReportsOverviewResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/reports/overview",
    {
      params: {
        path: { tenantId, entityId },
        query:
          options?.periodId ||
          options?.fromPeriodId ||
          options?.toPeriodId ||
          options?.asOfDate ||
          options?.departmentId ||
          options?.branchId ||
          options?.projectId ||
          options?.groupByDimension
            ? {
                periodId: options.periodId,
                fromPeriodId: options.fromPeriodId,
                toPeriodId: options.toPeriodId,
                asOfDate: options.asOfDate,
                departmentId: options.departmentId,
                branchId: options.branchId,
                projectId: options.projectId,
                groupByDimension: options.groupByDimension,
              }
            : undefined,
      },
      cache: "no-store",
    },
  );
  if (error || !data) {
    throw extractProblemError(error, (response as Response).status);
  }
  return data;
}

export async function fetchAccountLedgerDrilldown(
  tenantId: string,
  entityId: string,
  accountId: string,
  options?: { fromDate?: string; toDate?: string },
): Promise<AccountLedgerDrilldownResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/reports/accounts/{accountId}/ledger",
    {
      params: {
        path: { tenantId, entityId, accountId },
        query:
          options?.fromDate || options?.toDate
            ? { fromDate: options.fromDate, toDate: options.toDate }
            : undefined,
      },
      cache: "no-store",
    },
  );
  if (error || !data) {
    throw extractProblemError(error, (response as Response).status);
  }
  return data;
}

export function getTrialBalanceCsvUrl(
  tenantId: string,
  entityId: string,
  periodId?: string,
): string {
  const qs = periodId ? `?periodId=${encodeURIComponent(periodId)}` : "";
  return `/api/workspaces/${encodeURIComponent(tenantId)}/entities/${encodeURIComponent(entityId)}/reports/trial-balance/export.csv${qs}`;
}

export async function closeReportPeriod(
  tenantId: string,
  entityId: string,
  periodId: string,
  payload: ClosePeriodRequest,
): Promise<PeriodCloseReviewDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/reports/periods/{periodId}/close",
    {
      params: { path: { tenantId, entityId, periodId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function lockReportPeriod(
  tenantId: string,
  entityId: string,
  periodId: string,
  payload: LockPeriodRequest,
): Promise<PeriodCloseReviewDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/reports/periods/{periodId}/lock",
    {
      params: { path: { tenantId, entityId, periodId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function reopenReportPeriod(
  tenantId: string,
  entityId: string,
  periodId: string,
  payload: ReopenPeriodRequest,
): Promise<ReopenRequestDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/reports/periods/{periodId}/reopen",
    {
      params: { path: { tenantId, entityId, periodId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

// ── S21: Close management ──

export async function fetchCloseChecklist(tenantId: string, entityId: string, periodId: string): Promise<CloseChecklistDto> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/reports/periods/{periodId}/checklist",
    { params: { path: { tenantId, entityId, periodId } }, cache: "no-store" },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function listReopenRequests(tenantId: string, entityId: string, status?: string): Promise<ReopenRequestListResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/reports/reopen-requests",
    { params: { path: { tenantId, entityId }, query: status ? { status } : undefined }, cache: "no-store" },
  );
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function decideReopenRequest(
  tenantId: string,
  entityId: string,
  requestId: string,
  decision: "APPROVED" | "REJECTED",
  reason: string,
): Promise<ReopenRequestDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/reports/reopen-requests/{requestId}/decision",
    {
      params: { path: { tenantId, entityId, requestId } },
      headers: { "X-CSRF-Token": csrf },
      body: { decision, reason },
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function cancelReopenRequest(tenantId: string, entityId: string, requestId: string): Promise<ReopenRequestDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/reports/reopen-requests/{requestId}/cancel",
    { params: { path: { tenantId, entityId, requestId } }, headers: { "X-CSRF-Token": csrf }, cache: "no-store" },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function setPeriodSoftLocks(
  tenantId: string,
  entityId: string,
  periodId: string,
  locks: { apLocked: boolean; arLocked: boolean; allLocked: boolean },
): Promise<FinancialPeriodDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/finance/periods/{periodId}/soft-locks",
    {
      params: { path: { tenantId, entityId, periodId } },
      headers: { "X-CSRF-Token": csrf },
      body: locks,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

// ── S17: Documents, Evidence Trails & Operational UX ──

export type BusinessDocumentItemDto = components["schemas"]["BusinessDocumentItemDto"];
export type OperationalExceptionDto = components["schemas"]["OperationalExceptionDto"];
export type OutboxDiagnosticDto = components["schemas"]["OutboxDiagnosticDto"];
export type DocumentAuditEventDto = components["schemas"]["DocumentAuditEventDto"];
export type DocumentsOverviewResponse = components["schemas"]["DocumentsOverviewResponse"];
export type UploadBusinessDocumentRequest =
  components["schemas"]["UploadBusinessDocumentRequest"];
export type DocumentDownloadTokenResponse =
  components["schemas"]["DocumentDownloadTokenResponse"];
export type OutboxRetryResponse = components["schemas"]["OutboxRetryResponse"];

export async function fetchDocumentsOverview(
  tenantId: string,
  entityId: string,
  options?: { q?: string; category?: string; sourceType?: string; eventTypes?: string[] },
): Promise<DocumentsOverviewResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/documents/overview",
    {
      params: {
        path: { tenantId, entityId },
        query:
          options?.q || options?.category || options?.sourceType || options?.eventTypes?.length
            ? {
                q: options.q || undefined,
                category: options.category || undefined,
                sourceType: options.sourceType || undefined,
                eventTypes: options.eventTypes?.length ? options.eventTypes.join(",") : undefined,
              }
            : undefined,
      },
      cache: "no-store",
    },
  );
  if (error || !data) {
    throw extractProblemError(error, (response as Response).status);
  }
  return data;
}

export async function uploadBusinessDocument(
  tenantId: string,
  entityId: string,
  payload: UploadBusinessDocumentRequest,
): Promise<BusinessDocumentItemDto> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/documents/upload",
    {
      params: { path: { tenantId, entityId } },
      headers: { "X-CSRF-Token": csrf },
      body: payload,
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

export async function issueDocumentDownloadToken(
  tenantId: string,
  entityId: string,
  documentId: string,
): Promise<DocumentDownloadTokenResponse> {
  const { data, error, response } = await rawClient.GET(
    "/api/workspaces/{tenantId}/entities/{entityId}/documents/{documentId}/download-token",
    {
      params: { path: { tenantId, entityId, documentId } },
      cache: "no-store",
    },
  );
  if (error || !data) {
    throw extractProblemError(error, (response as Response).status);
  }
  return data;
}

export function getEvidencePackPdfUrl(
  tenantId: string,
  entityId: string,
  sourceType: string,
  sourceId: string,
): string {
  return `/api/workspaces/${encodeURIComponent(tenantId)}/entities/${encodeURIComponent(entityId)}/documents/evidence-pack/${encodeURIComponent(sourceType)}/${encodeURIComponent(sourceId)}/summary.pdf`;
}

export function getEntityAuditCsvUrl(tenantId: string, entityId: string): string {
  return `/api/workspaces/${encodeURIComponent(tenantId)}/entities/${encodeURIComponent(entityId)}/documents/audit-export.csv`;
}

export async function retryOutboxMessage(
  tenantId: string,
  entityId: string,
  messageId: string,
): Promise<OutboxRetryResponse> {
  const csrf = await ensureCsrfToken();
  const { data, error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/documents/outbox/{messageId}/retry",
    {
      params: { path: { tenantId, entityId, messageId } },
      headers: { "X-CSRF-Token": csrf },
      cache: "no-store",
    },
  );
  if (error || !data) {
    const status = (response as Response).status;
    handleCsrfFailure(status);
    throw extractProblemError(error, status);
  }
  return data;
}

async function mutationHeaders(): Promise<{ "X-CSRF-Token": string }> {
  return { "X-CSRF-Token": await ensureCsrfToken() };
}

function checked<T>(result: { data?: T; error?: unknown; response: Response }): T {
  if (!result.response.ok) {
    const status = result.response.status;
    handleCsrfFailure(status);
    throw extractProblemError(result.error, status);
  }

  return result.data as T;
}

export async function changePassword(currentPassword: string, newPassword: string): Promise<void> {
  checked(await rawClient.POST("/api/auth/password/change", {
    headers: await mutationHeaders(),
    body: { currentPassword, newPassword },
    cache: "no-store",
  }));
}

export async function requestEmailChange(newEmail: string): Promise<void> {
  checked(await rawClient.POST("/api/auth/email/change", {
    headers: await mutationHeaders(),
    body: { newEmail },
    cache: "no-store",
  }));
}

export async function confirmEmailChange(code: string): Promise<void> {
  checked(await rawClient.POST("/api/auth/email/confirm", {
    headers: await mutationHeaders(),
    body: { code },
    cache: "no-store",
  }));
}

export async function revokeEmailChange(code: string): Promise<void> {
  checked(await rawClient.POST("/api/auth/email/revoke", {
    headers: await mutationHeaders(),
    body: { code },
    cache: "no-store",
  }));
}

export async function resetMfa(): Promise<MfaSetupResponse> {
  return checked(await rawClient.POST("/api/auth/mfa/reset", {
    headers: await mutationHeaders(),
    cache: "no-store",
  }));
}

export async function confirmMfaReset(code: string): Promise<void> {
  checked(await rawClient.POST("/api/auth/mfa/reset/confirm", {
    headers: await mutationHeaders(),
    body: { code },
    cache: "no-store",
  }));
}

export async function disableMfa(): Promise<void> {
  checked(await rawClient.POST("/api/auth/mfa/disable", {
    headers: await mutationHeaders(),
    cache: "no-store",
  }));
}

export async function generateRecoveryCodes(): Promise<RecoveryCodesResponse> {
  return checked(await rawClient.POST("/api/auth/mfa/recovery-codes", {
    headers: await mutationHeaders(),
    cache: "no-store",
  }));
}

export async function fetchPasskeys(): Promise<PasskeyListResponse> {
  const { data, error, response } = await rawClient.GET("/api/auth/passkeys", { cache: "no-store" });
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function fetchPasskeyRegistrationOptions(): Promise<PasskeyOptionsResponse> {
  return checked(await rawClient.POST("/api/auth/passkeys/register/options", {
    headers: await mutationHeaders(),
    cache: "no-store",
  }));
}

export async function registerPasskey(
  credential: components["schemas"]["JsonElement"],
): Promise<void> {
  checked(await rawClient.POST("/api/auth/passkeys/register", {
    headers: await mutationHeaders(),
    body: { credential },
    cache: "no-store",
  }));
}

export async function deletePasskey(id: string): Promise<void> {
  checked(await rawClient.DELETE("/api/auth/passkeys/{id}", {
    params: { path: { id } },
    headers: await mutationHeaders(),
    cache: "no-store",
  }));
}

export async function fetchPasskeyStepUpOptions(): Promise<PasskeyOptionsResponse> {
  return checked(await rawClient.POST("/api/auth/step-up/passkey/options", {
    headers: await mutationHeaders(),
    cache: "no-store",
  }));
}

export async function fetchAuthSessions(): Promise<AuthSessionListResponse> {
  const { data, error, response } = await rawClient.GET("/api/auth/sessions", { cache: "no-store" });
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

export async function revokeAuthSession(sessionId: string): Promise<boolean> {
  const data = checked(await rawClient.DELETE("/api/auth/sessions/{sessionId}", {
    params: { path: { sessionId } },
    headers: await mutationHeaders(),
    cache: "no-store",
  }));
  return data?.revoked === true;
}

export async function revokeOtherSessions(): Promise<void> {
  checked(await rawClient.POST("/api/auth/sessions/revoke-others", {
    headers: await mutationHeaders(),
    cache: "no-store",
  }));
}

export async function fetchSecurityEvents(): Promise<SecurityEventListResponse> {
  const { data, error, response } = await rawClient.GET("/api/auth/security-events", { cache: "no-store" });
  if (error || !data) throw extractProblemError(error, (response as Response).status);
  return data;
}

// The generated client preserves decimal request strings through to ASP.NET's decimal binder.
export function openingApi(tenantId: string, entityId: string) {
  const base = "/api/workspaces/{tenantId}/entities/{entityId}/finance/opening" as const;
  const path = { tenantId, entityId };
  const get = { params: { path }, cache: "no-store" as const };
  const headers = async () => ({ "X-CSRF-Token": await ensureCsrfToken() });
  async function result<T>(request: Promise<{ response: Response; error?: unknown; data?: T }>) {
    const response = await request;
    if (!response.response.ok) {
      handleCsrfFailure(response.response.status);
      throw extractProblemError(response.error, response.response.status);
    }
    return response.data!;
  }
  return {
    status: () => result(rawClient.GET(`${base}/status`, get)),
    runs: () => result(rawClient.GET(`${base}/runs`, get)),
    run: (runId: string) => result(rawClient.GET(`${base}/runs/{runId}`, { ...get, params: { path: { ...path, runId } } })),
    choices: (area: string) => result(rawClient.GET(`${base}/choices/{area}`, { ...get, params: { path: { ...path, area } } })),
    create: async (area: string) => result(rawClient.POST(`${base}/runs`, { ...get, headers: await headers(), body: { area, notes: null } })),
    save: async (runId: string, lines: components["schemas"]["OpeningRunLineInput"][]) =>
      result(rawClient.PUT(`${base}/runs/{runId}/lines`, { params: { path: { ...path, runId } }, headers: await headers(), body: lines })),
    transition: async (runId: string, action: "submit" | "approve" | "redraft") => result(rawClient.POST(
      `${base}/runs/{runId}/${action}`, { params: { path: { ...path, runId } }, headers: await headers() })),
    reject: async (runId: string, note: string) => result(rawClient.POST(`${base}/runs/{runId}/reject`,
      { params: { path: { ...path, runId } }, headers: await headers(), body: { note } })),
    attest: async (taxCodeId: string, note: string) => result(rawClient.POST(`${base}/tax-codes/{taxCodeId}/attest`,
      { params: { path: { ...path, taxCodeId } }, headers: await headers(), body: { note } })),
    reviewMatch: async (note: string) => result(rawClient.POST(`${base}/match-policy/review`, { ...get, headers: await headers(), body: { note } })),
    goLive: async () => result(rawClient.POST(`${base}/go-live`, { ...get, headers: await headers() })),
  };
}

export function dimensionsApi(tenantId: string, entityId: string) {
  const base = "/api/workspaces/{tenantId}/entities/{entityId}/finance/dimensions" as const;
  const path = { tenantId, entityId };
  const headers = async () => ({ "X-CSRF-Token": await ensureCsrfToken() });
  async function result<T>(request: Promise<{ response: Response; error?: unknown; data?: T }>) {
    const response = await request;
    if (!response.response.ok) {
      handleCsrfFailure(response.response.status);
      throw extractProblemError(response.error, response.response.status);
    }
    return response.data!;
  }
  return {
    list: () => result(rawClient.GET(base, { params: { path }, cache: "no-store" })),
    create: async (body: components["schemas"]["CreateDimensionValueRequest"]) =>
      result(rawClient.POST(base, { params: { path }, headers: await headers(), body })),
    update: async (dimensionValueId: string, body: components["schemas"]["UpdateDimensionValueRequest"]) =>
      result(rawClient.PUT(`${base}/{dimensionValueId}`, { params: { path: { ...path, dimensionValueId } }, headers: await headers(), body })),
    setPolicy: async (requireDepartmentOnPnl: boolean) =>
      result(rawClient.PUT(`${base}/policy`, { params: { path }, headers: await headers(), body: { requireDepartmentOnPnl } })),
  };
}

export function apArCompletenessApi(tenantId: string, entityId: string) {
  const path = { tenantId, entityId };
  const ap = "/api/workspaces/{tenantId}/entities/{entityId}/payables" as const;
  const ar = "/api/workspaces/{tenantId}/entities/{entityId}/receivables" as const;
  const headers = async () => ({ "X-CSRF-Token": await ensureCsrfToken() });
  async function result<T>(request: Promise<{ response: Response; error?: unknown; data?: T }>) {
    const response = await request;
    if (!response.response.ok) {
      handleCsrfFailure(response.response.status);
      throw extractProblemError(response.error, response.response.status);
    }
    return response.data!;
  }
  return {
    listSupplierAdvances: () => result(rawClient.GET(`${ap}/advances`, { params: { path }, cache: "no-store" })),
    createSupplierAdvance: async (body: components["schemas"]["CreateAdvanceRequest"]) =>
      result(rawClient.POST(`${ap}/advances`, { params: { path }, headers: await headers(), body })),
    approveSupplierAdvance: async (advanceId: string) =>
      result(rawClient.POST(`${ap}/advances/{advanceId}/approve`, { params: { path: { ...path, advanceId } }, headers: await headers() })),
    listRefundReceivables: () => result(rawClient.GET(`${ap}/refund-receivables`, { params: { path }, cache: "no-store" })),
    listCustomerAdvances: () => result(rawClient.GET(`${ar}/advances`, { params: { path }, cache: "no-store" })),
    createCustomerAdvance: async (body: components["schemas"]["CreateAdvanceRequest"]) =>
      result(rawClient.POST(`${ar}/advances`, { params: { path }, headers: await headers(), body })),
    approveCustomerAdvance: async (advanceId: string) =>
      result(rawClient.POST(`${ar}/advances/{advanceId}/approve`, { params: { path: { ...path, advanceId } }, headers: await headers() })),
    listWriteOffs: () => result(rawClient.GET(`${ar}/write-offs`, { params: { path }, cache: "no-store" })),
    approveWriteOff: async (writeOffId: string) =>
      result(rawClient.POST(`${ar}/write-offs/{writeOffId}/approve`, { params: { path: { ...path, writeOffId } }, headers: await headers() })),
  };
}

export type StandardCostListRowDto = components["schemas"]["StandardCostListRowDto"];
export type LandedCostVoucherDto = components["schemas"]["LandedCostVoucherDto"];
export type LandedCostDetailDto = components["schemas"]["LandedCostDetailDto"];
export type LandedCostChoicesDto = components["schemas"]["LandedCostChoices"];

export function inventoryCostingApi(tenantId: string, entityId: string) {
  const base = "/api/workspaces/{tenantId}/entities/{entityId}/inventory" as const;
  const path = { tenantId, entityId };
  const headers = async () => ({ "X-CSRF-Token": await ensureCsrfToken() });
  return {
    async standardCosts(itemId?: string) {
      return checked(await rawClient.GET(`${base}/standard-costs`, { params: { path, query: { itemId } }, cache: "no-store" }));
    },
    async prepareStandardCost(body: components["schemas"]["PrepareStandardCostRequest"]) {
      return checked(await rawClient.POST(`${base}/standard-costs`, { params: { path }, body, headers: await headers() }));
    },
    async approveStandardCost(versionId: string, departmentId: string | null) {
      return checked(await rawClient.POST(`${base}/standard-costs/{versionId}/approve`, {
        params: { path: { ...path, versionId } }, body: { departmentId }, headers: await headers(),
      }));
    },
    async landedCosts() {
      return checked(await rawClient.GET(`${base}/landed-costs`, { params: { path }, cache: "no-store" }));
    },
    async landedCostChoices(query: { billSearch?: string; receiptSearch?: string }) {
      return checked(await rawClient.GET(`${base}/landed-costs/choices`, { params: { path, query }, cache: "no-store" }));
    },
    async landedCost(voucherId: string) {
      return checked(await rawClient.GET(`${base}/landed-costs/{voucherId}`, { params: { path: { ...path, voucherId } }, cache: "no-store" }));
    },
    async prepareLandedCost(body: components["schemas"]["PrepareLandedCostRequest"]) {
      return checked(await rawClient.POST(`${base}/landed-costs`, { params: { path }, body, headers: await headers() }));
    },
    async prepareLandedCostCorrection(voucherId: string, body: components["schemas"]["PrepareLandedCostCorrectionRequest"]) {
      return checked(await rawClient.POST(`${base}/landed-costs/{voucherId}/correction`, {
        params: { path: { ...path, voucherId } }, body, headers: await headers(),
      }));
    },
    async approveLandedCost(voucherId: string) {
      return checked(await rawClient.POST(`${base}/landed-costs/{voucherId}/approve`, {
        params: { path: { ...path, voucherId } }, headers: await headers(),
      }));
    },
  };
}

export async function acknowledgeStandardCostVariance(tenantId: string, entityId: string, periodId: string, note: string) {
  const { error, response } = await rawClient.POST(
    "/api/workspaces/{tenantId}/entities/{entityId}/reports/periods/{periodId}/checklist/standard-cost-variance",
    { params: { path: { tenantId, entityId, periodId } }, headers: { "X-CSRF-Token": await ensureCsrfToken() }, body: { note } },
  );
  if (!response.ok) {
    handleCsrfFailure(response.status);
    throw extractProblemError(error, response.status);
  }
}

export type FixedAssetRegisterDto = components["schemas"]["FixedAssetRegisterDto"];
export type FixedAssetPostingDto = components["schemas"]["FixedAssetPostingDto"];
export type FixedAssetClassDto = components["schemas"]["FixedAssetClass"];
export type FixedAssetPolicyDto = components["schemas"]["FixedAssetPolicy"];
export type FixedAssetSourceDto = components["schemas"]["FixedAssetSource"];
export type FixedAssetHistoryDto = components["schemas"]["FixedAssetHistoryRow"];
export type FixedAssetFiscalDto = components["schemas"]["FixedAssetFiscalDto"];

export function fixedAssetsApi(tenantId: string, entityId: string) {
  const base = "/api/workspaces/{tenantId}/entities/{entityId}/finance/fixed-assets" as const;
  const path = { tenantId, entityId };
  const headers = async () => ({ "X-CSRF-Token": await ensureCsrfToken() });
  return {
    list: async (search?: string) => checked(await rawClient.GET(base, { params: { path, query: { search } }, cache: "no-store" })),
    sources: async (search?: string) => checked(await rawClient.GET(`${base}/sources`, { params: { path, query: { search } }, cache: "no-store" })),
    classes: async () => checked(await rawClient.GET(`${base}/classes`, { params: { path }, cache: "no-store" })),
    policies: async () => checked(await rawClient.GET(`${base}/policies`, { params: { path }, cache: "no-store" })),
    postings: async () => checked(await rawClient.GET(`${base}/postings`, { params: { path }, cache: "no-store" })),
    history: async (assetId: string) => checked(await rawClient.GET(`${base}/{assetId}/history`, {
      params: { path: { ...path, assetId } }, cache: "no-store",
    })),
    fiscal: async (assetId: string) => checked(await rawClient.GET(`${base}/{assetId}/fiscal`, {
      params: { path: { ...path, assetId } }, cache: "no-store",
    })),
    createClass: async (body: components["schemas"]["FixedAssetClassInput"]) =>
      checked(await rawClient.POST(`${base}/classes`, { params: { path }, headers: await headers(), body })),
    createPolicy: async (body: components["schemas"]["FixedAssetPolicyInput"]) =>
      checked(await rawClient.POST(`${base}/policies`, { params: { path }, headers: await headers(), body })),
    prepare: async (body: components["schemas"]["PrepareFixedAssetInput"]) =>
      checked(await rawClient.POST(base, { params: { path }, headers: await headers(), body })),
    preparePosting: async (body: components["schemas"]["PrepareFixedAssetPostingInput"]) =>
      checked(await rawClient.POST(`${base}/postings`, { params: { path }, headers: await headers(), body })),
    decide: async (assetId: string, body: components["schemas"]["FixedAssetDecisionInput"]) =>
      checked(await rawClient.POST(`${base}/{assetId}/decision`, { params: { path: { ...path, assetId } }, headers: await headers(), body })),
    decidePosting: async (postingId: string, body: components["schemas"]["FixedAssetDecisionInput"]) =>
      checked(await rawClient.POST(`${base}/postings/{postingId}/decision`, { params: { path: { ...path, postingId } }, headers: await headers(), body })),
    createFiscalRow: async (assetId: string, body: components["schemas"]["FixedAssetFiscalInput"]) =>
      checked(await rawClient.POST(`${base}/{assetId}/fiscal`, { params: { path: { ...path, assetId } }, headers: await headers(), body })),
  };
}

export type RecognitionRegisterDto = components["schemas"]["RecognitionRegisterDto"];
export type RecognitionSourceDto = components["schemas"]["RecognitionSource"];
export type RecognitionPeriodPreviewDto = components["schemas"]["RecognitionPeriodPreview"];
export type RecognitionInputDto = components["schemas"]["RecognitionInput"];

export type IntercompanyJournalDto = components["schemas"]["IntercompanyJournalRequest"];
export type IntercompanyJournalInputDto = components["schemas"]["IntercompanyJournalInput"];
export type IntercompanyOrderInputDto = components["schemas"]["IntercompanyOrderInput"];
export type IntercompanyRegisterDto = components["schemas"]["IntercompanyRegister"];

export type ConsolidationInputDto = components["schemas"]["ConsolidationInput"];
export type ConsolidationPackageDto = components["schemas"]["ConsolidationPackage"];
export type ConsolidationReportDto = components["schemas"]["ConsolidationReport"];
export type ConsolidationWorkspaceDto = components["schemas"]["ConsolidationWorkspace"];
export type ConsolidationRegisterDto = components["schemas"]["ConsolidationRegister"];

export function accountingBookApi(tenantId: string, entityId: string) {
  const path = { tenantId, entityId };
  function read<T>(result: { data?: T; error?: unknown; response: Response }): T {
    if (result.error || !result.data) {
      handleCsrfFailure(result.response.status);
      throw extractProblemError(result.error, result.response.status);
    }
    return result.data;
  }
  return {
    async list() {
      return read(await rawClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/finance/books",
        { params: { path }, cache: "no-store" }));
    },
    async periods(bookId: string) {
      return read(await rawClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/finance/books/{bookId}/periods",
        { params: { path: { ...path, bookId } }, cache: "no-store" }));
    },
    async create(body: CreateAccountingBookRequest) {
      return read(await rawClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/finance/books",
        { params: { path }, headers: { "X-CSRF-Token": await ensureCsrfToken() }, body }));
    },
    async transition(bookId: string, periodId: string, action: "close" | "reopen", reason: string) {
      const route = action === "close"
        ? "/api/workspaces/{tenantId}/entities/{entityId}/finance/books/{bookId}/periods/{periodId}/close"
        : "/api/workspaces/{tenantId}/entities/{entityId}/finance/books/{bookId}/periods/{periodId}/reopen";
      return read(await rawClient.POST(route,
        { params: { path: { ...path, bookId, periodId } }, headers: { "X-CSRF-Token": await ensureCsrfToken() }, body: { reason } }));
    },
  };
}

export function consolidationApi(tenantId: string, entityId: string) {
  const path = { tenantId, entityId };
  const auth = async () => ({ "X-CSRF-Token": await ensureCsrfToken() });
  return {
    setup: async () => checked(await rawClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/finance/consolidation/setup",
      { params: { path }, cache: "no-store" })),
    list: async (month: string, page: number) => checked(await rawClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/finance/consolidation/runs",
      { params: { path, query: { month, page } }, cache: "no-store" })),
    read: async (runId: string) => checked(await rawClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/finance/consolidation/runs/{runId}",
      { params: { path: { ...path, runId } }, cache: "no-store" })),
    review: async (runId: string) => checked(await rawClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/finance/consolidation/runs/{runId}/review",
      { params: { path: { ...path, runId } }, cache: "no-store" })),
    preview: async (body: ConsolidationInputDto) => checked(await rawClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/finance/consolidation/preview",
      { params: { path }, headers: await auth(), body })),
    prepare: async (body: ConsolidationInputDto) => checked(await rawClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/finance/consolidation/runs",
      { params: { path }, headers: await auth(), body })),
    publish: async (runId: string) => checked(await rawClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/finance/consolidation/runs/{runId}/publish",
      { params: { path: { ...path, runId } }, headers: await auth() })),
  };
}

export function intercompanyApi(tenantId: string, entityId: string) {
  const path = { tenantId, entityId };
  const auth = async () => ({ "X-CSRF-Token": await ensureCsrfToken() });
  return {
    list: async (page: number) => checked(await rawClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/finance/intercompany",
      { params: { path, query: { page } }, cache: "no-store" })),
    hierarchy: async (parentEntityId: string) => checked(await rawClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/finance/intercompany/hierarchy",
      { params: { path }, headers: await auth(), body: { parentEntityId } })),
    pair: async (body: IntercompanyOrderInputDto) => checked(await rawClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/finance/intercompany/orders",
      { params: { path }, headers: await auth(), body })),
    prepare: async (body: IntercompanyJournalInputDto) => checked(await rawClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/finance/intercompany/journals",
      { params: { path }, headers: await auth(), body })),
    approve: async (requestId: string) => checked(await rawClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/finance/intercompany/journals/{requestId}/approve",
      { params: { path: { ...path, requestId } }, headers: await auth() })),
    withdraw: async (requestId: string) => checked(await rawClient.POST("/api/workspaces/{tenantId}/entities/{entityId}/finance/intercompany/journals/{requestId}/withdraw",
      { params: { path: { ...path, requestId } }, headers: await auth() })),
    correct: async (originalId: string, body: components["schemas"]["IntercompanyCorrectionInput"]) => checked(await rawClient.POST(
      "/api/workspaces/{tenantId}/entities/{entityId}/finance/intercompany/journals/{originalId}/corrections",
      { params: { path: { ...path, originalId } }, headers: await auth(), body })),
  };
}

export function recognitionApi(tenantId: string, entityId: string) {
  const path = { tenantId, entityId };
  return {
    list: async () => checked(await rawClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/finance/recognition",
      { params: { path }, cache: "no-store" })),
    sources: async (search: string) => checked(await rawClient.GET("/api/workspaces/{tenantId}/entities/{entityId}/finance/recognition/sources",
      { params: { path, query: { search: search || undefined } }, cache: "no-store" })),
    preview: async (periodId: string) => checked(await rawClient.GET(
      "/api/workspaces/{tenantId}/entities/{entityId}/finance/recognition/periods/{periodId}/preview",
      { params: { path: { ...path, periodId } }, cache: "no-store" })),
    prepare: async (body: RecognitionInputDto) => checked(await rawClient.POST(
      "/api/workspaces/{tenantId}/entities/{entityId}/finance/recognition",
      { params: { path }, headers: { "X-CSRF-Token": await ensureCsrfToken() }, body, cache: "no-store" })),
    decide: async (requestId: string, approve: boolean, reason: string | null) => checked(await rawClient.POST(
      "/api/workspaces/{tenantId}/entities/{entityId}/finance/recognition/{requestId}/decision",
      { params: { path: { ...path, requestId } }, headers: { "X-CSRF-Token": await ensureCsrfToken() },
        body: { approve, reason }, cache: "no-store" })),
  };
}
