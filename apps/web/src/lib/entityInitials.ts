const LEGAL_FORM_TOKENS = new Set(["pt", "pt.", "cv", "ud", "tbk", "tbk."]);

export function entityInitials(name: string): string {
  const words = name
    .split(/\s+/)
    .filter(Boolean)
    .filter((word) => !LEGAL_FORM_TOKENS.has(word.toLowerCase()))
    .filter((word) => /^[\p{L}\p{N}]/u.test(word));
  return words
    .slice(0, 2)
    .map((word) => word[0])
    .join("")
    .toUpperCase();
}
