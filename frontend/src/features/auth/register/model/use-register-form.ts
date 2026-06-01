import { FormEvent, useState } from "react";
import { useRouter } from "next/navigation";
import { z } from "zod";

import { register } from "@/entities/auth/api";
import { EnvelopeError } from "@/shared/api/errors";

type RegisterFieldName = "email" | "password" | "firstName" | "lastName";
export type RegisterFieldErrors = Partial<Record<RegisterFieldName, string>>;

const PASSWORD_MIN_LENGTH = 8;
const NAME_MAX_LENGTH = 100;

const registerSchema = z.object({
  firstName: z.string().trim().min(1, "Введіть ім'я.").max(NAME_MAX_LENGTH, `Ім'я має бути не довше ${NAME_MAX_LENGTH} символів.`),
  lastName: z.string().trim().min(1, "Введіть прізвище.").max(NAME_MAX_LENGTH, `Прізвище має бути не довше ${NAME_MAX_LENGTH} символів.`),
  email: z.string().trim().email("Введіть коректний email."),
  password: z.string().min(PASSWORD_MIN_LENGTH, `Пароль має містити щонайменше ${PASSWORD_MIN_LENGTH} символів.`),
});

function getFieldErrors(error: z.ZodError): RegisterFieldErrors {
  const fieldErrors = error.flatten().fieldErrors;

  return {
    firstName: fieldErrors.firstName?.[0],
    lastName: fieldErrors.lastName?.[0],
    email: fieldErrors.email?.[0],
    password: fieldErrors.password?.[0],
  };
}

export function useRegisterForm() {
  const router = useRouter();
  const [firstName, setFirstName] = useState("");
  const [lastName, setLastName] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [fieldErrors, setFieldErrors] = useState<RegisterFieldErrors>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const isFormIncomplete =
    !firstName.trim() ||
    !lastName.trim() ||
    !email.trim() ||
    !password;

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFieldErrors({});
    setFormError(null);
    setIsSubmitting(true);

    try {
      const parsed = registerSchema.safeParse({
        firstName,
        lastName,
        email,
        password,
      });

      if (!parsed.success) {
        setFieldErrors(getFieldErrors(parsed.error));
        return;
      }

      await register(parsed.data);
      router.push("/login");
    } catch (caughtError) {
      setFormError(
        caughtError instanceof EnvelopeError
          ? caughtError.firstMessage
          : "Не вдалося створити акаунт.",
      );
    } finally {
      setIsSubmitting(false);
    }
  }

  return {
    values: {
      firstName,
      lastName,
      email,
      password,
    },
    setFirstName,
    setLastName,
    setEmail,
    setPassword,
    fieldErrors,
    formError,
    isSubmitting,
    isFormIncomplete,
    handleSubmit,
  };
}
