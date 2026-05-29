import type { Metadata } from "next";
import { getMatches } from "@/shared/api/client";
import { toPageQuery, type SearchParams } from "@/shared/lib/search-params";
import { ErrorPanel } from "@/shared/ui/error-panel";
import { MatchesTable } from "@/widgets/matches/matches-table";

export const metadata: Metadata = {
  title: "Матчі",
};

export default async function MatchesPage({
  searchParams,
}: {
  searchParams: Promise<SearchParams>;
}) {
  const query = toPageQuery(await searchParams);

  try {
    const data = await getMatches(query);
    return <MatchesTable data={data} query={query} />;
  } catch (error) {
    return <ErrorPanel message={error instanceof Error ? error.message : "Не вдалося завантажити матчі"} />;
  }
}
