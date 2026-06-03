import { useMutation } from "@tanstack/react-query";
import { playersApi, playersQueryOptions } from "@/entities/players/api";
import { queryClient } from "@/shared/api/query-client";

export function useDeletePlayer() {
  const mutation = useMutation({
    mutationFn: playersApi.deletePlayer,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [playersQueryOptions.baseKey] }),
  });

  return {
    deletePlayer: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
