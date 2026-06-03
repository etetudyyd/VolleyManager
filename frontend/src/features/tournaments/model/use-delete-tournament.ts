import { useMutation } from "@tanstack/react-query";
import { tournamentsApi, tournamentsQueryOptions } from "@/entities/tournaments/api";
import { queryClient } from "@/shared/api/query-client";

export function useDeleteTournament() {
  const mutation = useMutation({
    mutationFn: tournamentsApi.deleteTournament,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [tournamentsQueryOptions.baseKey] }),
  });

  return {
    deleteTournament: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
