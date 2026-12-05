"use client";

import React, { useEffect, useMemo, useRef, useState } from "react";
import { useRouter } from "next/navigation";
import { ChevronRight, Search } from "lucide-react";
import type { WorkspacesResponse } from "@/lib/api/client";
import { entityInitials } from "@/lib/entityInitials";

type NavItem = {
  key: string;
  href: string | null;
  label: string;
  active: boolean;
  permitted?: boolean;
};

type Entry = {
  id: string;
  group: "pages" | "entities";
  label: string;
  hint?: string;
  href: string;
};

export function CommandPalette({
  open,
  onClose,
  workspaces,
  navItems,
  hints,
}: {
  open: boolean;
  onClose: () => void;
  workspaces: WorkspacesResponse | null;
  navItems: NavItem[];
  hints: {
    label: string;
    placeholder: string;
    groupPages: string;
    groupEntities: string;
    empty: string;
    hints: string;
  };
}) {
  const router = useRouter();
  const [query, setQuery] = useState("");
  const [selected, setSelected] = useState(0);
  const inputRef = useRef<HTMLInputElement | null>(null);
  const listRef = useRef<HTMLDivElement | null>(null);
  const panelRef = useRef<HTMLDivElement | null>(null);

  const entries = useMemo<Entry[]>(() => {
    const pages: Entry[] = navItems
      .filter((item) => item.href && (item.permitted === undefined || item.permitted))
      .map((item) => ({
        id: `page-${item.key}`,
        group: "pages" as const,
        label: item.label,
        href: item.href as string,
      }));
    const entities: Entry[] = [];
    if (workspaces) {
      for (const tenant of workspaces.tenants) {
        for (const entity of tenant.entities) {
          entities.push({
            id: `entity-${entity.legalEntityId}`,
            group: "entities",
            label: entity.name,
            hint: `${tenant.code} · ${entity.code} · ${entity.functionalCurrencyCode}`,
            href: `/w/${tenant.tenantId}/${entity.legalEntityId}`,
          });
        }
      }
    }
    return [...pages, ...entities];
  }, [navItems, workspaces]);

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    if (!q) return entries;
    return entries.filter(
      (entry) =>
        entry.label.toLowerCase().includes(q) || (entry.hint ?? "").toLowerCase().includes(q),
    );
  }, [entries, query]);

  useEffect(() => {
    if (!open) return;
    // eslint-disable-next-line react-hooks/set-state-in-effect -- reset transient search state when the palette opens
    setQuery("");
     
    setSelected(0);
    const id = window.setTimeout(() => inputRef.current?.focus(), 0);
    return () => window.clearTimeout(id);
  }, [open]);

  useEffect(() => {
    if (!open) return;
    const node = listRef.current?.querySelector<HTMLElement>('[aria-selected="true"]');
    node?.scrollIntoView?.({ block: "nearest" });
  }, [selected, open]);

  useEffect(() => {
    if (!open) return;
    const onKey = (event: KeyboardEvent) => {
      if (event.key === "Escape") {
        event.preventDefault();
        event.stopPropagation();
        onClose();
        return;
      }
      if (event.key !== "Tab" || !panelRef.current) return;
      const focusables = Array.from(
        panelRef.current.querySelectorAll<HTMLElement>("input,button:not([disabled]),a[href]"),
      ).filter((el) => el.offsetParent !== null);
      if (focusables.length === 0) return;
      const first = focusables[0];
      const last = focusables[focusables.length - 1];
      if (event.shiftKey && document.activeElement === first) {
        event.preventDefault();
        last.focus();
      } else if (!event.shiftKey && document.activeElement === last) {
        event.preventDefault();
        first.focus();
      }
    };
    document.addEventListener("keydown", onKey, true);
    return () => document.removeEventListener("keydown", onKey, true);
  }, [open, onClose]);

  if (!open) return null;

  function go(entry: Entry) {
    onClose();
    router.push(entry.href);
  }

  function onInputKey(event: React.KeyboardEvent) {
    if (event.key === "ArrowDown") {
      event.preventDefault();
      setSelected((prev) => Math.min(prev + 1, filtered.length - 1));
    } else if (event.key === "ArrowUp") {
      event.preventDefault();
      setSelected((prev) => Math.max(prev - 1, 0));
    } else if (event.key === "Enter") {
      event.preventDefault();
      const entry = filtered[selected];
      if (entry) go(entry);
    }
  }

  let pageIndex = -1;

  return (
    <div className="fixed inset-0 z-50" role="presentation">
      <div aria-hidden="true" onClick={onClose} className="absolute inset-0 bg-ink/24 dark:bg-night/70" />
      <div className="absolute inset-x-0 top-[12vh] flex justify-center px-3">
        <div
          ref={panelRef}
          role="dialog"
          aria-modal="true"
          aria-label={hints.label}
          className="cmdk-enter w-full max-w-[560px] overflow-hidden rounded-lg border border-hairline bg-surface shadow-drawer"
        >
          <div className="flex h-12 items-center gap-2.5 border-b border-hairline px-3.5">
            <Search className="h-4 w-4 shrink-0 text-pebble" strokeWidth={1.75} aria-hidden="true" />
            <input
              ref={inputRef}
              type="text"
              value={query}
              onChange={(event) => { setQuery(event.target.value); setSelected(0); }}
              onKeyDown={onInputKey}
              placeholder={hints.placeholder}
              aria-label={hints.label}
              role="combobox"
              aria-expanded="true"
              aria-controls="cmdk-list"
              aria-activedescendant={filtered[selected] ? `cmdk-option-${filtered[selected].id}` : undefined}
              className="min-w-0 flex-1 bg-transparent text-sm text-ink outline-none placeholder:text-faint"
            />
          </div>
          <div ref={listRef} role="listbox" id="cmdk-list" aria-label={hints.label} className="max-h-[46vh] overflow-y-auto p-1.5">
            {filtered.length === 0 ? (
              <p className="px-3 py-6 text-center text-[13px] text-pebble">{hints.empty}</p>
            ) : (
              (["pages", "entities"] as const).map((group) => {
                const rows = filtered.filter((entry) => entry.group === group);
                if (rows.length === 0) return null;
                return (
                  <div key={group}>
                    <p className="px-2.5 pb-1 pt-2 text-xs font-medium text-pebble">
                      {group === "pages" ? hints.groupPages : hints.groupEntities}
                    </p>
                    {rows.map((entry) => {
                      pageIndex = filtered.indexOf(entry);
                      const index = pageIndex;
                      const isSelected = index === selected;
                      return (
                        <button
                          key={entry.id}
                          type="button"
                          role="option"
                          id={`cmdk-option-${entry.id}`}
                          aria-selected={isSelected}
                          onMouseEnter={() => setSelected(index)}
                          onClick={() => go(entry)}
                          className={`flex h-9 w-full items-center gap-2.5 rounded-sm px-2.5 text-left text-[13px] ${
                            isSelected ? "bg-hover text-ink" : "text-ink"
                          }`}
                        >
                          {entry.group === "entities" ? (
                            <span className="inline-flex h-5 w-5 shrink-0 items-center justify-center rounded-[5px] bg-inkline text-[9px] font-semibold text-canvas">
                              {entityInitials(entry.label)}
                            </span>
                          ) : (
                            <ChevronRight className="h-3.5 w-3.5 shrink-0 text-pebble" strokeWidth={1.75} aria-hidden="true" />
                          )}
                          <span className="min-w-0 flex-1 truncate font-medium">{entry.label}</span>
                          {entry.hint ? (
                            <span className="shrink-0 text-xs text-pebble tabular-nums">{entry.hint}</span>
                          ) : null}
                        </button>
                      );
                    })}
                  </div>
                );
              })
            )}
          </div>
          <div className="border-t border-hairline px-3.5 py-2 text-xs text-pebble">{hints.hints}</div>
        </div>
      </div>
    </div>
  );
}
