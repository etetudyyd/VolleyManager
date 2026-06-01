import type { Metadata } from "next";
import { RegisterForm } from "@/features/auth/register/register-form";

export const metadata: Metadata = {
  title: "Реєстрація",
  description: "Створення облікового запису VolleyManager.",
};

export default function RegisterPage() {
  return <RegisterForm />;
}
