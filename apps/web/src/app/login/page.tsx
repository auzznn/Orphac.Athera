import { isOperatorPlane } from "@/lib/plane";
import LoginClient from "./LoginClient";

// One build serves both planes; the plane copy must resolve per request, not at prerender time.
export const dynamic = "force-dynamic";

export default function LoginPage() {
  return <LoginClient operatorPlane={isOperatorPlane()} />;
}
