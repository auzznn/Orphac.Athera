"use client";

import { useEffect, useState } from "react";
import { fetchCurrentUser } from "@/lib/api/client";

export function useOperatorRole(): string | null | undefined {
  const [role, setRole] = useState<string | null | undefined>(undefined);
  useEffect(() => {
    let active = true;
    fetchCurrentUser()
      .then((user) => {
        if (active) setRole((user as { operatorRole?: string | null } | null)?.operatorRole ?? null);
      })
      .catch(() => {
        if (active) setRole(null);
      });
    return () => {
      active = false;
    };
  }, []);
  return role;
}
