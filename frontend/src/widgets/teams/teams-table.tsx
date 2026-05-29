import type { PageQuery, PaginationResponse, TournamentTeam } from "@/shared/api/types";
import { shortId } from "@/shared/lib/format";
import { EmptyState } from "@/shared/ui/empty-state";
import { ListFilters } from "@/shared/ui/list-filters";
import { Pagination } from "@/shared/ui/pagination";
import { StatusBadge } from "@/shared/ui/status-badge";
import { TableShell } from "@/shared/ui/table-shell";

const STATUS_OPTIONS = [
  { label: "Подано", value: "Submitted" },
  { label: "Підтверджено", value: "Approved" },
  { label: "Відхилено", value: "Rejected" },
  { label: "Скасовано", value: "Cancelled" },
];

const SORT_OPTIONS = [
  { label: "Назва", value: "name" },
  { label: "Статус", value: "status" },
];

export function TeamsTable({ data, query }: { data: PaginationResponse<TournamentTeam>; query: PageQuery }) {
  return (
    <TableShell
      title="Команди"
      description="Команди турнірів, капітани та статуси заявок."
      actions={
        <ListFilters
          action="/teams"
          query={query}
          searchPlaceholder="Пошук за назвою команди"
          sortOptions={SORT_OPTIONS}
          statusOptions={STATUS_OPTIONS}
        />
      }
    >
      {data.items.length === 0 ? (
        <EmptyState title="Команди не знайдено" description="Змініть фільтри або засійте демо-дані." />
      ) : (
        <table className="w-full min-w-[760px] text-left text-sm">
          <thead className="border-b border-border bg-muted text-xs uppercase text-muted-foreground">
            <tr>
              <th className="px-4 py-3 font-semibold">Команда</th>
              <th className="px-4 py-3 font-semibold">Статус</th>
              <th className="px-4 py-3 font-semibold">Турнір</th>
              <th className="px-4 py-3 font-semibold">Капітан</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-border">
            {data.items.map((team) => (
              <tr className="hover:bg-muted/60" key={team.id}>
                <td className="px-4 py-3 font-medium">{team.name}</td>
                <td className="px-4 py-3">
                  <StatusBadge status={team.status} />
                </td>
                <td className="px-4 py-3 font-mono text-xs text-muted-foreground">{shortId(team.tournamentId)}</td>
                <td className="px-4 py-3 font-mono text-xs text-muted-foreground">
                  {team.captainPlayerId ? shortId(team.captainPlayerId) : "Не вказано"}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      <Pagination data={data} pathname="/teams" query={query} />
    </TableShell>
  );
}
