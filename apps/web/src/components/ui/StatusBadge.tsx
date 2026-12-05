import React from "react";

export type StatusTone = "ok" | "warn" | "danger" | "neutral";

const toneClasses: Record<StatusTone, string> = {
  ok: "bg-ok-wash text-ok",
  warn: "bg-warn-wash text-warn",
  danger: "bg-danger-wash text-danger",
  neutral: "bg-hover text-pebble",
};

export function StatusBadge({
  tone,
  label,
  className = "",
}: {
  tone: StatusTone;
  label: React.ReactNode;
  className?: string;
}) {
  return (
    <span
      className={`inline-flex h-[22px] items-center gap-1.5 rounded-full px-2 text-xs font-medium ${toneClasses[tone]} ${className}`}
    >
      <span aria-hidden="true" className="h-1.5 w-1.5 shrink-0 rounded-full bg-current" />
      <span>{label}</span>
    </span>
  );
}
