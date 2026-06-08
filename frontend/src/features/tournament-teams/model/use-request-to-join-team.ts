import { useMutation } from "@tanstack/react-query";
import { teamsApi, teamsQueryOptions } from "@/entities/teams/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useRequestToJoinTeam() {
  const toast = useMutationToast({
    success: { title: "Заявку надіслано", description: "Капітан команди побачить запит." },
    error: { title: "Не вдалося надіслати заявку" },
  });
  const mutation = useMutation({
    mutationFn: teamsApi.requestToJoin,
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey] }),
  });

  return {
    requestToJoinTeam: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
