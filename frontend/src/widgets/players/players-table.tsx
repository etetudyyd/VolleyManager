import type { PageQuery, PaginationResponse, Player } from "@/shared/api/types";
import { formatDate } from "@/shared/lib/format";
import { EmptyState } from "@/shared/ui/empty-state";
import { ListFilters } from "@/shared/ui/list-filters";
import { Pagination } from "@/shared/ui/pagination";
import { TableShell } from "@/shared/ui/table-shell";

const POSITION_OPTIONS = [
  { label: "Зв'язуючий", value: "Setter" },
  { label: "Догравальник", value: "OutsideHitter" },
  { label: "Діагональний", value: "Opposite" },
  { label: "Центральний", value: "MiddleBlocker" },
  { label: "Ліберо", value: "Libero" },
  { label: "Універсал", value: "Universal" },
];

const SORT_OPTIONS = [
  { label: "Прізвище", value: "lastName" },
  { label: "Ім'я", value: "firstName" },
  { label: "Дата створення", value: "createdAt" },
];

export function PlayersTable({ data, query }: { data: PaginationResponse<Player>; query: PageQuery }) {
  return (
    <TableShell
      title="Гравці"
      description="Базовий реєстр гравців для команд і заявок."
      actions={
        <ListFilters
          action="/players"
          query={query}
          searchPlaceholder="Пошук за ім'ям або прізвищем"
          sortOptions={SORT_OPTIONS}
          statusName="position"
          statusOptions={POSITION_OPTIONS}
        />
      }
    >
      {data.items.length === 0 ? (
        <EmptyState title="Гравців не знайдено" description="Змініть пошук або додайте демо-дані." />
      ) : (
        <table className="w-full min-w-[680px] text-left text-sm">
          <thead className="border-b border-border bg-muted text-xs uppercase text-muted-foreground">
            <tr>
              <th className="px-4 py-3 font-semibold">Гравець</th>
              <th className="px-4 py-3 font-semibold">Позиція</th>
              <th className="px-4 py-3 font-semibold">Дата народження</th>
              <th className="px-4 py-3 font-semibold">User ID</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-border">
            {data.items.map((player) => (
              <tr className="hover:bg-muted/60" key={player.id}>
                <td className="px-4 py-3 font-medium">
                  {player.lastName} {player.firstName}
                </td>
                <td className="px-4 py-3">{player.position ?? "Не вказано"}</td>
                <td className="px-4 py-3 text-muted-foreground">{formatDate(player.birthDate)}</td>
                <td className="px-4 py-3 font-mono text-xs text-muted-foreground">{player.userId ?? "Не прив'язано"}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      <Pagination data={data} pathname="/players" query={query} />
    </TableShell>
  );
}
