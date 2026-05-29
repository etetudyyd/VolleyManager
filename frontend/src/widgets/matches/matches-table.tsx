import type { Match, PageQuery, PaginationResponse } from "@/shared/api/types";
import { formatDateTime, shortId } from "@/shared/lib/format";
import { EmptyState } from "@/shared/ui/empty-state";
import { ListFilters } from "@/shared/ui/list-filters";
import { Pagination } from "@/shared/ui/pagination";
import { StatusBadge } from "@/shared/ui/status-badge";
import { TableShell } from "@/shared/ui/table-shell";

const STATUS_OPTIONS = [
  { label: "Заплановано", value: "Scheduled" },
  { label: "Триває", value: "InProgress" },
  { label: "Завершено", value: "Completed" },
  { label: "Перенесено", value: "Postponed" },
  { label: "Скасовано", value: "Cancelled" },
];

const SORT_OPTIONS = [
  { label: "Дата матчу", value: "scheduledAt" },
  { label: "Майданчик", value: "court" },
  { label: "Статус", value: "status" },
];

export function MatchesTable({ data, query }: { data: PaginationResponse<Match>; query: PageQuery }) {
  return (
    <TableShell
      title="Матчі"
      description="Календар матчів, статуси та результат по сетах."
      actions={
        <ListFilters
          action="/matches"
          query={query}
          searchPlaceholder="Пошук з'явиться після розширення API"
          sortOptions={SORT_OPTIONS}
          statusOptions={STATUS_OPTIONS}
        />
      }
    >
      {data.items.length === 0 ? (
        <EmptyState title="Матчі не знайдено" description="Змініть фільтри або засійте демо-дані." />
      ) : (
        <table className="w-full min-w-[860px] text-left text-sm">
          <thead className="border-b border-border bg-muted text-xs uppercase text-muted-foreground">
            <tr>
              <th className="px-4 py-3 font-semibold">Дата</th>
              <th className="px-4 py-3 font-semibold">Команди</th>
              <th className="px-4 py-3 font-semibold">Майданчик</th>
              <th className="px-4 py-3 font-semibold">Статус</th>
              <th className="px-4 py-3 text-right font-semibold">Сети</th>
              <th className="px-4 py-3 font-semibold">Переможець</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-border">
            {data.items.map((match) => (
              <tr className="hover:bg-muted/60" key={match.id}>
                <td className="px-4 py-3 text-muted-foreground">{formatDateTime(match.scheduledAt)}</td>
                <td className="px-4 py-3 font-mono text-xs">
                  {shortId(match.homeTournamentTeamId)} - {shortId(match.awayTournamentTeamId)}
                </td>
                <td className="px-4 py-3">{match.court ?? "Не вказано"}</td>
                <td className="px-4 py-3">
                  <StatusBadge status={match.status} />
                </td>
                <td className="px-4 py-3 text-right font-semibold">
                  {match.homeSetsWon}:{match.awaySetsWon}
                </td>
                <td className="px-4 py-3 font-mono text-xs text-muted-foreground">
                  {match.winnerTournamentTeamId ? shortId(match.winnerTournamentTeamId) : "Ще немає"}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      <Pagination data={data} pathname="/matches" query={query} />
    </TableShell>
  );
}
