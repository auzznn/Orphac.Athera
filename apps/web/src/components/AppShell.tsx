"use client";

import React, { createContext, useCallback, useContext, useEffect, useRef, useState } from "react";
import Link from "next/link";
import { useParams, usePathname, useRouter } from "next/navigation";
import {
  AlertCircle,
  Building2,
  Check,
  CheckCircle2,
  ChevronDown,
  CreditCard,
  FileSpreadsheet,
  FileText,
  FolderKanban,
  Handshake,
  KeyRound,
  Landmark,
  LayoutGrid,
  Lock,
  LogOut,
  Menu,
  Package,
  PackageCheck,
  PanelLeftClose,
  PanelLeftOpen,
  Receipt,
  RefreshCw,
  RotateCcw,
  Scale,
  ShoppingCart,
  Tags,
  Truck,
  Users,
  Wallet,
  X,
} from "lucide-react";
import {
  ApiProblemError,
  AuthorizedTenantDto,
  CurrentUserResponse,
  fetchCurrentUser,
  fetchWorkspaces,
  LegalEntityDto,
  logoutSession,
  WorkspacesResponse,
} from "@/lib/api/client";
import { useLocale } from "@/lib/i18n/LocaleProvider";
import { ConfirmDialog } from "@/components/ConfirmDialog";
import { StarTrails } from "@/components/StarTrail";
import { AskAtheraProvider } from "@/components/assistant/AskAtheraProvider";
import { AskAtheraButton } from "@/components/assistant/AskAtheraButton";
import { AskAtheraPanel } from "@/components/assistant/AskAtheraPanel";

const SessionContext = createContext<CurrentUserResponse | null>(null);
const WorkspacesContext = createContext<WorkspacesResponse | null>(null);
const RefreshShellContext = createContext<() => Promise<void>>(async () => {});

export function useSessionUser(): CurrentUserResponse {
  const user = useContext(SessionContext);
  if (!user) {
    throw new Error("useSessionUser must be used inside authenticated AppShell");
  }
  return user;
}

export function useWorkspaces(): WorkspacesResponse | null {
  return useContext(WorkspacesContext);
}

export function useRefreshShell(): () => Promise<void> {
  return useContext(RefreshShellContext);
}

interface ActiveScopeMatch {
  tenant: AuthorizedTenantDto;
  entity: LegalEntityDto;
}

function resolveActiveScope(
  workspaces: WorkspacesResponse | null,
  tenantIdParam?: string,
  entityIdParam?: string,
): ActiveScopeMatch | null {
  if (!workspaces || !tenantIdParam || !entityIdParam) {
    return null;
  }

  for (const tenant of workspaces.tenants) {
    if (tenant.tenantId.toLowerCase() !== tenantIdParam.toLowerCase()) {
      continue;
    }
    const entity = tenant.entities.find(
      (e) => e.legalEntityId.toLowerCase() === entityIdParam.toLowerCase(),
    );
    if (entity) {
      return { tenant, entity };
    }
  }

  return null;
}

export function AppShell({ children }: { children: React.ReactNode }) {
  const router = useRouter();
  const routerRef = useRef(router);
  const pathname = usePathname();
  const params = useParams<{ tenantId?: string; entityId?: string }>();
  const { t } = useLocale();

  const [user, setUser] = useState<CurrentUserResponse | null>(null);
  const [workspaces, setWorkspaces] = useState<WorkspacesResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [retryNonce, setRetryNonce] = useState(0);
  const [confirmSignOut, setConfirmSignOut] = useState(false);
  const [signingOut, setSigningOut] = useState(false);
  const [signOutError, setSignOutError] = useState<string | null>(null);
  const [mobileNavOpen, setMobileNavOpen] = useState(false);
  const [scopeMenuOpen, setScopeMenuOpen] = useState(false);
  const [navCollapsed, setNavCollapsed] = useState(false);
  const menuButtonRef = useRef<HTMLButtonElement | null>(null);
  const drawerCloseRef = useRef<HTMLButtonElement | null>(null);
  const scopeContainerRef = useRef<HTMLDivElement | null>(null);
  const desktopTriggerRef = useRef<HTMLButtonElement | null>(null);
  const mobileTriggerRef = useRef<HTMLButtonElement | null>(null);

  useEffect(() => {
    routerRef.current = router;
  }, [router]);

  useEffect(() => {
    // eslint-disable-next-line react-hooks/set-state-in-effect -- post-mount read avoids SSR mismatch
    setNavCollapsed(window.localStorage.getItem("athera.shell.navCollapsed") === "1");
  }, []);

  useEffect(() => {
    if (mobileNavOpen) drawerCloseRef.current?.focus();
  }, [mobileNavOpen]);

  function toggleNavCollapsed() {
    setNavCollapsed((prev) => {
      const next = !prev;
      window.localStorage.setItem("athera.shell.navCollapsed", next ? "1" : "0");
      return next;
    });
  }

  const refreshShell = useCallback(async () => {
    const current = await fetchCurrentUser();
    if (!current) {
      routerRef.current.replace("/login");
      return;
    }

    const ws = await fetchWorkspaces();
    setUser(current);
    setWorkspaces(ws);
    setLoadError(null);
  }, []);

  useEffect(() => {
    let active = true;

    fetchCurrentUser()
      .then(async (current) => {
        if (!active) return;
        if (!current) {
          routerRef.current.replace("/login");
          return;
        }

        const ws = await fetchWorkspaces();
        if (!active) return;

        setUser(current);
        setWorkspaces(ws);
        setLoadError(null);
      })
      .catch((err) => {
        if (!active) return;
        const problem = err as Partial<ApiProblemError>;
        if (problem.status === 401) {
          routerRef.current.replace("/login");
          return;
        }
        setLoadError(problem.detail ?? t.login.errors.upstream_unavailable);
      })
      .finally(() => {
        if (active) {
          setLoading(false);
        }
      });

    return () => {
      active = false;
    };
  }, [retryNonce, t.login.errors.upstream_unavailable]);

  useEffect(() => {
    if (!mobileNavOpen && !scopeMenuOpen) return;
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === "Escape") {
        const wasScopeOpen = scopeMenuOpen;
        const wasMobileOpen = mobileNavOpen;
        setMobileNavOpen(false);
        setScopeMenuOpen(false);
        if (wasMobileOpen) {
          menuButtonRef.current?.focus();
        }
        if (wasScopeOpen) {
          const desktopBtn = desktopTriggerRef.current;
          const mobileBtn = mobileTriggerRef.current;
          if (desktopBtn && desktopBtn.offsetParent !== null) {
            desktopBtn.focus();
          } else if (mobileBtn && mobileBtn.offsetParent !== null) {
            mobileBtn.focus();
          }
        }
      }
    };
    const onPointerDown = (event: MouseEvent) => {
      if (
        scopeMenuOpen &&
        scopeContainerRef.current &&
        !scopeContainerRef.current.contains(event.target as Node)
      ) {
        setScopeMenuOpen(false);
      }
    };
    window.addEventListener("keydown", onKeyDown);
    window.addEventListener("mousedown", onPointerDown);
    return () => {
      window.removeEventListener("keydown", onKeyDown);
      window.removeEventListener("mousedown", onPointerDown);
    };
  }, [mobileNavOpen, scopeMenuOpen]);

  async function handleSignOut() {
    setSigningOut(true);
    setSignOutError(null);
    try {
      await logoutSession();
      Object.keys(window.sessionStorage)
        .filter((key) => key.startsWith("athera.assistant.thread."))
        .forEach((key) => window.sessionStorage.removeItem(key));
      setUser(null);
      setWorkspaces(null);
      router.replace("/login");
      router.refresh();
    } catch {
      setSignOutError(t.shell.logoutError);
      setSigningOut(false);
    }
  }

  function handleRetry() {
    setLoading(true);
    setLoadError(null);
    setRetryNonce((prev) => prev + 1);
  }

  if (loadError) {
    return (
      <div className="night-sky night-page relative isolate flex min-h-dvh items-center justify-center overflow-hidden px-4">
        <StarTrails className="absolute inset-0 -z-10 h-full w-full" />
        <div
          role="alert"
          className="night-sheet w-full max-w-md rounded-md border border-hairline bg-surface p-6"
        >
          <div className="flex items-start gap-3 text-danger">
            <AlertCircle className="mt-0.5 h-5 w-5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
            <div>
              <h1 className="text-base font-semibold text-ink">{t.shell.errorHeading}</h1>
              <p className="mt-1.5 text-sm leading-relaxed text-pebble">{loadError}</p>
            </div>
          </div>
          <div className="mt-5 flex flex-wrap items-center gap-3">
            <button
              type="button"
              onClick={handleRetry}
              className="inline-flex min-h-10 items-center gap-1.5 rounded-sm bg-ink px-3.5 text-sm font-semibold text-canvas hover:bg-inkline"
            >
              <RefreshCw className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
              <span>{t.shell.errorRetry}</span>
            </button>
            <Link
              href="/login"
              className="inline-flex min-h-10 items-center rounded-sm border border-hairline bg-surface px-3.5 text-sm font-medium text-ink hover:bg-canvas"
            >
              {t.shell.errorBackToLogin}
            </Link>
          </div>
        </div>
      </div>
    );
  }

  if (loading && !user) {
    return (
      <div className="night-sky night-page relative isolate flex min-h-dvh items-center justify-center overflow-hidden px-4">
        <StarTrails className="absolute inset-0 -z-10 h-full w-full" />
        <div className="night-sheet w-full max-w-md rounded-md border border-hairline bg-surface p-6">
          <div className="h-4 w-40 animate-pulse rounded-xs bg-canvas" />
          <p className="mt-3 text-sm text-pebble">{t.shell.loadingSession}</p>
        </div>
      </div>
    );
  }

  if (!user) {
    return null;
  }

  const activeScope = resolveActiveScope(
    workspaces,
    typeof params?.tenantId === "string" ? params.tenantId : undefined,
    typeof params?.entityId === "string" ? params.entityId : undefined,
  );
  const authorizedCount = Number(workspaces?.totalAuthorizedEntities ?? 0);
  const permissionSet = new Set(activeScope?.entity.permissions ?? []);

  const baseEntityPath = activeScope
    ? `/w/${activeScope.tenant.tenantId}/${activeScope.entity.legalEntityId}`
    : null;

  const topNavItems = [
    {
      key: "overview",
      href: "/",
      label: t.shell.navItems.overview,
      icon: LayoutGrid,
      active: pathname === "/",
    },
    {
      key: "workspaces",
      href: "/workspaces",
      label: t.shell.navItems.workspaces,
      icon: FolderKanban,
      active: pathname === "/workspaces" || (baseEntityPath !== null && pathname === baseEntityPath),
    },
    {
      key: "invitations",
      href: "/invitations",
      label: t.shell.navItems.invitations,
      icon: KeyRound,
      active: pathname.startsWith("/invitations"),
    },
  ];

  const liveEntityModules = [
    {
      key: "partners",
      label: t.shell.navItems.partners,
      icon: Handshake,
      href: baseEntityPath && (permissionSet.has("partners.read") || permissionSet.has("partners.manage")) ? `${baseEntityPath}/partners` : null,
      permitted: permissionSet.has("partners.read") || permissionSet.has("partners.manage"),
      active: pathname.endsWith("/partners"),
    },
    {
      key: "catalog",
      label: t.shell.navItems.catalog,
      icon: Tags,
      href: baseEntityPath && (permissionSet.has("catalog.read") || permissionSet.has("catalog.manage")) ? `${baseEntityPath}/catalog` : null,
      permitted: permissionSet.has("catalog.read") || permissionSet.has("catalog.manage"),
      active: pathname.endsWith("/catalog"),
    },
    {
      key: "approvals",
      label: t.shell.navItems.approvals,
      icon: CheckCircle2,
      href: baseEntityPath ? `${baseEntityPath}/approvals` : null,
      permitted: Boolean(activeScope),
      active: pathname.endsWith("/approvals"),
    },
    {
      key: "procurement",
      label: t.shell.navItems.procurement,
      icon: ShoppingCart,
      href:
        baseEntityPath &&
        (permissionSet.has("procurement.read") ||
          permissionSet.has("procurement.manage") ||
          permissionSet.has("procurement.approve"))
          ? `${baseEntityPath}/procurement`
          : null,
      permitted:
        permissionSet.has("procurement.read") ||
        permissionSet.has("procurement.manage") ||
        permissionSet.has("procurement.approve"),
      active: pathname.endsWith("/procurement"),
    },
    {
      key: "receiving",
      label: t.shell.navItems.receiving,
      icon: PackageCheck,
      href:
        baseEntityPath &&
        (permissionSet.has("receiving.read") ||
          permissionSet.has("receiving.manage") ||
          permissionSet.has("receiving.accept"))
          ? `${baseEntityPath}/receiving`
          : null,
      permitted:
        permissionSet.has("receiving.read") ||
        permissionSet.has("receiving.manage") ||
        permissionSet.has("receiving.accept"),
      active: pathname.endsWith("/receiving"),
    },
    (() => {
      const returnsPermitted =
        permissionSet.has("procurement.read") ||
        permissionSet.has("procurement.manage") ||
        permissionSet.has("procurement.approve") ||
        permissionSet.has("receiving.read") ||
        permissionSet.has("receiving.manage") ||
        permissionSet.has("receiving.accept") ||
        permissionSet.has("inventory.read") ||
        permissionSet.has("inventory.manage") ||
        permissionSet.has("quality.inspect") ||
        permissionSet.has("ap.read") ||
        permissionSet.has("ap.manage") ||
        permissionSet.has("ap.approve") ||
        permissionSet.has("ap.post");
      return {
        key: "returns",
        label: t.shell.navItems.returns,
        icon: RotateCcw,
        href: baseEntityPath && returnsPermitted ? `${baseEntityPath}/returns` : null,
        permitted: returnsPermitted,
        active: pathname.endsWith("/returns"),
      };
    })(),
    {
      key: "inventory",
      label: t.shell.navItems.inventory,
      icon: Package,
      href:
        baseEntityPath &&
        (permissionSet.has("inventory.read") ||
          permissionSet.has("inventory.manage") ||
          permissionSet.has("quality.inspect"))
          ? `${baseEntityPath}/inventory`
          : null,
      permitted:
        permissionSet.has("inventory.read") ||
        permissionSet.has("inventory.manage") ||
        permissionSet.has("quality.inspect"),
      active: pathname.endsWith("/inventory") || pathname.includes("/inventory/"),
    },
    {
      key: "payables",
      label: t.shell.navItems.payables,
      icon: CreditCard,
      href:
        baseEntityPath &&
        (permissionSet.has("ap.read") ||
          permissionSet.has("ap.manage") ||
          permissionSet.has("ap.approve") ||
          permissionSet.has("ap.post"))
          ? `${baseEntityPath}/payables`
          : null,
      permitted:
        permissionSet.has("ap.read") ||
        permissionSet.has("ap.manage") ||
        permissionSet.has("ap.approve") ||
        permissionSet.has("ap.post"),
      active: pathname.endsWith("/payables") || pathname.includes("/payables/"),
    },
    (() => {
      const paymentsPermitted =
        permissionSet.has("ap.read") ||
        permissionSet.has("ap.manage") ||
        permissionSet.has("ap.approve") ||
        permissionSet.has("ap.post") ||
        permissionSet.has("finance.read") ||
        permissionSet.has("finance.config.manage") ||
        permissionSet.has("finance.journal.post");
      return {
        key: "payments",
        label: t.shell.navItems.payments,
        icon: Wallet,
        href: baseEntityPath && paymentsPermitted ? `${baseEntityPath}/payments` : null,
        permitted: paymentsPermitted,
        active: pathname.endsWith("/payments") || pathname.includes("/payments/"),
      };
    })(),
    {
      key: "sales",
      label: t.shell.navItems.sales,
      icon: Receipt,
      href:
        baseEntityPath &&
        (permissionSet.has("sales.read") ||
          permissionSet.has("sales.manage") ||
          permissionSet.has("sales.approve"))
          ? `${baseEntityPath}/sales-orders`
          : null,
      permitted:
        permissionSet.has("sales.read") ||
        permissionSet.has("sales.manage") ||
        permissionSet.has("sales.approve"),
      active: pathname.endsWith("/sales-orders") || pathname.includes("/sales-orders/"),
    },
    (() => {
      const fulfillmentPermitted =
        permissionSet.has("inventory.read") ||
        permissionSet.has("inventory.manage") ||
        permissionSet.has("sales.read") ||
        permissionSet.has("sales.manage") ||
        permissionSet.has("sales.approve");
      return {
        key: "fulfillment",
        label: t.shell.navItems.fulfillment,
        icon: Truck,
        href: baseEntityPath && fulfillmentPermitted ? `${baseEntityPath}/fulfillment` : null,
        permitted: fulfillmentPermitted,
        active: pathname.endsWith("/fulfillment") || pathname.includes("/fulfillment/"),
      };
    })(),
    (() => {
      const billingPermitted =
        permissionSet.has("finance.read") ||
        permissionSet.has("finance.journal.post") ||
        permissionSet.has("sales.read") ||
        permissionSet.has("sales.manage") ||
        permissionSet.has("sales.approve");
      return {
        key: "billing",
        label: t.shell.navItems.billing,
        icon: FileSpreadsheet,
        href: baseEntityPath && billingPermitted ? `${baseEntityPath}/billing` : null,
        permitted: billingPermitted,
        active: pathname.endsWith("/billing") || pathname.includes("/billing/"),
      };
    })(),
    (() => {
      const receivablesPermitted =
        permissionSet.has("finance.read") ||
        permissionSet.has("finance.journal.post") ||
        permissionSet.has("sales.read") ||
        permissionSet.has("sales.manage") ||
        permissionSet.has("sales.approve");
      return {
        key: "receivables",
        label: t.shell.navItems.receivables,
        icon: Wallet,
        href: baseEntityPath && receivablesPermitted ? `${baseEntityPath}/receivables` : null,
        permitted: receivablesPermitted,
        active: pathname.endsWith("/receivables") || pathname.includes("/receivables/"),
      };
    })(),
    {
      key: "finance",
      label: t.shell.navItems.finance,
      icon: Landmark,
      href:
        baseEntityPath &&
        (permissionSet.has("finance.read") ||
          permissionSet.has("finance.config.manage") ||
          permissionSet.has("finance.journal.post") ||
          permissionSet.has("finance.journal.approve") ||
          permissionSet.has("finance.period.approve"))
          ? `${baseEntityPath}/finance`
          : null,
      permitted:
        permissionSet.has("finance.read") ||
        permissionSet.has("finance.config.manage") ||
        permissionSet.has("finance.journal.post") ||
        permissionSet.has("finance.journal.approve") ||
        permissionSet.has("finance.period.approve"),
      active: pathname.endsWith("/finance"),
    },
    (() => {
      const reportsPermitted =
        permissionSet.has("finance.read") ||
        permissionSet.has("finance.config.manage") ||
        permissionSet.has("finance.journal.post");
      return {
        key: "reports",
        label: t.shell.navItems.reports,
        icon: Scale,
        href: baseEntityPath && reportsPermitted ? `${baseEntityPath}/reports` : null,
        permitted: reportsPermitted,
        active: pathname.endsWith("/reports") || pathname.includes("/reports/"),
      };
    })(),
    (() => {
      const documentsPermitted = permissionSet.size > 0;
      return {
        key: "documents",
        label: t.shell.navItems.documents,
        icon: FileText,
        href: baseEntityPath && documentsPermitted ? `${baseEntityPath}/documents` : null,
        permitted: documentsPermitted,
        active: pathname.endsWith("/documents") || pathname.includes("/documents/"),
      };
    })(),
    {
      key: "admin",
      label: t.shell.navItems.admin,
      icon: Users,
      href: baseEntityPath && (permissionSet.has("admin.read") || permissionSet.has("admin.manage")) ? `${baseEntityPath}/admin` : null,
      permitted: permissionSet.has("admin.read") || permissionSet.has("admin.manage"),
      active: pathname.endsWith("/admin"),
    },
  ];

  const switcherSummary = activeScope
    ? `${activeScope.tenant.code} · ${activeScope.entity.code} · ${activeScope.entity.functionalCurrencyCode}`
    : `${t.shell.selectScope} (${authorizedCount})`;

  const allNavItems = [...topNavItems, ...liveEntityModules];
  const navItemByKey = new Map(allNavItems.map((item) => [item.key, item]));
  const isProfile = pathname === "/profile";
  const currentPageLabel = isProfile
    ? t.profile.title
    : (allNavItems.find((item) => item.active)?.label ?? t.appName);

  const navGroups: { header?: string; keys: string[] }[] = [
    { keys: ["overview", "workspaces", "invitations"] },
    { keys: ["approvals", "partners", "catalog"] },
    { header: t.shell.navGroups.purchasing, keys: ["procurement", "receiving", "returns"] },
    { keys: ["inventory"] },
    { header: t.shell.navGroups.sales, keys: ["sales", "fulfillment", "billing", "receivables"] },
    { header: t.shell.navGroups.finance, keys: ["payables", "payments", "finance", "reports"] },
    { keys: ["documents"] },
    { keys: ["admin"] },
  ];

  const userInitials = user.displayName
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((word) => word[0])
    .join("")
    .toUpperCase();

  function renderNavItem(item: (typeof allNavItems)[number]) {
    const Icon = item.icon;
    const locked = !item.href || ("permitted" in item && !item.permitted);
    const collapsedCls = navCollapsed ? "lg:justify-center lg:px-0" : "";
    const labelCls = navCollapsed ? "lg:sr-only" : "";
    const icon = <Icon className="h-[18px] w-[18px] shrink-0" strokeWidth={1.75} aria-hidden="true" />;
    if (!locked && item.href) {
      return (
        <Link
          key={item.key}
          href={item.href}
          aria-current={item.active ? "page" : undefined}
          onClick={() => setMobileNavOpen(false)}
          title={navCollapsed ? item.label : undefined}
          className={`flex min-h-10 items-center gap-2.5 rounded-sm px-3 py-2 text-[13px] font-medium ${
            item.active
              ? "relative bg-canvas font-semibold text-ink before:absolute before:inset-y-2 before:left-0 before:w-0.5 before:rounded-full before:bg-ink"
              : "text-pebble hover:bg-canvas hover:text-ink"
          } ${collapsedCls}`}
        >
          {icon}
          <span className={`leading-snug ${labelCls}`}>{item.label}</span>
        </Link>
      );
    }
    return (
      <button
        key={item.key}
        type="button"
        disabled
        title={t.shell.lockedSuffix}
        className={`flex min-h-10 w-full cursor-not-allowed items-center gap-2.5 rounded-sm px-3 py-2 text-left text-[13px] font-medium text-pebble ${collapsedCls}`}
      >
        {icon}
        <span className={`leading-snug ${labelCls}`}>{item.label}</span>
        <Lock
          className={`ml-auto h-3.5 w-3.5 shrink-0 text-pebble ${navCollapsed ? "lg:hidden" : ""}`}
          strokeWidth={1.75}
          aria-hidden="true"
        />
        <span className="sr-only"> — {t.shell.lockedSuffix}</span>
      </button>
    );
  }

  function renderScopePanel(panelId: string, positionClassName: string) {
    if (!scopeMenuOpen || !workspaces || authorizedCount === 0) {
      return null;
    }

    return (
      <div
        id={panelId}
        data-scope-panel="true"
        role="region"
        aria-label={t.shell.scopeMenuHeading}
        className={`absolute z-50 max-h-[75vh] overflow-y-auto rounded-md bg-surface p-2 shadow-drawer ${positionClassName}`}
      >
        <div className="border-b border-hairline px-2.5 pb-2 pt-1 text-xs font-semibold text-pebble">
          {t.shell.scopeMenuHeading}
        </div>
        <div className="mt-1 space-y-2">
          {workspaces.tenants.map((tenant) => (
            <div key={tenant.tenantId} className="space-y-1">
              <div className="px-2.5 pt-1 text-xs font-semibold text-pebble">
                <span className="font-code text-ink">{tenant.code}</span>
                {" · "}
                <span>{tenant.name}</span>
              </div>
              {tenant.entities.map((entity) => {
                const isSelected = activeScope?.entity.legalEntityId === entity.legalEntityId;
                return (
                  <Link
                    key={entity.legalEntityId}
                    href={`/w/${tenant.tenantId}/${entity.legalEntityId}`}
                    onClick={() => setScopeMenuOpen(false)}
                    className={`flex min-h-10 items-center justify-between gap-2 rounded-sm px-2.5 py-2 text-xs transition-colors ${
                      isSelected
                        ? "bg-cobalt-wash font-semibold text-ink"
                        : "text-ink hover:bg-canvas"
                    }`}
                  >
                    <span className="min-w-0">
                      <span className="font-code block font-semibold">
                        {entity.code} · {entity.functionalCurrencyCode}
                      </span>
                      <span className="block truncate text-xs text-pebble">
                        {entity.name}
                      </span>
                    </span>
                    {isSelected ? (
                      <Check
                        className="h-4 w-4 shrink-0 text-ink"
                        strokeWidth={1.75}
                        aria-hidden="true"
                      />
                    ) : null}
                  </Link>
                );
              })}
            </div>
          ))}
        </div>
        <div className="mt-2 border-t border-hairline px-2.5 pt-2 text-xs leading-relaxed text-pebble">
          {t.shell.scopeBoundHint}
        </div>
        <div className="mt-2">
          <Link
            href="/workspaces"
            onClick={() => setScopeMenuOpen(false)}
            className="flex min-h-9 items-center justify-between rounded-sm px-2.5 text-xs font-semibold text-cobalt-deep hover:bg-canvas"
          >
            <span>{t.shell.openDirectoryLink}</span>
          </Link>
        </div>
      </div>
    );
  }

  const scopePanelPosition = navCollapsed
    ? "left-0 right-0 top-full mt-1.5 lg:left-full lg:right-auto lg:top-0 lg:ml-2 lg:mt-0 lg:w-[320px]"
    : "left-0 right-0 top-full mt-1.5 lg:right-auto lg:w-[320px]";

  return (
    <RefreshShellContext.Provider value={refreshShell}>
      <SessionContext.Provider value={user}>
        <WorkspacesContext.Provider value={workspaces}>
          <AskAtheraProvider
            tenantId={activeScope?.tenant.tenantId ?? null}
            entityId={activeScope?.entity.legalEntityId ?? null}
            entityName={activeScope?.entity.name ?? ""}
            permissions={activeScope?.entity.permissions ?? []}
          >
          <div className="min-h-dvh bg-canvas text-ink lg:flex">
            <a
              href="#main-content"
              className="sr-only focus:not-sr-only focus:fixed focus:left-3 focus:top-3 focus:z-50 focus:rounded-sm focus:bg-ink focus:px-3 focus:py-2 focus:text-sm focus:font-semibold focus:text-canvas"
            >
              {t.shell.skipToMain}
            </a>

            <header className="sticky top-0 z-30 flex h-12 items-center gap-3 border-b border-hairline bg-surface px-4 lg:hidden">
              <button
                ref={menuButtonRef}
                type="button"
                onClick={() => setMobileNavOpen((prev) => !prev)}
                aria-label={mobileNavOpen ? t.shell.closeMenu : t.shell.openMenu}
                aria-expanded={mobileNavOpen}
                className="inline-flex h-11 w-11 items-center justify-center rounded-sm text-ink hover:bg-canvas"
              >
                {mobileNavOpen ? (
                  <X className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                ) : (
                  <Menu className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                )}
              </button>
              <Link href="/" aria-label="Athera" className="inline-flex shrink-0 items-center">
                {/* eslint-disable-next-line @next/next/no-img-element */}
                <img
                  src="/brand/athera-mark-small.svg"
                  alt=""
                  width={22}
                  height={22}
                  className="h-[22px] w-auto dark:hidden"
                />
                {/* eslint-disable-next-line @next/next/no-img-element */}
                <img
                  src="/brand/athera-mark-small-night.svg"
                  alt=""
                  width={22}
                  height={22}
                  className="hidden h-[22px] w-auto dark:block"
                />
              </Link>
              <span className="min-w-0 truncate text-sm font-semibold text-ink">{currentPageLabel}</span>
              <AskAtheraButton compact />
            </header>

            {mobileNavOpen ? (
              <div
                aria-hidden="true"
                onClick={() => setMobileNavOpen(false)}
                className="fixed inset-0 z-30 bg-night/32 dark:bg-night/70 lg:hidden"
              />
            ) : null}

            <aside
              aria-label={t.shell.navTitle}
              className={`${
                mobileNavOpen
                  ? "fixed inset-y-0 left-0 z-40 flex w-[264px] overflow-y-auto shadow-drawer"
                  : "hidden"
              } flex-col border-r border-hairline bg-surface transition-[width] duration-200 lg:sticky lg:top-0 lg:z-auto lg:flex lg:h-dvh lg:shrink-0 lg:overflow-visible lg:shadow-none ${
                navCollapsed ? "lg:w-[60px]" : "lg:w-[240px]"
              }`}
            >
              <div
                className={`flex h-12 shrink-0 items-center justify-between gap-2 px-3 ${
                  navCollapsed ? "lg:justify-center lg:px-0" : ""
                }`}
              >
                <Link
                  href="/"
                  aria-label="Athera"
                  className={`inline-flex shrink-0 items-center ${navCollapsed ? "lg:hidden" : ""}`}
                >
                  {/* eslint-disable-next-line @next/next/no-img-element */}
                  <img
                    src="/brand/athera-lockup.svg"
                    alt=""
                    width={132}
                    height={28}
                    className="h-[22px] w-auto dark:hidden"
                  />
                  {/* eslint-disable-next-line @next/next/no-img-element */}
                  <img
                    src="/brand/athera-lockup-night.svg"
                    alt=""
                    width={132}
                    height={28}
                    className="hidden h-[22px] w-auto dark:block"
                  />
                </Link>
                <button
                  ref={drawerCloseRef}
                  type="button"
                  onClick={() => setMobileNavOpen(false)}
                  aria-label={t.shell.closeMenu}
                  className="inline-flex h-9 w-9 items-center justify-center rounded-sm text-pebble hover:bg-canvas hover:text-ink lg:hidden"
                >
                  <X className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                </button>
                <button
                  type="button"
                  onClick={toggleNavCollapsed}
                  aria-label={navCollapsed ? t.shell.expandNav : t.shell.collapseNav}
                  title={navCollapsed ? t.shell.expandNav : t.shell.collapseNav}
                  className="hidden h-9 w-9 items-center justify-center rounded-sm text-pebble hover:bg-canvas hover:text-ink lg:inline-flex"
                >
                  {navCollapsed ? (
                    <PanelLeftOpen className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                  ) : (
                    <PanelLeftClose className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                  )}
                </button>
              </div>

              <div ref={scopeContainerRef} className="relative px-3 pb-2">
                {authorizedCount > 0 ? (
                  <>
                    <button
                      ref={desktopTriggerRef}
                      type="button"
                      onClick={() => setScopeMenuOpen((prev) => !prev)}
                      aria-expanded={scopeMenuOpen}
                      aria-controls="scope-switcher-panel-desktop"
                      aria-label={t.shell.switchScopeLabel}
                      title={navCollapsed ? switcherSummary : undefined}
                      className={`flex w-full items-center gap-2.5 rounded-sm border border-hairline bg-surface px-2.5 py-2 text-left hover:bg-canvas ${
                        navCollapsed ? "lg:justify-center lg:border-transparent lg:bg-transparent lg:px-0" : ""
                      }`}
                    >
                      <Building2 className="h-4 w-4 shrink-0 text-pebble" strokeWidth={1.75} aria-hidden="true" />
                      <span className={`min-w-0 flex-1 ${navCollapsed ? "lg:hidden" : ""}`}>
                        {activeScope ? (
                          <>
                            <span className="block truncate text-[13px] font-semibold text-ink">
                              {activeScope.entity.name}
                            </span>
                            <span className="block truncate text-xs text-pebble tabular-nums">{switcherSummary}</span>
                          </>
                        ) : (
                          <span className="block truncate text-[13px] font-semibold text-ink">{switcherSummary}</span>
                        )}
                      </span>
                      <ChevronDown
                        className={`h-3.5 w-3.5 shrink-0 text-pebble ${navCollapsed ? "lg:hidden" : ""}`}
                        strokeWidth={1.75}
                        aria-hidden="true"
                      />
                    </button>
                    {renderScopePanel("scope-switcher-panel-desktop", scopePanelPosition)}
                  </>
                ) : (
                  <>
                    <div>
                      <div className="hidden items-center gap-1.5 rounded-sm bg-warn-wash px-2.5 py-2 text-xs font-medium text-warn lg:flex">
                        <Building2 className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                        <span className="truncate">{t.shell.scopeUnboundBadge}</span>
                      </div>
                      <div className="flex items-center gap-1.5 rounded-sm bg-warn-wash px-2.5 py-2 text-xs font-medium text-warn lg:hidden">
                        <Building2 className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                        <span className="truncate">{t.shell.scopeCompactBadge}</span>
                      </div>
                      <p
                        className={`px-1 pt-1.5 text-xs leading-relaxed text-pebble ${
                          navCollapsed ? "lg:hidden" : ""
                        }`}
                      >
                        {t.shell.scopeUnboundHint}
                      </p>
                    </div>
                  </>
                )}
              </div>

              <div className="min-h-0 flex-1 overflow-y-auto px-3 py-2">
                <nav>
                  {navGroups.map((group) => (
                    <div key={group.keys.join("-")} className="mt-2 first:mt-0">
                      {group.header ? (
                        <p
                          className={`px-3 pb-1 pt-2 text-xs font-semibold text-pebble ${
                            navCollapsed ? "lg:hidden" : ""
                          }`}
                        >
                          {group.header}
                        </p>
                      ) : null}
                      <div className="space-y-0.5">
                        {group.keys.map((key) => {
                          const item = navItemByKey.get(key);
                          return item ? renderNavItem(item) : null;
                        })}
                      </div>
                    </div>
                  ))}
                </nav>
              </div>

              <div className={`flex items-center gap-1.5 border-t border-hairline p-2.5 ${navCollapsed ? "lg:flex-col" : ""}`}>
                <Link
                  href="/profile"
                  aria-label={t.profile.title}
                  aria-current={isProfile ? "page" : undefined}
                  title={t.profile.title}
                  onClick={() => {
                    setMobileNavOpen(false);
                    setScopeMenuOpen(false);
                  }}
                  className={`flex min-h-11 min-w-0 flex-1 items-center gap-2.5 rounded-sm px-2 text-left hover:bg-canvas ${
                    isProfile ? "bg-canvas text-ink" : "text-ink"
                  } ${navCollapsed ? "lg:w-full lg:flex-none lg:justify-center lg:px-0" : ""}`}
                >
                  <span className="inline-flex h-[30px] w-[30px] shrink-0 items-center justify-center rounded-full bg-inkline text-[11px] font-semibold text-canvas">
                    {userInitials}
                  </span>
                  <span className={`min-w-0 ${navCollapsed ? "lg:hidden" : ""}`}>
                    <span className="block truncate text-[13px] font-semibold leading-tight">
                      {t.profile.title}
                    </span>
                    <span className="block truncate text-xs leading-tight text-faint">
                      {user.displayName}
                    </span>
                  </span>
                </Link>
                <button
                    type="button"
                    onClick={(event) => {
                      event.currentTarget.focus();
                      setConfirmSignOut(true);
                    }}
                    disabled={signingOut}
                    title={t.shell.signOut}
                    className="inline-flex h-11 w-11 shrink-0 items-center justify-center rounded-sm border border-hairline bg-surface text-ink hover:bg-canvas disabled:opacity-60 lg:h-9 lg:w-9"
                  >
                    <LogOut className="h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                    <span className="sr-only">{signingOut ? t.shell.signingOut : t.shell.signOut}</span>
                  </button>
              </div>
            </aside>

            <ConfirmDialog
              open={confirmSignOut}
              title={t.profile.signOutTitle}
              description={t.profile.signOutBody}
              confirmLabel={t.shell.signOut}
              onCancel={() => setConfirmSignOut(false)}
              onConfirm={() => {
                setConfirmSignOut(false);
                setMobileNavOpen(false);
                void handleSignOut();
              }}
            />

            <div className="flex min-w-0 flex-1 flex-col">
              <header className="sticky top-0 z-20 hidden h-12 items-center border-b border-hairline bg-canvas px-5 lg:flex">
                <nav aria-label={t.shell.breadcrumbLabel}>
                  <ol className="flex items-center gap-2 text-[13px] font-medium text-pebble">
                    {activeScope && baseEntityPath ? (
                      <>
                        <li>
                          <Link href={baseEntityPath} className="hover:text-ink">
                            {activeScope.entity.name}
                          </Link>
                        </li>
                        <li aria-hidden="true" className="text-faint">
                          /
                        </li>
                      </>
                    ) : null}
                    <li aria-current="page" className="font-semibold text-ink">
                      {currentPageLabel}
                    </li>
                  </ol>
                </nav>
                <div className="ml-auto">
                  <AskAtheraButton />
                </div>
              </header>

              <main id="main-content" className="min-w-0 flex-1 px-4 py-4 sm:px-6 lg:px-10 lg:py-6">
                {signOutError ? (
                  <div
                    role="alert"
                    className="mx-auto mb-4 flex max-w-4xl items-start gap-2.5 rounded-sm bg-danger-wash px-3.5 py-3 text-sm text-danger"
                  >
                    <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                    <span>{signOutError}</span>
                  </div>
                ) : null}
                {children}
              </main>
            </div>
            <AskAtheraPanel />
          </div>
          </AskAtheraProvider>
        </WorkspacesContext.Provider>
      </SessionContext.Provider>
    </RefreshShellContext.Provider>
  );
}
