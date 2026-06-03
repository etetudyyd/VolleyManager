"use client";

import { useQuery } from "@tanstack/react-query";
import { getCurrentUser } from "@/entities/auth/api";
import { isAdmin } from "@/entities/auth/roles";
import { AvatarUploader } from "./avatar-uploader";

type TournamentAvatarUploaderProps = {
  className?: string;
  initials: string;
  ownerId: string;
  title: string;
};

export function TournamentAvatarUploader({
  className,
  initials,
  ownerId,
  title,
}: TournamentAvatarUploaderProps) {
  const userQuery = useQuery({
    queryKey: ["auth", "me"],
    queryFn: getCurrentUser,
    retry: false,
  });

  if (!isAdmin(userQuery.data)) {
    return null;
  }

  return (
    <AvatarUploader
      className={className}
      initials={initials}
      ownerId={ownerId}
      ownerType="tournament"
      title={title}
    />
  );
}
