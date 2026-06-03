"use client";

import Link from "next/link";
import { FormEvent, useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Edit3, Eye, Plus, Save, Search, Trash2 } from "lucide-react";

import { PlayerPayload, playersQueryOptions } from "@/entities/players/api";
import { Player } from "@/entities/players/types";
import { getCurrentUser } from "@/entities/auth/api";
import { isAdmin } from "@/entities/auth/roles";
import { AvatarThumbnail } from "@/features/media-files/avatar-thumbnail";
import { Button } from "@/shared/components/ui/button";
import { ConfirmDialog } from "@/shared/components/ui/confirm-dialog";
import { EmptyState } from "@/shared/components/ui/empty-state";
import { Input } from "@/shared/components/ui/input";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/shared/components/ui/sheet";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/shared/components/ui/table";
import { TableShell } from "@/shared/components/ui/table-shell";
import { formatDate } from "@/shared/lib/format";
import { usePlayersTable } from "./model/use-players-table";
import { useDeletePlayer } from "./model/use-delete-player";
import { useSavePlayer } from "./model/use-save-player";

const POSITION_OPTIONS = [
  { label: "Усі позиції", value: "" },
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

const GENDER_OPTIONS = [
  { label: "Не вказано", value: "" },
  { label: "Чоловіча", value: "Male" },
  { label: "Жіноча", value: "Female" },
];

const EMPTY_FORM: PlayerPayload = {
  userId: null,
  firstName: "",
  lastName: "",
  birthDate: null,
  position: null,
  gender: null,
  heightCm: null,
};

export function PlayersTable() {
  const queryClient = useQueryClient();
  const [search, setSearch] = useState("");
  const [position, setPosition] = useState("");
  const [sortBy, setSortBy] = useState("lastName");
  const [sortDirection, setSortDirection] = useState<"asc" | "desc">("asc");
  const [form, setForm] = useState<PlayerPayload>(EMPTY_FORM);
  const [editing, setEditing] = useState<Player | null>(null);
  const [playerToDelete, setPlayerToDelete] = useState<Player | null>(null);
  const [isFormOpen, setIsFormOpen] = useState(false);
  const [message, setMessage] = useState<string | null>(null);

  const { players, totalItems, isPending, isError, error, cursorRef, isFetchingNextPage } =
    usePlayersTable({
      search,
      position: position || undefined,
      pageSize: 20,
      sortBy,
      sortDirection,
    });
  const currentUserQuery = useQuery({ queryKey: ["auth", "me"], queryFn: getCurrentUser, retry: false });
  const canManagePlayers = isAdmin(currentUserQuery.data);

  const invalidate = () => queryClient.invalidateQueries({ queryKey: [playersQueryOptions.baseKey] });

  const saveMutation = useSavePlayer(editing?.id);
  const deleteMutation = useDeletePlayer();

  const mutationError =
    saveMutation.error instanceof Error
      ? saveMutation.error.message
      : deleteMutation.error instanceof Error
        ? deleteMutation.error.message
        : null;
  const isSaveFormIncomplete = !form.firstName.trim() || !form.lastName.trim();

  function openCreateForm() {
    setEditing(null);
    setForm(EMPTY_FORM);
    setMessage(null);
    setIsFormOpen(true);
  }

  function openEditForm(player: Player) {
    setEditing(player);
    setForm({
      userId: player.userId,
      firstName: player.firstName,
      lastName: player.lastName,
      birthDate: player.birthDate,
      position: player.position,
      gender: player.gender,
      heightCm: player.heightCm,
    });
    setMessage(null);
    setIsFormOpen(true);
  }

  function closeForm() {
    setEditing(null);
    setForm(EMPTY_FORM);
    setIsFormOpen(false);
  }

  function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setMessage(null);
    saveMutation.savePlayer(normalizePayload(form), {
      onSuccess: async () => {
        setMessage(editing ? "Гравця оновлено." : "Гравця створено.");
        closeForm();
        await invalidate();
      },
    });
  }

  return (
    <TableShell
      title="Гравці"
      description="Реєстр гравців з пошуком, створенням, редагуванням та видаленням."
    >
      <div className="grid gap-3 border-b border-border bg-card px-4 py-4 md:px-5">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <div className="grid flex-1 gap-3 md:grid-cols-[minmax(220px,1fr)_160px_160px_140px]">
            <label className="relative">
              <Search className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
              <Input className="pl-9" onChange={(event) => setSearch(event.target.value)} placeholder="Пошук за ім'ям або прізвищем" value={search} />
            </label>
            <select className="focus-ring h-9 rounded-4xl border border-input bg-input/30 px-3 text-sm" onChange={(event) => setPosition(event.target.value)} value={position}>
              {POSITION_OPTIONS.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
            </select>
            <select className="focus-ring h-9 rounded-4xl border border-input bg-input/30 px-3 text-sm" onChange={(event) => setSortBy(event.target.value)} value={sortBy}>
              {SORT_OPTIONS.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
            </select>
            <select className="focus-ring h-9 rounded-4xl border border-input bg-input/30 px-3 text-sm" onChange={(event) => setSortDirection(event.target.value as "asc" | "desc")} value={sortDirection}>
              <option value="asc">За зростанням</option>
              <option value="desc">За спаданням</option>
            </select>
          </div>       
        </div>
        {message ? <p className="text-sm text-success">{message}</p> : null}
        {mutationError ? <p className="text-sm text-danger">{mutationError}</p> : null}
      </div>

      <Sheet open={isFormOpen} onOpenChange={(open) => (open ? setIsFormOpen(true) : closeForm())}>
        <SheetContent className="w-full overflow-y-auto sm:max-w-lg">
          <SheetHeader>
            <SheetTitle>{editing ? "Редагувати гравця" : "Новий гравець"}</SheetTitle>
            <SheetDescription>Заповніть основні дані гравця.</SheetDescription>
          </SheetHeader>
          <form className="grid gap-3 px-6 pb-6" onSubmit={onSubmit}>
            <div className="grid gap-2 sm:grid-cols-2">
              <Input onChange={(event) => setForm((value) => ({ ...value, lastName: event.target.value }))} placeholder="Прізвище" value={form.lastName} />
              <Input onChange={(event) => setForm((value) => ({ ...value, firstName: event.target.value }))} placeholder="Ім'я" value={form.firstName} />
              <Input onChange={(event) => setForm((value) => ({ ...value, birthDate: event.target.value || null }))} type="date" value={form.birthDate ?? ""} />
              <select className="focus-ring h-9 rounded-4xl border border-input bg-input/30 px-3 text-sm" onChange={(event) => setForm((value) => ({ ...value, position: event.target.value || null }))} value={form.position ?? ""}>
                {POSITION_OPTIONS.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
              </select>
              <select className="focus-ring h-9 rounded-4xl border border-input bg-input/30 px-3 text-sm" onChange={(event) => setForm((value) => ({ ...value, gender: event.target.value || null }))} value={form.gender ?? ""}>
                {GENDER_OPTIONS.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
              </select>
              <Input
                max={250}
                min={100}
                onChange={(event) => setForm((value) => ({ ...value, heightCm: event.target.value ? Number(event.target.value) : null }))}
                placeholder="Зріст, см"
                type="number"
                value={form.heightCm ?? ""}
              />
            </div>
            <Button disabled={saveMutation.isPending || isSaveFormIncomplete} type="submit">
              {editing ? <Save aria-hidden /> : <Plus aria-hidden />}
              {editing ? "Зберегти" : "Створити"}
            </Button>
          </form>
        </SheetContent>
      </Sheet>

      {isPending ? (
        <div className="grid min-h-80 place-items-center text-muted-foreground">Завантаження гравців...</div>
      ) : isError ? (
        <div className="p-4 text-danger">{error?.message ?? "Помилка завантаження."}</div>
      ) : players.length === 0 ? (
        <EmptyState title="Гравців не знайдено" description="Змініть фільтри або створіть першого гравця." />
      ) : (
        <>
          <div className="border-b border-border px-4 py-3 text-sm text-muted-foreground md:px-5">
            Показано <span className="font-semibold text-foreground">{players.length}</span> з {totalItems}
          </div>
          <Table className="min-w-[840px]">
            <TableHeader className="bg-muted/70">
              <TableRow>
                <TableHead>Гравець</TableHead>
                <TableHead>Позиція</TableHead>
                <TableHead>Стать</TableHead>
                <TableHead>Дата народження</TableHead>
                <TableHead>User ID</TableHead>
                <TableHead className="w-28 text-right">Дії</TableHead>
              </TableRow>
            </TableHeader>
            <TableBody>
              {players.map((player) => (
                <TableRow key={player.id}>
                  <TableCell>
                    <div className="flex min-w-0 items-center gap-3">
                      <AvatarThumbnail
                        alt={`${player.lastName} ${player.firstName}`}
                        fallback={getInitials(player.firstName, player.lastName)}
                        ownerId={player.userId}
                        ownerType="user"
                      />
                      <span className="min-w-0 font-medium">{player.lastName} {player.firstName}</span>
                    </div>
                  </TableCell>
                  <TableCell>{labelPosition(player.position)}</TableCell>
                  <TableCell>{labelGender(player.gender)}</TableCell>
                  <TableCell className="text-muted-foreground">{formatDate(player.birthDate)}</TableCell>
                  <TableCell className="font-mono text-xs text-muted-foreground">{player.userId ?? "Не прив'язано"}</TableCell>
                  <TableCell>
                    <div className="flex justify-end gap-2">
                      <Button asChild size="icon-sm" variant="outline">
                        <Link href={`/players/${player.id}`} title="Переглянути профіль">
                          <Eye aria-hidden />
                          <span className="sr-only">Переглянути профіль</span>
                        </Link>
                      </Button>
                      {canManagePlayers ? (
                        <>
                          <Button onClick={() => openEditForm(player)} size="icon-sm" variant="outline">
                            <Edit3 aria-hidden />
                            <span className="sr-only">Редагувати</span>
                          </Button>
                          <Button onClick={() => setPlayerToDelete(player)} size="icon-sm" variant="destructive">
                            <Trash2 aria-hidden />
                            <span className="sr-only">Видалити</span>
                          </Button>
                        </>
                      ) : null}
                    </div>
                  </TableCell>
                </TableRow>
              ))}
            </TableBody>
          </Table>
        </>
      )}

      <div ref={cursorRef} className="border-t border-border px-4 py-5 text-center text-sm text-muted-foreground">
        {isFetchingNextPage ? "Завантаження наступних гравців..." : " "}
      </div>
      <ConfirmDialog
        description={playerToDelete ? `Гравця "${playerToDelete.lastName} ${playerToDelete.firstName}" буде видалено.` : ""}
        isPending={deleteMutation.isPending}
        onConfirm={() => {
          if (!playerToDelete) {
            return;
          }

          deleteMutation.deletePlayer(playerToDelete.id, {
            onSuccess: async () => {
              setMessage("Гравця видалено.");
              setPlayerToDelete(null);
              await invalidate();
            },
          });
        }}
        onOpenChange={(open) => {
          if (!open) {
            setPlayerToDelete(null);
          }
        }}
        open={Boolean(playerToDelete)}
        title="Видалити гравця?"
      />
    </TableShell>
  );
}

function normalizePayload(payload: PlayerPayload): PlayerPayload {
  return {
    userId: payload.userId?.trim() || null,
    firstName: payload.firstName.trim(),
    lastName: payload.lastName.trim(),
    birthDate: payload.birthDate || null,
    position: payload.position || null,
    gender: payload.gender || null,
    heightCm: payload.heightCm ?? null,
  };
}

function getInitials(firstName: string, lastName: string) {
  return `${firstName.at(0) ?? ""}${lastName.at(0) ?? ""}`.toUpperCase() || "VM";
}

function labelPosition(position: string | null | undefined) {
  return POSITION_OPTIONS.find((option) => option.value === position)?.label ?? "Не вказано";
}

function labelGender(gender: string | null | undefined) {
  return GENDER_OPTIONS.find((option) => option.value === gender)?.label ?? "Не вказано";
}
