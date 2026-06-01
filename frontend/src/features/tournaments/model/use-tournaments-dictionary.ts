import { tournamentsQueryOptions } from "@/entities/tournaments/api";
import { useInfiniteQuery } from "@tanstack/react-query";
import { TournamentDictionaryState } from "./tournaments-filter-store";

export function useTournamentDictionary(filter: TournamentDictionaryState) {
  const {
    data,
    isPending,
    error,
    isError,
    refetch,
    fetchNextPage,
    isFetchingNextPage,
    hasNextPage,
  } = useInfiniteQuery({
    ...tournamentsQueryOptions.getTournamentDictionaryInfinityOptions({
      ...filter,
    }),
  });
  return {
    items: data?.items,
    totalPages: data?.totalPages ?? undefined,
    currentPage: data?.page,
    isPending,
    error,
    isError,
    refetch,
    isFetchingNextPage,
    hasNextPage,
    fetchNextPage,
  };
}
