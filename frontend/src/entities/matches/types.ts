
export type Match = {
  id: string;
  tournamentId: string;
  homeTournamentTeamId: string | null;
  awayTournamentTeamId: string | null;
  scheduledAt: string | null;
  court: string | null;
  stage: string;
  roundNumber: number | null;
  bracketPosition: number | null;
  homePlaceholder: string | null;
  awayPlaceholder: string | null;
  status: string;
  homeSetsWon: number;
  awaySetsWon: number;
  winnerTournamentTeamId: string | null;
  sets: MatchSet[];
};

export type MatchSet = {
  id: string;
  matchId: string;
  setNumber: number;
  homePoints: number;
  awayPoints: number;
};
