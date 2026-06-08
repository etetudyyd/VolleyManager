import { useMutation } from "@tanstack/react-query";
import { playersApi, playersQueryOptions, type PlayerPayload } from "@/entities/players/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useSavePlayer(playerId?: string) {
  const toast = useMutationToast({
    success: {
      title: playerId ? "Гравця оновлено" : "Гравця створено",
      description: "Реєстр гравців оновлено.",
    },
    error: { title: playerId ? "Не вдалося оновити гравця" : "Не вдалося створити гравця" },
  });
  const mutation = useMutation({
    mutationFn: (payload: PlayerPayload) =>
      playerId ? playersApi.updatePlayer(playerId, payload) : playersApi.createPlayer(payload),
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [playersQueryOptions.baseKey] }),
  });

  return {
    savePlayer: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
