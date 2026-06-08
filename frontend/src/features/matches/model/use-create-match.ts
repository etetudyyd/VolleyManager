import { useMutation } from "@tanstack/react-query";
import { matchesApi, matchesQueryOptions, type CreateMatchPayload } from "@/entities/matches/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useCreateMatch() {
  const toast = useMutationToast({
    success: { title: "Матч створено", description: "Розклад оновлено." },
    error: { title: "Не вдалося створити матч" },
  });
  const mutation = useMutation({
    mutationFn: (payload: CreateMatchPayload) => matchesApi.createMatch(payload),
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [matchesQueryOptions.baseKey] }),
  });

  return {
    createMatch: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
