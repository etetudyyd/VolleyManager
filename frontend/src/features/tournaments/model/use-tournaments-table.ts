import { useDebounce } from "use-debounce";
import { useInfiniteQuery } from "@tanstack/react-query";
import useCursorRef from "@/shared/hooks/use-cursor-ref";
import { EnvelopeError } from "@/shared/api/errors";
import { TournamentsFilterState } from "./tournaments-filter-store";
import { tournamentsQueryOptions } from "@/entities/tournaments/api";

export function useTournamentsList({
  search,
  pageSize,
  status,
  sortBy,
  sortDirection,
}: TournamentsFilterState) {
  const [debouncedSearch] = useDebounce(search, 300);

  const {
    data,
    isPending,
    error,
    isError,
    fetchNextPage,
    hasNextPage,
    isFetchingNextPage,
  } = useInfiniteQuery({
    ...tournamentsQueryOptions.getTournamentsInfinityOptions({
      search: debouncedSearch,
      status,
      pageSize: pageSize,
      sortBy,
      sortDirection,
    }),
  });

  const cursorRef = useCursorRef({
    hasNextPage,
    isFetchingNextPage,
    fetchNextPage,
  });
  
    return {
      tournaments: data?.items ?? [],
      totalPages: data?.totalPages,
      totalItems: data?.totalItems ?? data?.totalCount ?? 0,
      isPending,
      status,
      error: error instanceof EnvelopeError ? error : undefined,
      isError,
      cursorRef,
      isFetchingNextPage,
    };
}
