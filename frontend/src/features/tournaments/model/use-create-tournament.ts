import { useMutation } from "@tanstack/react-query";
import { tournamentsApi, tournamentsQueryOptions } from "@/entities/tournaments/api";
import type { CreateTournamentRequest } from "@/entities/tournaments/types";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useCreateTournament() {
  const toast = useMutationToast({
    success: { title: "Турнір створено", description: "Список турнірів оновлено." },
    error: { title: "Не вдалося створити турнір" },
  });
  const mutation = useMutation({
    mutationFn: (payload: CreateTournamentRequest) => tournamentsApi.createTournament(payload),
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [tournamentsQueryOptions.baseKey] }),
  });

  return {
    createTournament: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
