import type { Metadata } from "next";
import { getTournamentTeams } from "@/shared/api/client";
import { toPageQuery, type SearchParams } from "@/shared/lib/search-params";
import { ErrorPanel } from "@/shared/ui/error-panel";
import { TeamsTable } from "@/widgets/teams/teams-table";

export const metadata: Metadata = {
  title: "Команди",
};

export default async function TeamsPage({
  searchParams,
}: {
  searchParams: Promise<SearchParams>;
}) {
  const query = toPageQuery(await searchParams);

  try {
    const data = await getTournamentTeams(query);
    return <TeamsTable data={data} query={query} />;
  } catch (error) {
    return <ErrorPanel message={error instanceof Error ? error.message : "Не вдалося завантажити команди"} />;
  }
}
