"use client";

import { FormEvent, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { Loader2, LogIn, UserPlus } from "lucide-react";
import { z } from "zod";

import { login, register } from "@/entities/auth/api";
import { EnvelopeError, getUserFacingErrorMessage } from "@/shared/api/errors";
import { Button } from "@/shared/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/shared/components/ui/card";
import { Input } from "@/shared/components/ui/input";
import { useToast } from "@/shared/components/ui/toaster";

type AuthFormMode = "login" | "register";
type AuthFieldName = "email" | "password" | "firstName" | "lastName";
type AuthFieldErrors = Partial<Record<AuthFieldName, string>>;
type LoginAttemptInfo = {
  remainingAttempts?: number;
  lockoutEndsAt?: string;
};

const PASSWORD_MIN_LENGTH = 8;
const NAME_MAX_LENGTH = 100;

const loginSchema = z.object({
  email: z.string().trim().email("Введіть коректний email."),
  password: z.string().min(PASSWORD_MIN_LENGTH, `Пароль має містити щонайменше ${PASSWORD_MIN_LENGTH} символів.`),
});

const registerSchema = loginSchema.extend({
  firstName: z.string().trim().min(1, "Введіть ім'я.").max(NAME_MAX_LENGTH, `Ім'я має бути не довше ${NAME_MAX_LENGTH} символів.`),
  lastName: z.string().trim().min(1, "Введіть прізвище.").max(NAME_MAX_LENGTH, `Прізвище має бути не довше ${NAME_MAX_LENGTH} символів.`),
});

function getAuthFieldErrors(error: z.ZodError): AuthFieldErrors {
  const fieldErrors = error.flatten().fieldErrors;

  return {
    email: fieldErrors.email?.[0],
    password: fieldErrors.password?.[0],
    firstName: fieldErrors.firstName?.[0],
    lastName: fieldErrors.lastName?.[0],
  };
}

function getLoginAttemptInfo(error: EnvelopeError): LoginAttemptInfo {
  const info: LoginAttemptInfo = {};

  for (const message of error.messages) {
    if (message.invalidField === "remainingAttempts") {
      const match = message.message.match(/\d+/);
      info.remainingAttempts = match ? Number(match[0]) : undefined;
    }

    if (message.invalidField === "lockoutEndsAt") {
      const match = message.message.match(/\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}(?:\.\d+)?(?:Z|[+-]\d{2}:\d{2})?/);
      info.lockoutEndsAt = match?.[0];
    }
  }

  return info;
}

function formatLockoutTime(value?: string) {
  if (!value) {
    return null;
  }

  const date = new Date(value);

  if (Number.isNaN(date.getTime())) {
    return null;
  }

  return new Intl.DateTimeFormat("uk-UA", {
    timeZone: "Europe/Kyiv",
    hour: "2-digit",
    minute: "2-digit",
    day: "2-digit",
    month: "2-digit",
    year: "numeric",
  }).format(date);
}

function FieldError({ message }: { message?: string }) {
  return message ? <p className="text-xs text-destructive">{message}</p> : null;
}

export function AuthForm({ mode }: { mode: AuthFormMode }) {
  const router = useRouter();
  const { showToast } = useToast();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [firstName, setFirstName] = useState("");
  const [lastName, setLastName] = useState("");
  const [formError, setFormError] = useState<string | null>(null);
  const [attemptInfo, setAttemptInfo] = useState<LoginAttemptInfo>({});
  const [fieldErrors, setFieldErrors] = useState<AuthFieldErrors>({});
  const [isSubmitting, setIsSubmitting] = useState(false);

  const isRegister = mode === "register";
  const isFormIncomplete = isRegister
    ? !email.trim() || !password || !firstName.trim() || !lastName.trim()
    : !email.trim() || !password;
  const lockoutTime = formatLockoutTime(attemptInfo.lockoutEndsAt);

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFormError(null);
    setAttemptInfo({});
    setFieldErrors({});
    setIsSubmitting(true);

    try {
      if (isRegister) {
        const parsed = registerSchema.safeParse({ email, password, firstName, lastName });

        if (!parsed.success) {
          setFieldErrors(getAuthFieldErrors(parsed.error));
          return;
        }

        await register(parsed.data);
        showToast({
          title: "Акаунт створено",
          description: "Тепер можна увійти в систему.",
          variant: "success",
        });
        router.push("/login");
      } else {
        const parsed = loginSchema.safeParse({ email, password });

        if (!parsed.success) {
          setFieldErrors(getAuthFieldErrors(parsed.error));
          return;
        }

        await login(parsed.data);
        showToast({
          title: "Вхід виконано",
          description: "Профіль завантажується.",
          variant: "success",
        });
        router.push("/profile");
        router.refresh();
      }
    } catch (caughtError) {
      if (caughtError instanceof EnvelopeError) {
        const message = isRegister
          ? getUserFacingErrorMessage(caughtError, "Не вдалося створити акаунт.")
          : "Невірний email або пароль.";

        setFormError(message);
        showToast({
          title: isRegister ? "Не вдалося створити акаунт" : "Не вдалося увійти",
          description: message,
          variant: "error",
        });

        if (!isRegister) {
          setAttemptInfo(getLoginAttemptInfo(caughtError));
        }

        return;
      }

      const message = isRegister
        ? getUserFacingErrorMessage(caughtError, "Не вдалося створити акаунт.")
        : "Невірний email або пароль.";

      setFormError(message);
      showToast({
        title: isRegister ? "Не вдалося створити акаунт" : "Не вдалося увійти",
        description: message,
        variant: "error",
      });
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <div className="mx-auto flex min-h-[calc(100vh-7rem)] w-full max-w-md items-center px-4 py-8">
      <Card className="w-full">
        <CardHeader>
          <CardTitle>{isRegister ? "Реєстрація" : "Вхід"}</CardTitle>
          <CardDescription>
            {isRegister
              ? "Створіть обліковий запис, а потім увійдіть."
              : "Увійдіть, щоб перейти до профілю."}
          </CardDescription>
        </CardHeader>
        <CardContent>
          <form className="space-y-4" noValidate onSubmit={handleSubmit}>
            {isRegister ? (
              <div className="grid gap-3 sm:grid-cols-2">
                <label className="grid gap-1">
                  <Input aria-invalid={Boolean(fieldErrors.firstName)} autoComplete="given-name" disabled={isSubmitting} onChange={(event) => setFirstName(event.target.value)} placeholder="Ім'я" value={firstName} />
                  <FieldError message={fieldErrors.firstName} />
                </label>
                <label className="grid gap-1">
                  <Input aria-invalid={Boolean(fieldErrors.lastName)} autoComplete="family-name" disabled={isSubmitting} onChange={(event) => setLastName(event.target.value)} placeholder="Прізвище" value={lastName} />
                  <FieldError message={fieldErrors.lastName} />
                </label>
              </div>
            ) : null}
            <label className="grid gap-1">
              <Input aria-invalid={Boolean(fieldErrors.email)} autoComplete="email" disabled={isSubmitting} onChange={(event) => setEmail(event.target.value)} placeholder="Email" type="email" value={email} />
              <FieldError message={fieldErrors.email} />
            </label>
            <label className="grid gap-1">
              <Input aria-invalid={Boolean(fieldErrors.password)} autoComplete={isRegister ? "new-password" : "current-password"} disabled={isSubmitting} onChange={(event) => setPassword(event.target.value)} placeholder="Пароль" type="password" value={password} />
              <FieldError message={fieldErrors.password} />
            </label>
            {formError ? (
              <div className="rounded-md border border-destructive/30 bg-destructive/10 p-3 text-sm text-destructive">
                <p>{formError}</p>
                {!isRegister && attemptInfo.remainingAttempts !== undefined ? (
                  <p className="mt-1">Залишилось спроб: {attemptInfo.remainingAttempts}</p>
                ) : null}
                {!isRegister && lockoutTime ? (
                  <p className="mt-1">Блокування діє до: {lockoutTime}</p>
                ) : null}
              </div>
            ) : null}
            <Button className="w-full" disabled={isSubmitting || isFormIncomplete} type="submit">
              {isSubmitting ? <Loader2 className="animate-spin" aria-hidden size={16} /> : isRegister ? <UserPlus aria-hidden size={16} /> : <LogIn aria-hidden size={16} />}
              {isRegister ? "Зареєструватися" : "Увійти"}
            </Button>
            {!isRegister ? (
              <p className="text-center text-sm text-muted-foreground">
                Немає акаунта?{" "}
                <Link className="font-medium text-foreground underline-offset-4 hover:underline" href="/register">
                  Зареєструватися
                </Link>
              </p>
            ) : null}
          </form>
        </CardContent>
      </Card>
    </div>
  );
}
