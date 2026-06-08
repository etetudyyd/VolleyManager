import { useMutation } from "@tanstack/react-query";
import { playersApi, playersQueryOptions } from "@/entities/players/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useDeletePlayer() {
  const toast = useMutationToast({
    success: { title: "Гравця видалено", description: "Реєстр гравців оновлено." },
    error: { title: "Не вдалося видалити гравця" },
  });
  const mutation = useMutation({
    mutationFn: playersApi.deletePlayer,
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [playersQueryOptions.baseKey] }),
  });

  return {
    deletePlayer: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
