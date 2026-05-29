import type { Metadata } from "next";
import { getPlayers } from "@/shared/api/client";
import { toPageQuery, type SearchParams } from "@/shared/lib/search-params";
import { ErrorPanel } from "@/shared/ui/error-panel";
import { PlayersTable } from "@/widgets/players/players-table";

export const metadata: Metadata = {
  title: "Гравці",
};

export default async function PlayersPage({
  searchParams,
}: {
  searchParams: Promise<SearchParams>;
}) {
  const query = toPageQuery(await searchParams);

  try {
    const data = await getPlayers(query);
    return <PlayersTable data={data} query={query} />;
  } catch (error) {
    return <ErrorPanel message={error instanceof Error ? error.message : "Не вдалося завантажити гравців"} />;
  }
}
