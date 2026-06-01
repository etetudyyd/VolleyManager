"use client";

import Link from "next/link";
import { Loader2, UserPlus } from "lucide-react";

import { Button } from "@/shared/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/shared/components/ui/card";
import { Input } from "@/shared/components/ui/input";
import { useRegisterForm } from "./model/use-register-form";

function FieldError({ message }: { message?: string }) {
  return message ? <p className="text-xs text-destructive">{message}</p> : null;
}

export function RegisterForm() {
  const {
    values,
    setFirstName,
    setLastName,
    setEmail,
    setPassword,
    fieldErrors,
    formError,
    isSubmitting,
    isFormIncomplete,
    handleSubmit,
  } = useRegisterForm();

  return (
    <div className="mx-auto flex min-h-[calc(100vh-7rem)] w-full max-w-md items-center px-4 py-8">
      <Card className="w-full">
        <CardHeader>
          <CardTitle>Реєстрація</CardTitle>
          <CardDescription>
            Створіть обліковий запис, а потім увійдіть у профіль.
          </CardDescription>
        </CardHeader>
        <CardContent>
          <form className="space-y-4" noValidate onSubmit={handleSubmit}>
            <div className="grid gap-3 sm:grid-cols-2">
              <label className="grid gap-1">
                <Input
                  aria-invalid={Boolean(fieldErrors.firstName)}
                  autoComplete="given-name"
                  disabled={isSubmitting}
                  onChange={(event) => setFirstName(event.target.value)}
                  placeholder="Ім'я"
                  value={values.firstName}
                />
                <FieldError message={fieldErrors.firstName} />
              </label>
              <label className="grid gap-1">
                <Input
                  aria-invalid={Boolean(fieldErrors.lastName)}
                  autoComplete="family-name"
                  disabled={isSubmitting}
                  onChange={(event) => setLastName(event.target.value)}
                  placeholder="Прізвище"
                  value={values.lastName}
                />
                <FieldError message={fieldErrors.lastName} />
              </label>
            </div>
            <label className="grid gap-1">
              <Input
                aria-invalid={Boolean(fieldErrors.email)}
                autoComplete="email"
                disabled={isSubmitting}
                onChange={(event) => setEmail(event.target.value)}
                placeholder="Email"
                type="email"
                value={values.email}
              />
              <FieldError message={fieldErrors.email} />
            </label>
            <label className="grid gap-1">
              <Input
                aria-invalid={Boolean(fieldErrors.password)}
                autoComplete="new-password"
                disabled={isSubmitting}
                onChange={(event) => setPassword(event.target.value)}
                placeholder="Пароль"
                type="password"
                value={values.password}
              />
              <FieldError message={fieldErrors.password} />
            </label>
            {formError ? <p className="text-sm text-destructive">{formError}</p> : null}
            <Button className="w-full" disabled={isSubmitting || isFormIncomplete} type="submit">
              {isSubmitting ? <Loader2 aria-hidden className="animate-spin" size={16} /> : <UserPlus aria-hidden size={16} />}
              Зареєструватися
            </Button>
            <p className="text-center text-sm text-muted-foreground">
              Вже маєте акаунт?{" "}
              <Link className="font-medium text-foreground underline-offset-4 hover:underline" href="/login">
                Увійти
              </Link>
            </p>
          </form>
        </CardContent>
      </Card>
    </div>
  );
}
