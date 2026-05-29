import type { ReactNode } from "react";

type TableShellProps = {
  title: string;
  description?: string;
  actions?: ReactNode;
  children: ReactNode;
};

export function TableShell({ title, description, actions, children }: TableShellProps) {
  return (
    <section className="border-y border-border bg-surface shadow-panel md:border md:rounded-lg">
      <div className="flex flex-col gap-3 border-b border-border px-4 py-4 md:flex-row md:items-center md:justify-between md:px-5">
        <div>
          <h1 className="text-xl font-semibold tracking-normal">{title}</h1>
          {description ? <p className="mt-1 text-sm text-muted-foreground">{description}</p> : null}
        </div>
        {actions ? <div className="flex flex-wrap gap-2">{actions}</div> : null}
      </div>
      <div className="overflow-x-auto">{children}</div>
    </section>
  );
}
