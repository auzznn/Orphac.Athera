import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { AppShell } from "@/components/AppShell";
import { StepUpDialog } from "@/components/StepUpDialog";

export const dynamic = "force-dynamic";

export default async function ShellLayout({ children }: { children: React.ReactNode }) {
  const cookieStore = await cookies();
  if (!cookieStore.has("athera.session")) {
    redirect("/login");
  }

  return <AppShell>{children}<StepUpDialog /></AppShell>;
}
