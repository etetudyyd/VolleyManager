
export type Match = {
  id: string;
  tournamentId: string;
  homeTournamentTeamId: string;
  awayTournamentTeamId: string;
  scheduledAt: string | null;
  court: string | null;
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
