// S51: the runtime plane decides which session cookie this deployment carries.
export function isOperatorPlane(): boolean {
  return (process.env.ATHERA_PLANE ?? "customer").toLowerCase() === "operator";
}

export function sessionCookieName(): string {
  return isOperatorPlane() ? "athera.ops.session" : "athera.session";
}
