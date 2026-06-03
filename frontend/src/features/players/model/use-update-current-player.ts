import { useMutation } from "@tanstack/react-query";
import { playersApi, playersQueryOptions, type PlayerPayload } from "@/entities/players/api";
import { queryClient } from "@/shared/api/query-client";

export function useUpdateCurrentPlayer() {
  const mutation = useMutation({
    mutationFn: (payload: PlayerPayload) => playersApi.updateCurrentPlayer(payload),
    onSettled: () => {
      queryClient.invalidateQueries({ queryKey: [playersQueryOptions.baseKey] });
      queryClient.invalidateQueries({ queryKey: ["players", "me"] });
    },
  });

  return {
    updateCurrentPlayer: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
    isSuccess: mutation.isSuccess,
  };
}
