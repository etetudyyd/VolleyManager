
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
  tournamentPosition: string | null;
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
  missingFemalePlayer: boolean;
  players: TournamentTeamRosterPlayer[];
};

export type TournamentTeamRosterPlayer = {
  playerId: string;
  firstName: string;
  lastName: string;
  isCaptain: boolean;
  tournamentPosition: string | null;
};

export type TeamNotification = {
  id: string;
  type: "CaptainJoinRequest" | "PlayerJoinRequestResult";
  tournamentId: string;
  tournamentTeamId: string;
  teamName: string;
  playerId: string;
  playerFirstName: string;
  playerLastName: string;
  status: string;
  createdAt: string;
  updatedAt: string;
};

export type PlayerTournament = {
  tournamentId: string;
  slug: string;
  title: string;
  status: string;
  startsAt: string;
  endsAt: string;
  teamId: string;
  teamName: string;
  completedMatchesCount: number;
};
