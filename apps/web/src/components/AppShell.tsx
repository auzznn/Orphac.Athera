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
  Search,
  Settings,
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
import { CommandPalette } from "@/components/CommandPalette";
import { entityInitials } from "@/lib/entityInitials";
import { SessionUserContext } from "@/components/sessionUser";

export { useSessionUser } from "@/components/sessionUser";

const WorkspacesContext = createContext<WorkspacesResponse | null>(null);
const RefreshShellContext = createContext<() => Promise<void>>(async () => {});
const PaletteContext = createContext<() => void>(() => {});

export function useWorkspaces(): WorkspacesResponse | null {
  return useContext(WorkspacesContext);
}

export function useRefreshShell(): () => Promise<void> {
  return useContext(RefreshShellContext);
}

export function useOpenPalette(): () => void {
  return useContext(PaletteContext);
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


// Operators can never hold tenant memberships (enforced by a database trigger), so their
// workspace list is empty by invariant. The operator plane does not map /api/workspaces;
// skip the fetch instead of failing the shell on the MFA/passkey setup pages.
async function fetchWorkspacesFor(current: CurrentUserResponse): Promise<WorkspacesResponse> {
  if (current.isOperator) {
    return { tenants: [], totalAuthorizedEntities: 0, evaluatedAtUtc: new Date().toISOString() };
  }
  return fetchWorkspaces();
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
  const [paletteOpen, setPaletteOpen] = useState(false);
  const menuButtonRef = useRef<HTMLButtonElement | null>(null);
  const drawerCloseRef = useRef<HTMLButtonElement | null>(null);
  const scopeContainerRef = useRef<HTMLDivElement | null>(null);
  const scopeTriggerRef = useRef<HTMLButtonElement | null>(null);
  const searchTriggerRef = useRef<HTMLButtonElement | null>(null);

  const scopeNodesRef = useRef(new Set<HTMLElement>());
  const collectScopeNode = (node: HTMLElement | null) => {
    if (node) scopeNodesRef.current.add(node);
  };
  // outside-click close covers whichever container is visible
  useEffect(() => {
    if (!scopeMenuOpen) return;
    const onPointerDown = (event: MouseEvent) => {
      const target = event.target as Node;
      for (const node of scopeNodesRef.current) {
        if (node.isConnected && node.contains(target)) return;
      }
      setScopeMenuOpen(false);
    };
    window.addEventListener("mousedown", onPointerDown);
    return () => window.removeEventListener("mousedown", onPointerDown);
  }, [scopeMenuOpen]);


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

  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      const meta = event.metaKey || event.ctrlKey;
      if (meta && event.key.toLowerCase() === "k") {
        event.preventDefault();
        setPaletteOpen((prev) => !prev);
      }
      if (meta && event.key.toLowerCase() === "j") {
        const target = event.target as HTMLElement | null;
        if (target && /^(input|textarea|select)$/i.test(target.tagName)) return;
        event.preventDefault();
        window.dispatchEvent(new CustomEvent("athera.toggle-assistant"));
      }
    };
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, []);

  function toggleNavCollapsed() {
    setNavCollapsed((prev) => {
      const next = !prev;
      window.localStorage.setItem("athera.shell.navCollapsed", next ? "1" : "0");
      if (next) {
        document.documentElement.setAttribute("data-nav", "collapsed");
      } else {
        document.documentElement.removeAttribute("data-nav");
      }
      return next;
    });
  }

  const refreshShell = useCallback(async () => {
    const current = await fetchCurrentUser();
    if (!current) {
      routerRef.current.replace("/login");
      return;
    }

    const ws = await fetchWorkspacesFor(current);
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

        const ws = await fetchWorkspacesFor(current);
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
          scopeTriggerRef.current?.focus();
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
              className="inline-flex h-8 items-center gap-1.5 rounded-sm border border-ink bg-ink px-3 text-[13px] font-medium text-canvas shadow-primary hover:border-inkline hover:bg-inkline"
            >
              <RefreshCw className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
              <span>{t.shell.errorRetry}</span>
            </button>
            <Link
              href="/login"
              className="inline-flex h-8 items-center rounded-sm border border-line-strong bg-surface px-3 text-[13px] font-medium text-ink shadow-xs hover:bg-panel-hover active:bg-press"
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
          <div className="h-4 w-40 animate-pulse rounded-xs bg-hover" />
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

  const allNavItems = [...topNavItems, ...liveEntityModules];
  const navItemByKey = new Map(allNavItems.map((item) => [item.key, item]));
  const isProfile = pathname === "/profile";
  const activeNavItem = allNavItems.find((item) => item.active);
  const currentPageLabel = isProfile
    ? t.profile.title
    : (activeNavItem?.label ?? t.appName);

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

  const activeCrumbGroup = activeNavItem
    ? navGroups.find((group) => group.header && group.keys.includes(activeNavItem.key))?.header
    : undefined;

  const userInitials = user.displayName
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((word) => word[0])
    .join("")
    .toUpperCase();

  const isMacLike =
    typeof navigator !== "undefined" && /mac|iphone|ipad/i.test(navigator.platform ?? "");
  const kbdMod = isMacLike ? "\u2318" : "Ctrl+";

  function renderEntityRows(panelId: string) {
    if (!scopeMenuOpen || !workspaces || authorizedCount === 0) {
      return null;
    }
    return (
      <div
        id={panelId}
        data-scope-panel="true"
        role="region"
        aria-label={t.shell.entityMenuHeading}
        className="absolute left-0 top-full z-50 mt-1.5 max-h-[75vh] w-[320px] overflow-y-auto rounded-md border border-hairline bg-surface p-1 shadow-drawer"
      >
        <div className="px-2.5 pb-1 pt-1.5 text-xs font-medium text-pebble">
          {t.shell.entityMenuHeading}
        </div>
        <div className="space-y-1.5">
          {workspaces.tenants.map((tenant) => (
            <div key={tenant.tenantId}>
              <div className="px-2.5 pt-1 text-xs font-medium text-pebble">
                <span className="text-ink">{tenant.code}</span>
                {" · "}
                <span>{tenant.name}</span>
              </div>
              {tenant.entities.map((entity) => {
                const isSelected = activeScope?.entity.legalEntityId === entity.legalEntityId;
                return (
                  <Link
                    key={entity.legalEntityId}
                    href={`/w/${tenant.tenantId}/${entity.legalEntityId}`}
                    onClick={() => {
                      setScopeMenuOpen(false);
                      setMobileNavOpen(false);
                    }}
                    className={`flex min-h-8 items-center justify-between gap-2 rounded-xs px-2.5 py-1.5 text-xs ${
                      isSelected ? "bg-hover font-medium text-ink" : "text-ink hover:bg-hover"
                    }`}
                  >
                    <span className="min-w-0">
                      <span className="block font-medium tabular-nums">
                        {entity.code} · {entity.functionalCurrencyCode}
                      </span>
                      <span className="block truncate text-xs text-pebble">{entity.name}</span>
                    </span>
                    {isSelected ? (
                      <Check className="h-4 w-4 shrink-0 text-ink" strokeWidth={1.75} aria-hidden="true" />
                    ) : null}
                  </Link>
                );
              })}
            </div>
          ))}
        </div>
        <div className="mt-1.5 border-t border-hairline px-2.5 pt-2 text-xs leading-relaxed text-pebble">
          {t.shell.scopeBoundHint}
        </div>
        <div className="mt-1 pb-1">
          <Link
            href="/workspaces"
            onClick={() => {
              setScopeMenuOpen(false);
              setMobileNavOpen(false);
            }}
            className="flex min-h-8 items-center rounded-xs px-2.5 text-xs font-medium text-cobalt-deep hover:bg-hover"
          >
            <span>{t.shell.openDirectoryLink}</span>
          </Link>
        </div>
      </div>
    );
  }

  const railHide = "md:max-lg:hidden";
  const railCenter = "md:max-lg:justify-center md:max-lg:px-0";

  const entitySwitcherButton = (id: string, extraCls = "") =>
    authorizedCount > 0 ? (
      <button
        ref={id === "topbar" ? scopeTriggerRef : undefined}
        type="button"
        onClick={() => setScopeMenuOpen((prev) => !prev)}
        aria-expanded={scopeMenuOpen}
        aria-controls={id === "topbar" ? "scope-switcher-panel-desktop" : "scope-switcher-panel-drawer"}
        aria-label={t.shell.switchScopeLabel}
        className={`flex h-[30px] max-w-full items-center gap-2 rounded-sm px-1.5 text-left hover:bg-hover ${
          scopeMenuOpen ? "bg-hover" : ""
        } ${extraCls}`}
      >
        <span className="inline-flex h-5 w-5 shrink-0 items-center justify-center rounded-[5px] bg-inkline text-[9px] font-semibold text-canvas">
          {activeScope ? entityInitials(activeScope.entity.name) : <Building2 className="h-3 w-3" strokeWidth={1.75} aria-hidden="true" />}
        </span>
        <span className="truncate text-[13px] font-semibold text-ink">
          {activeScope ? activeScope.entity.name : `${t.shell.selectScope} (${authorizedCount})`}
        </span>
        <ChevronDown className="h-3.5 w-3.5 shrink-0 text-pebble" strokeWidth={1.75} aria-hidden="true" />
      </button>
    ) : (
      <span className="inline-flex items-center gap-1.5 rounded-full bg-warn-wash px-2 py-1 text-xs font-medium text-warn">
        <Building2 className="h-3.5 w-3.5 shrink-0" strokeWidth={1.75} aria-hidden="true" />
        <span className="truncate">{t.shell.scopeCompactBadge}</span>
      </span>
    );

  const searchTriggerButton = (
    <button
      ref={searchTriggerRef}
      type="button"
      onClick={() => setPaletteOpen(true)}
      aria-label={t.shell.search.label}
      title={t.shell.search.tooltip}
      className="ml-auto flex h-8 min-w-[150px] max-w-[380px] items-center gap-2 rounded-sm border border-line-strong bg-surface px-2.5 text-left text-[13px] text-faint shadow-xs hover:bg-panel-hover [@container(max-width:760px)]:min-w-0 [@container(max-width:760px)]:w-8 [@container(max-width:760px)]:justify-center [@container(max-width:760px)]:px-0"
    >
      <Search className="h-3.5 w-3.5 shrink-0 text-pebble" strokeWidth={1.75} aria-hidden="true" />
      <span className="min-w-0 flex-1 truncate [@container(max-width:760px)]:hidden">{t.shell.search.trigger}</span>
      <kbd aria-hidden="true" className="shrink-0 rounded-[4px] border border-hairline bg-canvas px-1 text-[10px] font-medium text-pebble [@container(max-width:760px)]:hidden">
        {kbdMod}K
      </kbd>
    </button>
  );

  const navContent = (
    <div className="min-h-0 flex-1 overflow-x-hidden overflow-y-auto px-3 py-2">
      <nav>
        {navGroups.map((group) => (
          <div key={group.keys.join("-")} className="mt-5 first:mt-1">
            {group.header ? (
              <p className={`relative overflow-hidden whitespace-nowrap px-2.5 pb-1 text-xs font-medium text-pebble ${railHide}`}>
                <span className="transition-opacity duration-150 delay-75 rail:opacity-0 rail:delay-0 motion-reduce:transition-none">
                  {group.header}
                </span>
                <span
                  aria-hidden="true"
                  className="pointer-events-none absolute left-1/2 top-[7px] h-px w-4 -translate-x-1/2 bg-silt opacity-0 transition-opacity duration-150 rail:opacity-100 motion-reduce:transition-none"
                />
              </p>
            ) : null}
            <div className="space-y-0.5">
              {group.keys.map((key) => {
                const item = navItemByKey.get(key);
                if (!item) return null;
                const Icon = item.icon;
                const locked = !item.href || ("permitted" in item && !item.permitted);
                const iconEl = (
                  <Icon
                    className={`h-4 w-4 shrink-0 ${item.active && !locked ? "text-ink" : ""}`}
                    strokeWidth={1.75}
                    aria-hidden="true"
                  />
                );
                if (!locked && item.href) {
                  return (
                    <Link
                      key={item.key}
                      href={item.href}
                      aria-current={item.active ? "page" : undefined}
                      onClick={() => setMobileNavOpen(false)}
                      title={item.label}
                      className={`flex h-[30px] items-center gap-2.5 overflow-hidden rounded-sm px-[9px] text-[13.5px] font-medium ${railCenter} ${
                        item.active
                          ? "border border-hairline bg-surface text-ink shadow-xs"
                          : "border border-transparent text-pebble hover:bg-hover hover:text-ink"
                      }`}
                    >
                      {iconEl}
                      <span className={`whitespace-nowrap leading-snug transition-opacity duration-150 delay-75 rail:opacity-0 rail:delay-0 motion-reduce:transition-none ${railHide}`}>{item.label}</span>
                    </Link>
                  );
                }
                return (
                  <button
                    key={item.key}
                    type="button"
                    disabled
                    title={t.shell.lockedSuffix}
                    className={`flex h-[30px] w-full cursor-not-allowed items-center gap-2.5 overflow-hidden rounded-sm px-2.5 text-left text-[13.5px] font-medium text-faint ${railCenter}`}
                  >
                    {iconEl}
                    <span className={`whitespace-nowrap leading-snug transition-opacity duration-150 delay-75 rail:opacity-0 rail:delay-0 motion-reduce:transition-none ${railHide}`}>{item.label}</span>
                    <Lock
                      className={`ml-auto h-3.5 w-3.5 shrink-0 text-faint ${railHide} transition-opacity rail:opacity-0`}
                      strokeWidth={1.75}
                      aria-hidden="true"
                    />
                    <span className="sr-only"> — {t.shell.lockedSuffix}</span>
                  </button>
                );
              })}
            </div>
          </div>
        ))}
      </nav>
    </div>
  );

  const sidebarFooter = (
    <div className="flex items-center gap-1 overflow-hidden p-2 rail:flex-col-reverse rail:items-start md:max-lg:flex-col">
      <Link
        href="/profile"
        aria-label={t.profile.title}
        aria-current={isProfile ? "page" : undefined}
        title={`${user.displayName} · ${user.email}`}
        onClick={() => {
          setMobileNavOpen(false);
          setScopeMenuOpen(false);
        }}
        className={`flex min-w-0 flex-1 items-center gap-2.5 overflow-hidden rounded-sm px-2 py-1.5 text-left hover:bg-hover ${
          isProfile ? "bg-hover" : ""
        } rail:w-full rail:flex-none md:max-lg:w-full md:max-lg:flex-none md:max-lg:justify-center md:max-lg:px-0`}
      >
        <span className="inline-flex h-7 w-7 shrink-0 items-center justify-center rounded-full bg-inkline text-[10px] font-semibold text-canvas">
          {userInitials}
        </span>
        <span className={`min-w-0 transition-opacity duration-150 delay-75 rail:opacity-0 rail:delay-0 motion-reduce:transition-none ${railHide}`}>
          <span className="block truncate text-[13px] font-semibold leading-tight text-ink">
            {user.displayName}
          </span>
          <span className="block truncate text-xs leading-tight text-pebble">{user.email}</span>
        </span>
      </Link>
      <Link
        href="/profile"
        aria-label={t.shell.settings}
        title={t.shell.settings}
        onClick={() => setMobileNavOpen(false)}
        className={`inline-flex h-8 w-8 shrink-0 items-center justify-center rounded-sm text-pebble hover:bg-hover hover:text-ink ${railHide} rail:hidden`}
      >
        <Settings className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
      </Link>
      <button
        type="button"
        onClick={(event) => {
          event.currentTarget.focus();
          setConfirmSignOut(true);
        }}
        disabled={signingOut}
        title={t.shell.signOut}
        className="inline-flex h-8 w-8 shrink-0 items-center justify-center rounded-sm text-pebble hover:bg-hover hover:text-ink disabled:opacity-60 rail:ml-1.5 rail:animate-[athera-fade-in_200ms_ease-out_120ms_both] motion-reduce:animate-none"
      >
        <LogOut className="h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
        <span className="sr-only">{signingOut ? t.shell.signingOut : t.shell.signOut}</span>
      </button>
    </div>
  );

  const lockup = (
    <Link
      href="/"
      aria-label="Athera"
      className="absolute left-3 right-[52px] top-1/2 inline-flex -translate-y-1/2 items-center overflow-hidden transition-[opacity,visibility] duration-150 delay-100 rail:invisible rail:opacity-0 rail:delay-0 md:max-lg:hidden motion-reduce:transition-none"
    >
      {/* eslint-disable-next-line @next/next/no-img-element */}
      <img src="/brand/athera-lockup.svg" alt="" width={132} height={28} className="h-[22px] w-auto dark:hidden" />
      {/* eslint-disable-next-line @next/next/no-img-element */}
      <img src="/brand/athera-lockup-night.svg" alt="" width={132} height={28} className="hidden h-[22px] w-auto dark:block" />
    </Link>
  );

  const railMark = (
    <Link
      href="/"
      aria-label="Athera"
      className="hidden shrink-0 items-center md:max-lg:inline-flex"
    >
      {/* eslint-disable-next-line @next/next/no-img-element */}
      <img src="/brand/athera-mark-small.svg" alt="" width={22} height={22} className="h-[22px] w-auto dark:hidden" />
      {/* eslint-disable-next-line @next/next/no-img-element */}
      <img src="/brand/athera-mark-small-night.svg" alt="" width={22} height={22} className="hidden h-[22px] w-auto dark:block" />
    </Link>
  );

  return (
    <RefreshShellContext.Provider value={refreshShell}>
      <SessionUserContext.Provider value={user}>
        <WorkspacesContext.Provider value={workspaces}>
          <PaletteContext.Provider value={() => setPaletteOpen(true)}>
          <AskAtheraProvider
            tenantId={activeScope?.tenant.tenantId ?? null}
            entityId={activeScope?.entity.legalEntityId ?? null}
            entityName={activeScope?.entity.name ?? ""}
            permissions={activeScope?.entity.permissions}
          >
          <div className="flex h-dvh overflow-hidden">
            <a
              href="#main-content"
              className="sr-only focus:not-sr-only focus:fixed focus:left-3 focus:top-3 focus:z-50 focus:rounded-sm focus:bg-ink focus:px-3 focus:py-2 focus:text-sm focus:font-medium focus:text-canvas"
            >
              {t.shell.skipToMain}
            </a>

            {mobileNavOpen ? (
              <div
                aria-hidden="true"
                onClick={() => setMobileNavOpen(false)}
                className="fixed inset-0 z-30 bg-night/32 dark:bg-night/70 md:hidden"
              />
            ) : null}

            <aside
              aria-label={t.shell.navTitle}
              className={`${
                mobileNavOpen
                  ? "fixed inset-y-0 left-0 z-40 flex w-[264px] overflow-y-auto bg-canvas shadow-drawer"
                  : "hidden"
              } flex-col md:flex md:h-dvh md:shrink-0 md:overflow-visible md:bg-transparent md:shadow-none md:max-lg:w-14 min-[1024px]:w-(--athera-rail) min-[1024px]:transition-[width] min-[1024px]:duration-[240ms] min-[1024px]:ease-[cubic-bezier(0.16,1,0.3,1)] motion-reduce:transition-none`}
            >
              <div className="relative flex h-12 shrink-0 items-center gap-2 overflow-hidden px-3 min-[1024px]:pr-[14px] md:max-lg:justify-center md:max-lg:px-0">
                {lockup}
                {railMark}
                <button
                  ref={drawerCloseRef}
                  type="button"
                  onClick={() => setMobileNavOpen(false)}
                  aria-label={t.shell.closeMenu}
                  className="ml-auto inline-flex h-8 w-8 items-center justify-center rounded-sm text-pebble hover:bg-hover hover:text-ink md:hidden"
                >
                  <X className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                </button>
                <button
                  type="button"
                  onClick={toggleNavCollapsed}
                  aria-label={navCollapsed ? t.shell.expandNav : t.shell.collapseNav}
                  title={navCollapsed ? t.shell.expandNav : t.shell.collapseNav}
                  className="ml-auto hidden h-8 w-8 items-center justify-center rounded-sm text-pebble hover:bg-hover hover:text-ink min-[1024px]:inline-flex"
                >
                  <PanelLeftClose className="h-4 w-4 rail:hidden" strokeWidth={1.75} aria-hidden="true" />
                  <PanelLeftOpen className="hidden h-4 w-4 rail:block" strokeWidth={1.75} aria-hidden="true" />
                </button>
              </div>

              <div ref={collectScopeNode} className="relative px-3 pb-2 md:hidden">
                {entitySwitcherButton("drawer", "w-full")}
                {renderEntityRows("scope-switcher-panel-drawer")}
                {authorizedCount === 0 ? (
                  <p className="px-1 pt-1.5 text-xs leading-relaxed text-pebble">{t.shell.scopeUnboundHint}</p>
                ) : null}
              </div>

              {navContent}
              {sidebarFooter}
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

            <div className="flex min-w-0 flex-1 gap-2 py-0 pr-0 md:py-2 md:pr-2">
              <div className="shell-panel flex min-w-0 flex-1 flex-col overflow-hidden border-hairline bg-surface max-md:border-0 md:rounded-lg md:border md:shadow-xs">
                <header className="flex h-[52px] shrink-0 items-center gap-2 border-b border-hairline px-3 md:hidden">
                  <button
                    ref={menuButtonRef}
                    type="button"
                    onClick={() => setMobileNavOpen((prev) => !prev)}
                    aria-label={mobileNavOpen ? t.shell.closeMenu : t.shell.openMenu}
                    aria-expanded={mobileNavOpen}
                    className="inline-flex h-9 w-9 items-center justify-center rounded-sm text-ink hover:bg-hover"
                  >
                    {mobileNavOpen ? (
                      <X className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                    ) : (
                      <Menu className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                    )}
                  </button>
                  {/* eslint-disable-next-line @next/next/no-img-element */}
                  <img src="/brand/athera-mark-small.svg" alt="" width={20} height={20} className="h-5 w-auto dark:hidden" />
                  {/* eslint-disable-next-line @next/next/no-img-element */}
                  <img src="/brand/athera-mark-small-night.svg" alt="" width={20} height={20} className="hidden h-5 w-auto dark:block" />
                  <span className="min-w-0 flex-1 truncate text-[13px] font-semibold text-ink">{currentPageLabel}</span>
                  <button
                    type="button"
                    onClick={() => setPaletteOpen(true)}
                    aria-label={t.shell.search.label}
                    className="inline-flex h-9 w-9 items-center justify-center rounded-sm text-pebble hover:bg-hover hover:text-ink"
                  >
                    <Search className="h-4 w-4" strokeWidth={1.75} aria-hidden="true" />
                  </button>
                  <AskAtheraButton compact />
                </header>

                <header className="hidden h-12 shrink-0 items-center gap-2 border-b border-hairline px-4 md:flex">
                  <div ref={collectScopeNode} className="relative flex min-w-0 items-center">
                    {entitySwitcherButton("topbar")}
                    {renderEntityRows("scope-switcher-panel-desktop")}
                  </div>
                  <nav aria-label={t.shell.breadcrumbLabel} className="min-w-0">
                    <ol className="flex items-center gap-1.5 text-[13px] text-pebble">
                      {activeCrumbGroup ? (
                        <>
                          <li aria-hidden="true" className="text-faint">
                            /
                          </li>
                          <li className="hidden truncate min-[1000px]:inline">{activeCrumbGroup}</li>
                        </>
                      ) : null}
                      <li aria-hidden="true" className="text-faint">
                        /
                      </li>
                      <li aria-current="page" className="truncate font-medium text-ink">
                        {currentPageLabel}
                      </li>
                    </ol>
                  </nav>
                  {searchTriggerButton}
                  <AskAtheraButton />
                </header>

                <main id="main-content" className="min-h-0 min-w-0 flex-1 overflow-y-auto">
                  <div className="mx-auto w-full min-w-0 max-w-[1120px] px-4 pb-14 pt-[22px] md:px-8 md:pb-16 md:pt-7">
                    {signOutError ? (
                      <div
                        role="alert"
                        className="mb-4 flex items-start gap-2.5 rounded-sm bg-danger-wash px-3.5 py-3 text-sm text-danger"
                      >
                        <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" strokeWidth={1.75} aria-hidden="true" />
                        <span>{signOutError}</span>
                      </div>
                    ) : null}
                    {children}
                  </div>
                </main>
              </div>

              <AskAtheraPanel />
            </div>

            <CommandPalette
              open={paletteOpen}
              onClose={() => {
                setPaletteOpen(false);
                window.setTimeout(() => searchTriggerRef.current?.focus(), 0);
              }}
              workspaces={workspaces}
              navItems={allNavItems}
              hints={{
                label: t.shell.search.label,
                placeholder: t.shell.search.trigger,
                groupPages: t.shell.search.groupPages,
                groupEntities: t.shell.search.groupEntities,
                empty: t.shell.search.empty,
                hints: t.shell.search.hints,
              }}
            />
          </div>
          </AskAtheraProvider>
          </PaletteContext.Provider>
        </WorkspacesContext.Provider>
      </SessionUserContext.Provider>
    </RefreshShellContext.Provider>
  );
}
