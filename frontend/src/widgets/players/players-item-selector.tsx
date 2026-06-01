"use client";

import React from "react";
import { useInfiniteQuery } from "@tanstack/react-query";

import { playersQueryOptions } from "@/entities/players/api";
import { Player } from "@/entities/players/types";
import { MultiSelect } from "@/shared/components/ui/multi-select";
import { Spinner } from "@/shared/components/ui/spinner";

const PAGE_SIZE = 8;

type Props = {
  selectedItemsIds?: string[];
  excludeItemsIds?: string[];
  onPlayerChange: (itemIds: string[]) => void;
  placeholder?: string;
  maxDisplayCount?: number;
};

export default function PlayersItemSelector({
  selectedItemsIds,
  excludeItemsIds,
  onPlayerChange,
  placeholder = "Оберіть гравця",
  maxDisplayCount = 1,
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
    ...playersQueryOptions.list({
      pageSize: PAGE_SIZE,
      sortBy: "lastName",
      sortDirection: "asc",
    }),
  });

  const items = React.useMemo(() => {
    const result = data?.items ?? [];
    if (!excludeItemsIds || excludeItemsIds.length === 0) {
      return result;
    }

    return result.filter((item) => !excludeItemsIds.includes(item.id));
  }, [data?.items, excludeItemsIds]);

  const options = React.useMemo(() => {
    return items.map((player: Player) => ({
      value: player.id,
      label: `${player.lastName} ${player.firstName}`,
    }));
  }, [items]);

  const filteredDefaultValues = React.useMemo(() => {
    if (!selectedItemsIds || selectedItemsIds.length === 0) {
      return [];
    }

    const availableIds = new Set(options.map((option) => option.value));
    return selectedItemsIds.filter((id) => availableIds.has(id));
  }, [selectedItemsIds, options]);

  if (isPending) {
    return <Spinner />;
  }

  if (isError) {
    return (
      <p className="text-sm text-danger">
        {error instanceof Error ? error.message : "Не вдалося завантажити гравців."}
      </p>
    );
  }

  if (options.length === 0) {
    return <p className="text-sm text-muted-foreground">Гравців не знайдено.</p>;
  }

  return (
    <MultiSelect
      className="flex-1"
      options={options}
      onValueChange={onPlayerChange}
      defaultValue={filteredDefaultValues}
      placeholder={placeholder}
      searchPlaceholder="Пошук гравця..."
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
