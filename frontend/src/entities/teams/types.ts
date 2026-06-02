
export type TournamentTeam = {
  id: string;
  tournamentId: string;
  name: string;
  captainPlayerId: string | null;
  status: string;
  paymentStatus: string;
  playersCount: number;
};

export type TournamentTeamPlayer = {
  id: string;
  tournamentId: string;
  tournamentTeamId: string;
  playerId: string;
  isCaptain: boolean;
};

export type TournamentTeamJoinRequest = {
  id: string;
  tournamentId: string;
  tournamentTeamId: string;
  playerId: string;
  status: string;
  createdAt: string;
};

export type TournamentTeamRoster = {
  teamId: string;
  tournamentId: string;
  teamName: string;
  captainPlayerId: string | null;
  status: string;
  paymentStatus: string;
  players: TournamentTeamRosterPlayer[];
};

export type TournamentTeamRosterPlayer = {
  playerId: string;
  firstName: string;
  lastName: string;
  isCaptain: boolean;
};
