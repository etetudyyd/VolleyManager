import { useMutation } from "@tanstack/react-query";
import { tournamentsApi, tournamentsQueryOptions } from "@/entities/tournaments/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useUpdateTournamentStatus() {
  const toast = useMutationToast({
    success: { title: "Статус турніру оновлено", description: "Дані турніру збережено." },
    error: { title: "Не вдалося оновити статус турніру" },
  });
  const mutation = useMutation({
    mutationFn: ({ tournamentId, status }: { tournamentId: string; status: string }) =>
      tournamentsApi.updateStatus(tournamentId, status),
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [tournamentsQueryOptions.baseKey] }),
  });

  return {
    updateTournamentStatus: mutation.mutate,
    isPending: mutation.isPending,
  };
}
