import { apiClient, unwrapEnvelope } from "@/shared/api/axios-instance";
import type { Envelope } from "@/shared/api/envelope";
import type { AuthResponse, AuthUser, LoginRequest, RegisterRequest, UpdateCurrentUserRequest } from "./types";

export async function login(request: LoginRequest) {
  const response = await apiClient.post<Envelope<AuthResponse>>("/auth/login", request);
  return unwrapEnvelope(response.data);
}

export async function register(request: RegisterRequest) {
  const response = await apiClient.post<Envelope<AuthResponse>>("/auth/register", request);
  return unwrapEnvelope(response.data);
}

export async function logout() {
  await apiClient.post("/auth/logout");
}

export async function getCurrentUser() {
  const response = await apiClient.get<Envelope<AuthUser>>("/auth/me");
  return unwrapEnvelope(response.data);
}

export async function updateCurrentUser(request: UpdateCurrentUserRequest) {
  const response = await apiClient.put<Envelope<AuthUser>>("/auth/me", request);
  return unwrapEnvelope(response.data);
}
