export type Tournament = {
  id: number;
  title: string;
  slug: string;
  status: string;
  startsAt: string;
  endsAt: string;
  registrationDeadline: string;
  amountOfTeamsValid: number;
  playersPerTeamValid: number;
  groupsPerTeamValid: number;
  tournamentType: string;
  registrationFee: number;
  createdAt: string;
  updatedAt: string;
};

export type TournamentListItem = {
  id: string;
  slug: string;
  title: string;
  status: string;
  startsAt: string;
  endsAt: string;
  maxTeams: number;
};

export type TournamentDetails = TournamentListItem & {
  description: string | null;
  registrationDeadline: string;
  maxPlayersPerTeam: number;
  maxGroupsPerTeam: number;
  tournamentType: string;
  registrationFee: number;
};

export type CreateTournamentRequest = {
  title: string;
  description?: string | null;
  startsAt: string;
  endsAt: string;
  registrationDeadline: string;
  maxTeams: number;
  maxPlayersPerTeam: number;
  maxGroupsPerTeam: number;
  tournamentType: string;
  registrationFee: number;
};

export type CreateTournamentResponse = {
  id: string;
  slug: string;
};
