"use client";

import React from "react";
import { useInfiniteQuery } from "@tanstack/react-query";

import { teamsQueryOptions } from "@/entities/teams/api";
import { TournamentTeam } from "@/entities/teams/types";
import { MultiSelect } from "@/shared/components/ui/multi-select";
import { Spinner } from "@/shared/components/ui/spinner";

const PAGE_SIZE = 8;

type Props = {
  selectedItemsIds?: string[];
  excludeItemsIds?: string[];
  tournamentId?: string;
  onTeamChange: (itemIds: string[]) => void;
  placeholder?: string;
  maxDisplayCount?: number;
  disabled?: boolean;
  disabledMessage?: string;
};

export default function TeamsItemSelector({
  selectedItemsIds,
  excludeItemsIds,
  tournamentId,
  onTeamChange,
  placeholder = "Оберіть команду",
  maxDisplayCount = 1,
  disabled = false,
  disabledMessage = "Спочатку оберіть турнір.",
}: Props) {
  const {
    data,
    isPending,
    isError,
    error,
    isFetchingNextPage,
    hasNextPage,
    fetchNextPage,
  } = useInfiniteQuery({
    ...teamsQueryOptions.list({
      tournamentId,
      pageSize: PAGE_SIZE,
      sortBy: "name",
      sortDirection: "asc",
    }),
    enabled: !disabled,
  });

  const items = React.useMemo(() => {
    const result = data?.items ?? [];
    if (!excludeItemsIds || excludeItemsIds.length === 0) {
      return result;
    }

    return result.filter((item) => !excludeItemsIds.includes(item.id));
  }, [data?.items, excludeItemsIds]);

  const options = React.useMemo(() => {
    return items.map((team: TournamentTeam) => ({
      value: team.id,
      label: team.name,
    }));
  }, [items]);

  const filteredDefaultValues = React.useMemo(() => {
    if (!selectedItemsIds || selectedItemsIds.length === 0) {
      return [];
    }

    const availableIds = new Set(options.map((option) => option.value));
    return selectedItemsIds.filter((id) => availableIds.has(id));
  }, [selectedItemsIds, options]);

  if (disabled) {
    return <p className="text-sm text-muted-foreground">{disabledMessage}</p>;
  }

  if (isPending) {
    return <Spinner />;
  }

  if (isError) {
    return (
      <p className="text-sm text-danger">
        {error instanceof Error ? error.message : "Не вдалося завантажити команди."}
      </p>
    );
  }

  if (options.length === 0) {
    return <p className="text-sm text-muted-foreground">Команд не знайдено.</p>;
  }

  return (
    <MultiSelect
      className="flex-1"
      options={options}
      onValueChange={onTeamChange}
      defaultValue={filteredDefaultValues}
      placeholder={placeholder}
      searchPlaceholder="Пошук команди..."
      morePlaceholder="ще"
      notFoundPlaceholder="Нічого не знайдено"
      disabled={isFetchingNextPage}
      loadMore={fetchNextPage}
      hasNextPage={hasNextPage}
      isLoadingMore={isFetchingNextPage}
      maxDisplayCount={maxDisplayCount}
    />
  );
}
