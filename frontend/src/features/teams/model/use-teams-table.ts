import { useDebounce } from "use-debounce";
import { useInfiniteQuery } from "@tanstack/react-query";

import { TeamsFilter, teamsQueryOptions } from "@/entities/teams/api";
import { EnvelopeError } from "@/shared/api/errors";
import useCursorRef from "@/shared/hooks/use-cursor-ref";

export function useTeamsTable(filter: TeamsFilter & { search: string }) {
  const [debouncedSearch] = useDebounce(filter.search, 300);

  const {
    data,
    isPending,
    isError,
    error,
    fetchNextPage,
    hasNextPage,
    isFetchingNextPage,
  } = useInfiniteQuery(teamsQueryOptions.list({
    ...filter,
    search: debouncedSearch,
  }));

  const cursorRef = useCursorRef({
    hasNextPage,
    isFetchingNextPage,
    fetchNextPage,
  });

  return {
    teams: data?.items ?? [],
    totalItems: data?.totalItems ?? data?.totalCount ?? 0,
    isPending,
    isError,
    error: error instanceof EnvelopeError ? error : undefined,
    cursorRef,
    isFetchingNextPage,
  };
}
