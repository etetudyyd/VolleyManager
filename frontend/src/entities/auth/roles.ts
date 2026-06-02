import type { AuthUser } from "./types";

export const roles = {
  admin: "Admin",
  user: "User",
} as const;

export function hasRole(user: AuthUser | null | undefined, role: string) {
  return Boolean(user?.roles?.includes(role));
}

export function isAdmin(user: AuthUser | null | undefined) {
  return hasRole(user, roles.admin);
}

export function isAuthenticated(user: AuthUser | null | undefined) {
  return Boolean(user);
}
