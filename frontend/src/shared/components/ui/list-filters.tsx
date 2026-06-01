import { Search } from "lucide-react";
import type { PageQuery } from "@/shared/api/types";

type FilterOption = {
  label: string;
  value: string;
};

type ListFiltersProps = {
  action: string;
  query: PageQuery;
  searchPlaceholder: string;
  statusName?: string;
  statusOptions?: FilterOption[];
  sortOptions?: FilterOption[];
};

export function ListFilters({
  action,
  query,
  searchPlaceholder,
  statusName = "status",
  statusOptions = [],
  sortOptions = [],
}: ListFiltersProps) {
  const selectedStatus = statusName === "position" ? query.position : query.status;

  return (
    <form action={action} className="grid gap-2 md:grid-cols-[minmax(220px,1fr)_160px_160px_120px_auto]">
      <label className="relative">
        <span className="sr-only">Пошук</span>
        <Search className="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-muted-foreground" size={16} />
        <input
          className="focus-ring h-10 w-full rounded-md border border-border bg-surface px-9 text-sm"
          defaultValue={query.search}
          name="search"
          placeholder={searchPlaceholder}
        />
      </label>
      {statusOptions.length > 0 ? (
        <select className="focus-ring h-10 rounded-md border border-border bg-surface px-3 text-sm" defaultValue={selectedStatus ?? ""} name={statusName}>
          <option value="">Усі статуси</option>
          {statusOptions.map((option) => (
            <option key={option.value} value={option.value}>
              {option.label}
            </option>
          ))}
        </select>
      ) : (
        <span />
      )}
      <select className="focus-ring h-10 rounded-md border border-border bg-surface px-3 text-sm" defaultValue={query.sortBy ?? ""} name="sortBy">
        <option value="">Сортування</option>
        {sortOptions.map((option) => (
          <option key={option.value} value={option.value}>
            {option.label}
          </option>
        ))}
      </select>
      <select className="focus-ring h-10 rounded-md border border-border bg-surface px-3 text-sm" defaultValue={query.sortDirection ?? "asc"} name="sortDirection">
        <option value="asc">За зростанням</option>
        <option value="desc">За спаданням</option>
      </select>
      <input name="pageSize" type="hidden" value={query.pageSize ?? "10"} />
      <button className="focus-ring inline-flex h-10 items-center justify-center rounded-md bg-primary px-4 text-sm font-medium text-primary-foreground" type="submit">
        Застосувати
      </button>
    </form>
  );
}
