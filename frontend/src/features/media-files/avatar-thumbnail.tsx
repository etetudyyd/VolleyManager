"use client";

import { useQuery } from "@tanstack/react-query";

import { getAvatar } from "@/entities/media-files/api";
import type { AvatarOwnerType } from "@/entities/media-files/types";
import { cn } from "@/shared/lib/utils";

type AvatarThumbnailProps = {
  ownerId?: string | null;
  ownerType: AvatarOwnerType;
  alt: string;
  fallback: string;
  className?: string;
};

export function AvatarThumbnail({
  ownerId,
  ownerType,
  alt,
  fallback,
  className,
}: AvatarThumbnailProps) {
  const avatarQuery = useQuery({
    queryKey: ["media-files", "avatar", ownerType, ownerId],
    queryFn: () => getAvatar(ownerType, ownerId ?? ""),
    enabled: Boolean(ownerId),
    retry: false,
  });

  const avatarUrl = avatarQuery.data?.downloadUrl ?? null;

  return (
    <span
      className={cn(
        "grid size-9 shrink-0 place-items-center overflow-hidden rounded-full border border-border bg-muted text-xs font-semibold uppercase text-muted-foreground",
        className,
      )}
    >
      {avatarUrl ? (
        <img alt={alt} className="size-full object-cover" src={avatarUrl} />
      ) : (
        <span aria-hidden>{fallback}</span>
      )}
    </span>
  );
}
