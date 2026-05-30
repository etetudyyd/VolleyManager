import type { Metadata } from "next";
import { MatchesTable } from "@/features/matches/matches-table";

export const metadata: Metadata = {
  title: "Матчі",
  description: "Календар матчів і внесення рахунку.",
};

export default function MatchesPage() {
  return <MatchesTable />;
}
