import { useMutation } from "@tanstack/react-query";
import { matchesApi, matchesQueryOptions, type UpdateMatchPayload } from "@/entities/matches/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useUpdateMatch() {
  const toast = useMutationToast({
    success: { title: "Матч оновлено", description: "Дані матчу збережено." },
    error: { title: "Не вдалося оновити матч" },
  });
  const mutation = useMutation({
    mutationFn: ({ matchId, payload }: { matchId: string; payload: UpdateMatchPayload }) =>
      matchesApi.updateMatch(matchId, payload),
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [matchesQueryOptions.baseKey] }),
  });

  return {
    updateMatch: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
