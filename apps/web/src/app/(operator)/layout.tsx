import { cookies } from "next/headers";
import { sessionCookieName } from "@/lib/plane";
import { redirect } from "next/navigation";
import { OperatorShell } from "@/components/operator/OperatorShell";
import { StepUpDialog } from "@/components/StepUpDialog";

export const dynamic = "force-dynamic";

export default async function OperatorLayout({ children }: { children: React.ReactNode }) {
  const cookieStore = await cookies();
  if (!cookieStore.has(sessionCookieName())) {
    redirect("/login");
  }

  return <OperatorShell>{children}<StepUpDialog /></OperatorShell>;
}
