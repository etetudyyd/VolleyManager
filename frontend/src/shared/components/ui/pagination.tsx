import Link from "next/link";
import { ChevronLeft, ChevronRight } from "lucide-react";
import type { PageQuery, PaginationResponse } from "@/shared/api/types";
import { buildPageHref } from "@/shared/lib/search-params";

type PaginationProps<T> = {
  data: PaginationResponse<T>;
  pathname: string;
  query: PageQuery;
};

export function Pagination<T>({ data, pathname, query }: PaginationProps<T>) {
  const hasPrevious = data.page > 1;
  const hasNext = data.page < data.totalPages;
  const totalItems = data.totalItems ?? data.totalCount ?? data.items.length;

  return (
    <nav className="flex flex-col gap-3 border-t border-border px-4 py-3 text-sm text-muted-foreground md:flex-row md:items-center md:justify-between md:px-5">
      <span>
        Показано {data.items.length} з {totalItems}. Сторінка {data.page} з{" "}
        {Math.max(data.totalPages, 1)}
      </span>
      <div className="flex gap-2">
        <PageLink
          disabled={!hasPrevious}
          href={buildPageHref(pathname, query, data.page - 1)}
          label="Попередня"
          icon={<ChevronLeft aria-hidden size={16} />}
        />
        <PageLink
          disabled={!hasNext}
          href={buildPageHref(pathname, query, data.page + 1)}
          label="Наступна"
          icon={<ChevronRight aria-hidden size={16} />}
          iconAfter
        />
      </div>
    </nav>
  );
}

function PageLink({
  disabled,
  href,
  label,
  icon,
  iconAfter,
}: {
  disabled: boolean;
  href: string;
  label: string;
  icon: React.ReactNode;
  iconAfter?: boolean;
}) {
  const className =
    "focus-ring inline-flex h-9 items-center gap-1 rounded-md border border-border px-3 font-medium text-foreground";

  if (disabled) {
    return (
      <span className={`${className} cursor-not-allowed opacity-45`}>
        {!iconAfter ? icon : null}
        {label}
        {iconAfter ? icon : null}
      </span>
    );
  }

  return (
    <Link className={`${className} bg-surface hover:bg-muted`} href={href}>
      {!iconAfter ? icon : null}
      {label}
      {iconAfter ? icon : null}
    </Link>
  );
}
