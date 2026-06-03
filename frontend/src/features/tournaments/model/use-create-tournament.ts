import { useMutation } from "@tanstack/react-query";
import { tournamentsApi, tournamentsQueryOptions } from "@/entities/tournaments/api";
import type { CreateTournamentRequest } from "@/entities/tournaments/types";
import { queryClient } from "@/shared/api/query-client";

export function useCreateTournament() {
  const mutation = useMutation({
    mutationFn: (payload: CreateTournamentRequest) => tournamentsApi.createTournament(payload),
    onSettled: () => queryClient.invalidateQueries({ queryKey: [tournamentsQueryOptions.baseKey] }),
  });

  return {
    createTournament: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
