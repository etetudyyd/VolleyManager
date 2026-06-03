"use client";

import { FormEvent, useState } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { Plus, Search, UserPlus } from "lucide-react";

import { CreateTeamPayload, teamsQueryOptions } from "@/entities/teams/api";
import { TournamentTeam } from "@/entities/teams/types";
import { Button } from "@/shared/components/ui/button";
import { EmptyState } from "@/shared/components/ui/empty-state";
import { Input } from "@/shared/components/ui/input";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/shared/components/ui/sheet";
import { StatusBadge } from "@/shared/components/ui/status-badge";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/shared/components/ui/table";
import { TableShell } from "@/shared/components/ui/table-shell";
import { shortId } from "@/shared/lib/format";
import PlayersItemSelector from "@/widgets/players/players-item-selector";
import TeamsItemSelector from "@/widgets/teams/teams-item-selector";
import TournamentItemSelector from "@/widgets/tournaments/tournaments-item-selector";
import { useAddTeamPlayer } from "@/features/tournament-teams/model/use-add-team-player";
import { useCreateTeam } from "@/features/tournament-teams/model/use-create-team";
import { useTeamsTable } from "./model/use-teams-table";

const STATUS_OPTIONS = [
  { label: "Усі статуси", value: "" },
  { label: "Подано", value: "Submitted" },
  { label: "Підтверджено", value: "Approved" },
  { label: "Відхилено", value: "Rejected" },
  { label: "Скасовано", value: "Cancelled" },
];

const SORT_OPTIONS = [
  { label: "Назва", value: "name" },
  { label: "Статус", value: "status" },
];

const EMPTY_FORM: CreateTeamPayload = {
  tournamentId: "",
  name: "",
  captainPlayerId: null,
};

const EMPTY_PLAYER_FORM = { teamId: "", playerId: "", isCaptain: false };

export function TeamsTable() {
  const queryClient = useQueryClient();
  const [search, setSearch] = useState("");
  const [status, setStatus] = useState("");
  const [sortBy, setSortBy] = useState("name");
  const [sortDirection, setSortDirection] = useState<"asc" | "desc">("asc");
  const [form, setForm] = useState<CreateTeamPayload>(EMPTY_FORM);
  const [playerForm, setPlayerForm] = useState(EMPTY_PLAYER_FORM);
  const [teamFormOpen, setTeamFormOpen] = useState(false);
  const [playerFormOpen, setPlayerFormOpen] = useState(false);
  const [message, setMessage] = useState<string | null>(null);

  const { teams, totalItems, isPending, isError, error, cursorRef, isFetchingNextPage } =
    useTeamsTable({
      search,
      status: status || undefined,
      pageSize: 20,
      sortBy,
      sortDirection,
    });

  const invalidate = () => queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey] });

  const createMutation = useCreateTeam();
  const addPlayerMutation = useAddTeamPlayer();

  const mutationError =
    createMutation.error instanceof Error
      ? createMutation.error.message
      : addPlayerMutation.error instanceof Error
        ? addPlayerMutation.error.message
        : null;
  const isCreateFormIncomplete = !form.tournamentId.trim() || !form.name.trim();
  const isAddPlayerFormIncomplete = !playerForm.teamId.trim() || !playerForm.playerId.trim();

  function onCreate(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setMessage(null);
    createMutation.createTeam(
      {
        tournamentId: form.tournamentId.trim(),
        name: form.name.trim(),
        captainPlayerId: form.captainPlayerId?.trim() || null,
      },
      {
        onSuccess: async () => {
          setForm(EMPTY_FORM);
          setTeamFormOpen(false);
          setMessage("Команду створено.");
          await invalidate();
        },
      },
    );
  }

  function onAddPlayer(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setMessage(null);
    addPlayerMutation.addTeamPlayer(
      {
        teamId: playerForm.teamId,
        payload: {
          playerId: playerForm.playerId.trim(),
          isCaptain: playerForm.isCaptain,
        },
      },
      {
        onSuccess: async () => {
          setPlayerForm(EMPTY_PLAYER_FORM);
          setPlayerFormOpen(false);
          setMessage("Гравця додано до команди.");
          await invalidate();
        },
      },
    );
  }

  return (
    <TableShell title="Команди" description="Команди турнірів, заявки та швидке додавання гравців до складу.">
      <div className="grid gap-3 border-b border-border bg-card px-4 py-4 md:px-5">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div className="grid flex-1 gap-3 md:grid-cols-[minmax(220px,1fr)_160px_150px_140px]">
            <label className="relative">
              <Search className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
              <Input className="pl-9" onChange={(event) => setSearch(event.target.value)} placeholder="Пошук команди" value={search} />
            </label>
            <select className="focus-ring h-9 rounded-4xl border border-input bg-input/30 px-3 text-sm" onChange={(event) => setStatus(event.target.value)} value={status}>
              {STATUS_OPTIONS.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
            </select>
            <select className="focus-ring h-9 rounded-4xl border border-input bg-input/30 px-3 text-sm" onChange={(event) => setSortBy(event.target.value)} value={sortBy}>
              {SORT_OPTIONS.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
            </select>
            <select className="focus-ring h-9 rounded-4xl border border-input bg-input/30 px-3 text-sm" onChange={(event) => setSortDirection(event.target.value as "asc" | "desc")} value={sortDirection}>
              <option value="asc">За зростанням</option>
              <option value="desc">За спаданням</option>
            </select>
          </div>
          <div className="flex gap-2">
            <Button onClick={() => setTeamFormOpen(true)} type="button">
              <Plus aria-hidden />
              Нова команда
            </Button>
            <Button onClick={() => setPlayerFormOpen(true)} type="button" variant="secondary">
              <UserPlus aria-hidden />
              Додати гравця
            </Button>
          </div>
        </div>
        {message ? <p className="text-sm text-success">{message}</p> : null}
        {mutationError ? <p className="text-sm text-danger">{mutationError}</p> : null}
      </div>

      <Sheet open={teamFormOpen} onOpenChange={setTeamFormOpen}>
        <SheetContent className="w-full overflow-y-auto sm:max-w-lg">
          <SheetHeader>
            <SheetTitle>Нова команда</SheetTitle>
            <SheetDescription>Створіть команду в межах турніру.</SheetDescription>
          </SheetHeader>
          <form className="grid gap-3 px-6 pb-6" onSubmit={onCreate}>
            <TournamentItemSelector
              selectedItemsIds={form.tournamentId ? [form.tournamentId] : []}
              onTournamentChange={(itemIds) =>
                setForm((value) => ({ ...value, tournamentId: itemIds[itemIds.length - 1] ?? "" }))
              }
            />
            <Input onChange={(event) => setForm((value) => ({ ...value, name: event.target.value }))} placeholder="Назва команди" value={form.name} />
            <PlayersItemSelector
              selectedItemsIds={form.captainPlayerId ? [form.captainPlayerId] : []}
              onPlayerChange={(itemIds) =>
                setForm((value) => ({ ...value, captainPlayerId: itemIds[itemIds.length - 1] ?? null }))
              }
              placeholder="Оберіть капітана"
            />
            <Button disabled={createMutation.isPending || isCreateFormIncomplete} type="submit">
              <Plus aria-hidden />
              Створити команду
            </Button>
          </form>
        </SheetContent>
      </Sheet>

      <Sheet open={playerFormOpen} onOpenChange={setPlayerFormOpen}>
        <SheetContent className="w-full overflow-y-auto sm:max-w-lg">
          <SheetHeader>
            <SheetTitle>Додати гравця</SheetTitle>
            <SheetDescription>Додайте гравця до складу команди.</SheetDescription>
          </SheetHeader>
          <form className="grid gap-3 px-6 pb-6" onSubmit={onAddPlayer}>
            <TeamsItemSelector
              selectedItemsIds={playerForm.teamId ? [playerForm.teamId] : []}
              onTeamChange={(itemIds) =>
                setPlayerForm((value) => ({ ...value, teamId: itemIds[itemIds.length - 1] ?? "" }))
              }
            />
            <PlayersItemSelector
              selectedItemsIds={playerForm.playerId ? [playerForm.playerId] : []}
              onPlayerChange={(itemIds) =>
                setPlayerForm((value) => ({ ...value, playerId: itemIds[itemIds.length - 1] ?? "" }))
              }
            />
            <label className="flex items-center gap-2 text-sm">
              <input checked={playerForm.isCaptain} onChange={(event) => setPlayerForm((value) => ({ ...value, isCaptain: event.target.checked }))} type="checkbox" />
              Капітан
            </label>
            <Button disabled={addPlayerMutation.isPending || isAddPlayerFormIncomplete} type="submit" variant="secondary">
              <UserPlus aria-hidden />
              Додати до складу
            </Button>
          </form>
        </SheetContent>
      </Sheet>

      {isPending ? (
        <div className="grid min-h-80 place-items-center text-muted-foreground">Завантаження команд...</div>
      ) : isError ? (
        <div className="p-4 text-danger">{error?.message ?? "Помилка завантаження."}</div>
      ) : teams.length === 0 ? (
        <EmptyState title="Команди не знайдено" description="Змініть фільтри або створіть команду." />
      ) : (
        <>
          <div className="border-b border-border px-4 py-3 text-sm text-muted-foreground md:px-5">
            Показано <span className="font-semibold text-foreground">{teams.length}</span> з {totalItems}
          </div>
          <Table className="min-w-[760px]">
            <TableHeader className="bg-muted/70">
              <TableRow>
                <TableHead>Команда</TableHead>
                <TableHead>Статус</TableHead>
                <TableHead>Турнір</TableHead>
                <TableHead>Капітан</TableHead>
                <TableHead>ID команди</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {teams.map((team: TournamentTeam) => (
                <TableRow key={team.id}>
                  <TableCell className="font-medium">{team.name}</TableCell>
                  <TableCell><StatusBadge status={team.status} /></TableCell>
                  <TableCell className="font-mono text-xs text-muted-foreground">{shortId(team.tournamentId)}</TableCell>
                  <TableCell className="font-mono text-xs text-muted-foreground">{team.captainPlayerId ? shortId(team.captainPlayerId) : "Не вказано"}</TableCell>
                  <TableCell className="font-mono text-xs text-muted-foreground">{shortId(team.id)}</TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </>
      )}

      <div ref={cursorRef} className="border-t border-border px-4 py-5 text-center text-sm text-muted-foreground">
        {isFetchingNextPage ? "Завантаження наступних команд..." : " "}
      </div>
    </TableShell>
  );
}
