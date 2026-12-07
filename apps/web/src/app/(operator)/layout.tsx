import { cookies } from "next/headers";
import { redirect } from "next/navigation";
import { OperatorShell } from "@/components/operator/OperatorShell";

export const dynamic = "force-dynamic";

export default async function OperatorLayout({ children }: { children: React.ReactNode }) {
  const cookieStore = await cookies();
  if (!cookieStore.has("athera.session")) {
    redirect("/login");
  }

  return <OperatorShell>{children}</OperatorShell>;
}
