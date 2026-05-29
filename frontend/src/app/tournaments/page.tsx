import type { Metadata } from "next";
import { getTournaments } from "@/shared/api/client";
import { toPageQuery, type SearchParams } from "@/shared/lib/search-params";
import { ErrorPanel } from "@/shared/ui/error-panel";
import { TournamentsTable } from "@/widgets/tournaments/tournaments-table";

export const metadata: Metadata = {
  title: "Турніри",
};

export default async function TournamentsPage({
  searchParams,
}: {
  searchParams: Promise<SearchParams>;
}) {
  const query = toPageQuery(await searchParams);

  try {
    const data = await getTournaments(query);
    return <TournamentsTable data={data} query={query} />;
  } catch (error) {
    return <ErrorPanel message={error instanceof Error ? error.message : "Не вдалося завантажити турніри"} />;
  }
}
