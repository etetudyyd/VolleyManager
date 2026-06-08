import { useMutation } from "@tanstack/react-query";
import { matchesApi, matchesQueryOptions } from "@/entities/matches/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useUpdateMatchStatus() {
  const toast = useMutationToast({
    success: { title: "Статус матчу оновлено", description: "Розклад оновлено." },
    error: { title: "Не вдалося оновити статус матчу" },
  });
  const mutation = useMutation({
    mutationFn: ({ matchId, status }: { matchId: string; status: string }) =>
      matchesApi.updateStatus(matchId, { status }),
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [matchesQueryOptions.baseKey] }),
  });

  return {
    updateMatchStatus: mutation.mutate,
    isPending: mutation.isPending,
  };
}
