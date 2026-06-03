import { useMutation } from "@tanstack/react-query";
import { deleteAvatar } from "@/entities/media-files/api";
import type { AvatarOwnerType } from "@/entities/media-files/types";
import { queryClient } from "@/shared/api/query-client";

export function useDeleteAvatar(ownerType: AvatarOwnerType, ownerId: string) {
  const queryKey = ["media-files", "avatar", ownerType, ownerId];
  const mutation = useMutation({
    mutationFn: () => deleteAvatar(ownerType, ownerId),
    onSettled: () => queryClient.invalidateQueries({ queryKey }),
  });

  return {
    deleteAvatar: mutation.mutate,
    isPending: mutation.isPending,
    error: mutation.error instanceof Error ? mutation.error : undefined,
    isError: mutation.isError,
  };
}
