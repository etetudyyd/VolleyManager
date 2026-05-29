import Link from "next/link";
import { ArrowUpRight } from "lucide-react";
import type { PageQuery, PaginationResponse, TournamentListItem } from "@/shared/api/types";
import { formatDate } from "@/shared/lib/format";
import { EmptyState } from "@/shared/ui/empty-state";
import { ListFilters } from "@/shared/ui/list-filters";
import { Pagination } from "@/shared/ui/pagination";
import { StatusBadge } from "@/shared/ui/status-badge";
import { TableShell } from "@/shared/ui/table-shell";

const STATUS_OPTIONS = [
  { label: "Чернетка", value: "Draft" },
  { label: "Реєстрація", value: "RegistrationOpen" },
  { label: "Триває", value: "InProgress" },
  { label: "Завершено", value: "Completed" },
  { label: "Архів", value: "Archived" },
];

const SORT_OPTIONS = [
  { label: "Дата старту", value: "startsAt" },
  { label: "Назва", value: "title" },
  { label: "Статус", value: "status" },
];

export function TournamentsTable({
  data,
  query,
}: {
  data: PaginationResponse<TournamentListItem>;
  query: PageQuery;
}) {
  return (
    <TableShell
      title="Турніри"
      description="Перегляд публічних і службових турнірів з фільтрами та пагінацією."
      actions={
        <ListFilters
          action="/tournaments"
          query={query}
          searchPlaceholder="Пошук за назвою або slug"
          sortOptions={SORT_OPTIONS}
          statusOptions={STATUS_OPTIONS}
        />
      }
    >
      {data.items.length === 0 ? (
        <EmptyState title="Турніри не знайдено" description="Змініть фільтри або засійте демо-дані через Scalar." />
      ) : (
        <table className="w-full min-w-[760px] text-left text-sm">
          <thead className="border-b border-border bg-muted text-xs uppercase text-muted-foreground">
            <tr>
              <th className="px-4 py-3 font-semibold">Назва</th>
              <th className="px-4 py-3 font-semibold">Slug</th>
              <th className="px-4 py-3 font-semibold">Статус</th>
              <th className="px-4 py-3 font-semibold">Дати</th>
              <th className="px-4 py-3 text-right font-semibold">Команд</th>
              <th className="px-4 py-3" />
            </tr>
          </thead>
          <tbody className="divide-y divide-border">
            {data.items.map((tournament) => (
              <tr className="hover:bg-muted/60" key={tournament.id}>
                <td className="px-4 py-3 font-medium">{tournament.title}</td>
                <td className="px-4 py-3 font-mono text-xs text-muted-foreground">{tournament.slug}</td>
                <td className="px-4 py-3">
                  <StatusBadge status={tournament.status} />
                </td>
                <td className="px-4 py-3 text-muted-foreground">
                  {formatDate(tournament.startsAt)} - {formatDate(tournament.endsAt)}
                </td>
                <td className="px-4 py-3 text-right">{tournament.maxTeams}</td>
                <td className="px-4 py-3 text-right">
                  <Link className="focus-ring inline-flex size-9 items-center justify-center rounded-md border border-border hover:bg-muted" href={`/tournaments/${tournament.slug}`} title="Відкрити турнір">
                    <ArrowUpRight aria-hidden size={16} />
                  </Link>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      <Pagination data={data} pathname="/tournaments" query={query} />
    </TableShell>
  );
}
