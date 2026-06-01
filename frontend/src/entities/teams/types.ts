
export type TournamentTeam = {
  id: string;
  tournamentId: string;
  name: string;
  captainPlayerId: string | null;
  status: string;
};

export type TournamentTeamPlayer = {
  id: string;
  tournamentId: string;
  tournamentTeamId: string;
  playerId: string;
  isCaptain: boolean;
};
