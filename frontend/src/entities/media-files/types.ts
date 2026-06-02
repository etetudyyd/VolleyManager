export type MediaAssetInfo = {
  mediaAssetId: string;
  status: string;
  assetType: string;
  createdAt: string;
  updatedAt: string;
  fileInfo: {
    name: string;
    contentType: string;
    size: number;
  };
  downloadUrl: string | null;
};

export type AvatarOwnerType = "user" | "tournament";
