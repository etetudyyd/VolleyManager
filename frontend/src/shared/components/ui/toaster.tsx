"use client";

import * as React from "react";
import { AlertCircle, CheckCircle2, Info, X } from "lucide-react";

import { Button } from "@/shared/components/ui/button";
import { cn } from "@/shared/lib/utils";

type ToastVariant = "success" | "error" | "info";

type Toast = {
  id: string;
  title: string;
  description?: string;
  variant: ToastVariant;
};

type ToastInput = Omit<Toast, "id" | "variant"> & {
  variant?: ToastVariant;
};

type ToastContextValue = {
  showToast: (toast: ToastInput) => void;
};

const ToastContext = React.createContext<ToastContextValue | null>(null);

const TOAST_TIMEOUT_MS = 5000;

export function ToasterProvider({ children }: { children: React.ReactNode }) {
  const [toasts, setToasts] = React.useState<Toast[]>([]);

  const dismissToast = React.useCallback((id: string) => {
    setToasts((items) => items.filter((toast) => toast.id !== id));
  }, []);

  const showToast = React.useCallback((toast: ToastInput) => {
    const id = crypto.randomUUID();
    setToasts((items) => [
      ...items,
      {
        id,
        title: toast.title,
        description: toast.description,
        variant: toast.variant ?? "info",
      },
    ]);

    window.setTimeout(() => dismissToast(id), TOAST_TIMEOUT_MS);
  }, [dismissToast]);

  return (
    <ToastContext.Provider value={{ showToast }}>
      {children}
      <div className="pointer-events-none fixed left-1/2 top-4 z-[2147483647] grid w-[min(420px,calc(100vw-2rem))] -translate-x-1/2 gap-2">
        {toasts.map((toast) => (
          <ToastItem key={toast.id} toast={toast} onDismiss={() => dismissToast(toast.id)} />
        ))}
      </div>
    </ToastContext.Provider>
  );
}

export function useToast() {
  const context = React.useContext(ToastContext);
  if (!context) {
    throw new Error("useToast must be used within ToasterProvider.");
  }

  return context;
}

function ToastItem({ toast, onDismiss }: { toast: Toast; onDismiss: () => void }) {
  const Icon = toast.variant === "success" ? CheckCircle2 : toast.variant === "error" ? AlertCircle : Info;

  return (
    <div
      className={cn(
        "pointer-events-auto flex items-start gap-3 rounded-md border bg-card p-3 text-sm shadow-lg",
        toast.variant === "success" && "border-success/30",
        toast.variant === "error" && "border-danger/30",
      )}
      role={toast.variant === "error" ? "alert" : "status"}
    >
      <Icon
        className={cn(
          "mt-0.5 size-4 shrink-0",
          toast.variant === "success" && "text-success",
          toast.variant === "error" && "text-danger",
          toast.variant === "info" && "text-muted-foreground",
        )}
        aria-hidden
      />
      <div className="min-w-0 flex-1">
        <p className="font-medium text-foreground">{toast.title}</p>
        {toast.description ? <p className="mt-1 text-muted-foreground">{toast.description}</p> : null}
      </div>
      <Button className="size-7 shrink-0" onClick={onDismiss} size="icon" type="button" variant="ghost">
        <X aria-hidden className="size-4" />
        <span className="sr-only">Закрити повідомлення</span>
      </Button>
    </div>
  );
}
