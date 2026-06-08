import { useMutation } from "@tanstack/react-query";
import { uploadAvatar } from "@/entities/media-files/api";
import type { AvatarOwnerType } from "@/entities/media-files/types";
import { queryClient } from "@/shared/api/query-client";
import { useMutationToast } from "@/shared/lib/mutation-toast";

export function useUploadAvatar(ownerType: AvatarOwnerType, ownerId: string) {
  const queryKey = ["media-files", "avatar", ownerType, ownerId];
  const toast = useMutationToast({
    success: { title: "Зображення оновлено", description: "Аватар збережено." },
    error: { title: "Не вдалося оновити зображення" },
  });
  const mutation = useMutation({
    mutationFn: (file: File) => uploadAvatar(ownerType, ownerId, file),
    onSuccess: () => toast.showSuccess(),
    onError: toast.showError,
    onSettled: () => queryClient.invalidateQueries({ queryKey }),
  });

  return {
    uploadAvatar: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
