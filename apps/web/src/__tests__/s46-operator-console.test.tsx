import React from "react";
import { render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";
import OperatorPartnersPage from "@/app/(operator)/operator/page";
import OperatorPartnerDetailPage from "@/app/(operator)/operator/partners/[tenantId]/page";
import OperatorUsersPage from "@/app/(operator)/operator/users/page";
import OperatorUserDetailPage from "@/app/(operator)/operator/users/[userId]/page";
import OperatorActivityPage from "@/app/(operator)/operator/activity/page";
import { LocaleProvider } from "@/lib/i18n/LocaleProvider";
import type {
  OperatorActivityResponse,
  OperatorPartnerDetailResponse,
  OperatorPartnerListResponse,
  OperatorUserDetailResponse,
  OperatorUserListResponse,
} from "@/lib/api/client";

const mocks = vi.hoisted(() => ({
  fetchCurrentUser: vi.fn(),
  params: { tenantId: "tenant-1", userId: "user-1" } as Record<string, string>,
  fetchOperatorPartners: vi.fn(),
  fetchOperatorPartner: vi.fn(),
  fetchOperatorUsers: vi.fn(),
  fetchOperatorUser: vi.fn(),
  fetchOperatorActivity: vi.fn(),
}));

vi.mock("next/navigation", () => ({
  useParams: () => mocks.params,
  useRouter: () => ({ replace: vi.fn(), refresh: vi.fn(), push: vi.fn() }),
}));

vi.mock("@/lib/api/client", async () => {
  const actual = await vi.importActual<typeof import("@/lib/api/client")>("@/lib/api/client");
  return {
    ...actual,
    fetchCurrentUser: (...args: unknown[]) => mocks.fetchCurrentUser(...args),
    fetchOperatorPartners: (...args: unknown[]) => mocks.fetchOperatorPartners(...args),
    fetchOperatorPartner: (...args: unknown[]) => mocks.fetchOperatorPartner(...args),
    fetchOperatorUsers: (...args: unknown[]) => mocks.fetchOperatorUsers(...args),
    fetchOperatorUser: (...args: unknown[]) => mocks.fetchOperatorUser(...args),
    fetchOperatorActivity: (...args: unknown[]) => mocks.fetchOperatorActivity(...args),
  };
});

beforeEach(() => {
  mocks.fetchCurrentUser.mockResolvedValue({ operatorRole: "SUPER_ADMIN" });
});

function renderPage(page: React.ReactElement) {
  return render(<LocaleProvider>{page}</LocaleProvider>);
}

const partnerList: OperatorPartnerListResponse = {
  totalCount: 1,
  page: 1,
  pageSize: 25,
  partners: [
    {
      tenantId: "tenant-1",
      code: "NUSA",
      name: "PT Nusantara Niaga Utama",
      status: "ACTIVE",
      entityCount: 2,
      seatsUsed: 3,
      lastSignInAtUtc: "2026-12-07T01:00:00Z",
      createdAtUtc: "2026-11-01T00:00:00Z",
      subscription: null,
    },
  ],
};

const partnerDetail: OperatorPartnerDetailResponse = {
  ...partnerList.partners[0],
  subscriptionHistory: [],
  pendingInvitationSeats: 0,
  seatLimit: null,
  entities: [
    {
      entityId: "entity-1",
      code: "NUSA-JKT",
      name: "PT Nusantara Distribusi Jakarta",
      status: "ACTIVE",
      operationalStatus: "OPERATING",
      createdAtUtc: "2026-11-01T00:00:00Z",
      hasActiveAdmin: true,
    },
  ],
  members: [
    {
      userId: "user-1",
      email: "rina.utami@demo.athera.local",
      displayName: "Rina Utami",
      accountActive: true,
      membershipStatus: "ACTIVE",
      roleSummaries: ["NUSA-JKT (2 permissions)"],
      mfaEnabled: true,
      lastSignInAtUtc: "2026-12-07T01:00:00Z",
    },
  ],
  pendingInvitations: [
    {
      email: "invitee@example.test",
      entityCode: "NUSA-JKT",
      roleTemplate: "PROCUREMENT_OFFICER",
      expiresAtUtc: "2026-12-09T00:00:00Z",
    },
  ],
  profile: {
    legalName: "PT Nusantara Distribusi",
    contactName: "Ayu Lestari",
    contactEmail: "ayu@example.test",
    contactPhone: null,
    accountOwnerUserId: null,
    accountOwnerDisplayName: null,
    notes: null,
    version: 1,
  },
};

const userList: OperatorUserListResponse = {
  totalCount: 1,
  page: 1,
  pageSize: 25,
  users: [
    {
      userId: "user-1",
      email: "rina.utami@demo.athera.local",
      displayName: "Rina Utami",
      isActive: true,
      mfaEnabled: true,
      lastSignInAtUtc: "2026-12-07T01:00:00Z",
      workspaceCount: 1,
      isOperator: false,
    },
  ],
};

const userDetail: OperatorUserDetailResponse = {
  ...userList.users[0],
  lockedOut: false,
  memberships: [{ tenantCode: "NUSA", tenantName: "PT Nusantara Niaga Utama", status: "ACTIVE" }],
  liveSessions: [
    {
      sessionId: "session-1",
      createdAtUtc: "2026-12-07T00:30:00Z",
      lastSeenAtUtc: "2026-12-07T01:00:00Z",
      ipAddress: "127.0.0.1",
      userAgent: "Playwright test browser",
    },
  ],
};

const activity: OperatorActivityResponse = {
  totalCount: 1,
  page: 1,
  pageSize: 25,
  events: [
    {
      eventId: "event-1",
      eventType: "OPERATOR_CREATED",
      operatorUserId: null,
      operatorEmail: null,
      tenantId: null,
      subjectType: "Operator",
      subjectId: "user-1",
      reason: null,
      payloadJson: "{}",
      ipAddress: null,
      userAgent: null,
      occurredAtUtc: "2026-12-07T01:00:00Z",
    },
  ],
};

describe("S46 operator console pages", () => {
  it("renders the partner directory with dense workspace metadata", async () => {
    mocks.fetchOperatorPartners.mockResolvedValue(partnerList);
    renderPage(<OperatorPartnersPage />);

    await waitFor(() => expect(screen.getByRole("heading", { name: "Direktori mitra" })).toBeInTheDocument());
    expect(screen.getByText("NUSA")).toBeInTheDocument();
    expect(screen.getByText("PT Nusantara Niaga Utama")).toBeInTheDocument();
    expect(screen.getAllByText("Aktif").length).toBeGreaterThan(0);
    expect(screen.getByRole("link", { name: "Lihat" })).toHaveAttribute("href", "/operator/partners/tenant-1");
    expect(mocks.fetchOperatorPartners).toHaveBeenCalledWith({ search: "", status: "", subscription: "", page: 1, pageSize: 25 });
  });

  it("renders partner entities, members, and pending invitations without secret fields", async () => {
    mocks.fetchOperatorPartner.mockResolvedValue(partnerDetail);
    renderPage(<OperatorPartnerDetailPage />);

    await waitFor(() => expect(screen.getByRole("heading", { name: /NUSA — PT Nusantara/ })).toBeInTheDocument());
    expect(screen.getAllByText("NUSA-JKT").length).toBeGreaterThan(0);
    expect(screen.getByText("Rina Utami")).toBeInTheDocument();
    expect(screen.getByText("NUSA-JKT (2 izin)")).toBeInTheDocument();
    expect(screen.getByText("invitee@example.test")).toBeInTheDocument();
    expect(screen.getByText("Petugas pengadaan")).toBeInTheDocument();
    expect(document.body.textContent).not.toMatch(/passwordHash|securityStamp|protectedTicket|tokenHash/i);
  });

  it("renders the user directory and user detail session metadata", async () => {
    mocks.fetchOperatorUsers.mockResolvedValue(userList);
    const first = renderPage(<OperatorUsersPage />);
    await waitFor(() => expect(screen.getByRole("heading", { name: "Direktori pengguna" })).toBeInTheDocument());
    expect(screen.getByText("rina.utami@demo.athera.local")).toBeInTheDocument();
    first.unmount();

    mocks.fetchOperatorUser.mockResolvedValue(userDetail);
    renderPage(<OperatorUserDetailPage />);
    await waitFor(() => expect(screen.getByRole("heading", { name: "Rina Utami" })).toBeInTheDocument());
    expect(screen.getByText("PT Nusantara Niaga Utama")).toBeInTheDocument();
    expect(screen.getByText("Playwright test browser")).toBeInTheDocument();
    expect(document.body.textContent).not.toMatch(/protected_ticket|passkeyState/i);
  });

  it("renders append-only operator activity and the MFA gate message", async () => {
    mocks.fetchOperatorActivity.mockResolvedValue(activity);
    const first = renderPage(<OperatorActivityPage />);
    await waitFor(() => expect(screen.getByRole("heading", { name: "Aktivitas operator" })).toBeInTheDocument());
    expect(screen.getByText("Operator dibuat")).toBeInTheDocument();
    expect(screen.getByText("Baris perintah")).toBeInTheDocument();
    first.unmount();

    mocks.fetchOperatorPartners.mockRejectedValue({ errorCode: "operator_mfa_required", status: 403 });
    renderPage(<OperatorPartnersPage />);
    await waitFor(() => expect(screen.getByText("Autentikasi multi-faktor wajib")).toBeInTheDocument());
    expect(screen.getByRole("link", { name: "Profil keamanan" })).toHaveAttribute("href", "/profile");
  });
});
