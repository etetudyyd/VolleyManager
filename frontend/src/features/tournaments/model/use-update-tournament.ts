import { useMutation } from "@tanstack/react-query";
import { tournamentsApi, tournamentsQueryOptions } from "@/entities/tournaments/api";
import type { CreateTournamentRequest } from "@/entities/tournaments/types";
import { queryClient } from "@/shared/api/query-client";

export function useUpdateTournament() {
  const mutation = useMutation({
    mutationFn: ({ id, payload }: { id: string; payload: CreateTournamentRequest }) =>
      tournamentsApi.updateTournament(id, payload),
    onSettled: () => queryClient.invalidateQueries({ queryKey: [tournamentsQueryOptions.baseKey] }),
  });

  return {
    updateTournament: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
