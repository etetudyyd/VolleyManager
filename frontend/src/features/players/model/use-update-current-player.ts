import { useMutation } from "@tanstack/react-query";
import { playersApi, playersQueryOptions, type PlayerPayload } from "@/entities/players/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useUpdateCurrentPlayer() {
  const toast = useMutationToast({
    success: { title: "Профіль гравця оновлено", description: "Дані збережено." },
    error: { title: "Не вдалося оновити профіль гравця" },
  });
  const mutation = useMutation({
    mutationFn: (payload: PlayerPayload) => playersApi.updateCurrentPlayer(payload),
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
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
