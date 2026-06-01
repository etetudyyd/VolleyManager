import { useInfiniteQuery } from "@tanstack/react-query";

import { MatchesFilter, matchesQueryOptions } from "@/entities/matches/api";
import { EnvelopeError } from "@/shared/api/errors";
import useCursorRef from "@/shared/hooks/use-cursor-ref";

export function useMatchesTable(filter: MatchesFilter) {
  const {
    data,
    isPending,
    isError,
    error,
    fetchNextPage,
    hasNextPage,
    isFetchingNextPage,
  } = useInfiniteQuery(matchesQueryOptions.list(filter));

  const cursorRef = useCursorRef({
    hasNextPage,
    isFetchingNextPage,
    fetchNextPage,
  });

  return {
    matches: data?.items ?? [],
    totalItems: data?.totalItems ?? data?.totalCount ?? 0,
    isPending,
    isError,
    error: error instanceof EnvelopeError ? error : undefined,
    cursorRef,
    isFetchingNextPage,
  };
}
