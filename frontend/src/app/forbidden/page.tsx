import type { Metadata } from "next";
import { ShieldAlert } from "lucide-react";

import { ButtonLink } from "@/shared/components/ui/button";

export const metadata: Metadata = {
  title: "Доступ заборонено",
};

export default function ForbiddenPage() {
  return (
    <div className="mx-auto flex min-h-[60vh] max-w-2xl items-center px-4 py-10 md:px-0">
      <section className="w-full rounded-lg border border-border bg-surface p-6 shadow-panel">
        <div className="flex flex-col gap-4 sm:flex-row sm:items-start">
          <div className="grid size-12 shrink-0 place-items-center rounded-md bg-danger/10 text-danger">
            <ShieldAlert aria-hidden className="size-6" />
          </div>
          <div className="min-w-0 space-y-3">
            <div>
              <h1 className="text-2xl font-semibold tracking-normal">Доступ заборонено</h1>
              <p className="mt-2 text-sm leading-6 text-muted-foreground">
                У вашого акаунта немає прав для перегляду цієї сторінки або виконання цієї дії.
              </p>
            </div>
            <div className="flex flex-wrap gap-2">
              <ButtonLink href="/" variant="outline">
                На головну
              </ButtonLink>
              <ButtonLink href="/login">
                Увійти іншим акаунтом
              </ButtonLink>
            </div>
          </div>
        </div>
      </section>
    </div>
  );
}
