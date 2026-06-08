import { useMutation } from "@tanstack/react-query";
import { tournamentsApi, tournamentsQueryOptions } from "@/entities/tournaments/api";
import type { CreateTournamentRequest } from "@/entities/tournaments/types";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useUpdateTournament() {
  const toast = useMutationToast({
    success: { title: "Турнір оновлено", description: "Зміни збережено." },
    error: { title: "Не вдалося оновити турнір" },
  });
  const mutation = useMutation({
    mutationFn: ({ id, payload }: { id: string; payload: CreateTournamentRequest }) =>
      tournamentsApi.updateTournament(id, payload),
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [tournamentsQueryOptions.baseKey] }),
  });

  return {
    updateTournament: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
