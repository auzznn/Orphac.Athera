export function AtheraPoint({
  size = "md",
  breathing = false,
  className = "",
}: {
  size?: "md" | "sm";
  breathing?: boolean;
  className?: string;
}) {
  const dims = size === "sm" ? "h-1.5 w-1.5" : "h-2 w-2";
  const halo = size === "sm" ? "shadow-[0_0_0_2px_var(--cobalt-wash)]" : "shadow-[0_0_0_3px_var(--cobalt-wash)]";
  return (
    <span
      aria-hidden="true"
      className={`inline-block shrink-0 rounded-full bg-cobalt ${dims} ${halo} ${
        breathing ? "athera-point-breathing" : ""
      } ${className}`}
    />
  );
}
