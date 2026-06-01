import type { Metadata } from "next";
import { AuthForm } from "@/features/auth/auth-form";

export const metadata: Metadata = {
  title: "Вхід",
  description: "Вхід до кабінету VolleyManager.",
};

export default function LoginPage() {
  return <AuthForm mode="login" />;
}
