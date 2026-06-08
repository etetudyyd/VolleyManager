import { useMutation } from "@tanstack/react-query";
import { teamsApi, teamsQueryOptions } from "@/entities/teams/api";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useApproveJoinRequest() {
  const toast = useMutationToast({
    success: { title: "Заявку схвалено", description: "Гравця додано до складу." },
    error: { title: "Не вдалося схвалити заявку" },
  });
  const mutation = useMutation({
    mutationFn: teamsApi.approveJoinRequest,
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey] }),
  });

  return {
    approveJoinRequest: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}

export function useRejectJoinRequest() {
  const toast = useMutationToast({
    success: { title: "Заявку відхилено", description: "Статус заявки оновлено." },
    error: { title: "Не вдалося відхилити заявку" },
  });
  const mutation = useMutation({
    mutationFn: teamsApi.rejectJoinRequest,
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey: [teamsQueryOptions.baseKey] }),
  });

  return {
    rejectJoinRequest: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
