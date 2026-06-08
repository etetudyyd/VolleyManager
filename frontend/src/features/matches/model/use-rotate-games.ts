import { useMutation } from "@tanstack/react-query";
import { matchesApi, matchesQueryOptions, type RotateGamesPayload } from "@/entities/matches/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useRotateGames() {
  const toast = useMutationToast({
    success: { title: "Ігри поміняно місцями", description: "Дата та майданчик двох матчів оновлені." },
    error: { title: "Не вдалося поміняти ігри місцями" },
  });
  const mutation = useMutation({
    mutationFn: (payload: RotateGamesPayload) => matchesApi.rotateGames(payload),
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [matchesQueryOptions.baseKey] }),
  });

  return {
    rotateGames: mutation.mutate,
    isPending: mutation.isPending,
  };
}
