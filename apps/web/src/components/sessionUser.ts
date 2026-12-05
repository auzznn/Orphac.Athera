"use client";

import { createContext, useContext } from "react";
import type { CurrentUserResponse } from "@/lib/api/client";

export const SessionUserContext = createContext<CurrentUserResponse | null>(null);

export function useSessionUser(): CurrentUserResponse {
  const user = useContext(SessionUserContext);
  if (!user) {
    throw new Error("useSessionUser must be used inside authenticated AppShell");
  }
  return user;
}
