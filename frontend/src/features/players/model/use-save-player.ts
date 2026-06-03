import { useMutation } from "@tanstack/react-query";
import { playersApi, playersQueryOptions, type PlayerPayload } from "@/entities/players/api";
import { queryClient } from "@/shared/api/query-client";

export function useSavePlayer(playerId?: string) {
  const mutation = useMutation({
    mutationFn: (payload: PlayerPayload) =>
      playerId ? playersApi.updatePlayer(playerId, payload) : playersApi.createPlayer(payload),
    onSettled: () => queryClient.invalidateQueries({ queryKey: [playersQueryOptions.baseKey] }),
  });

  return {
    savePlayer: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
