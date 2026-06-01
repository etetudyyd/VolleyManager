import { create } from "zustand";
import { createJSONStorage, persist } from "zustand/middleware";
import { useShallow } from "zustand/shallow";


export type TournamentsFilterState = {
  search: string;
  status?: string;
  pageSize: number;
  sortBy: string;
  sortDirection: "asc" | "desc";
};

type Actions = {
  setSearch: (input: TournamentsFilterState["search"]) => void;
  setStatus: (status: TournamentsFilterState["status"]) => void;
  setSortBy: (sortBy: TournamentsFilterState["sortBy"]) => void;
  setSortDirection: (sortDirection: TournamentsFilterState["sortDirection"]) => void;
};

type TournamentsFilterStore = TournamentsFilterState & Actions;

const initialState: TournamentsFilterState = {
  search: "",
  status: undefined,
  pageSize: 20,
  sortBy: "startsAt",
  sortDirection: "asc",
};

export type TournamentDictionaryState = {
  search?: string;
  tournamentsIds?: string[];
  pageSize: number;
};

const useTournamentsFilterStore = create<TournamentsFilterStore>()(
  persist(
    (set) => ({
      ...initialState,
      setSearch: (input: TournamentsFilterState["search"]) =>
        set(() => ({ search: input.trim() || "" })),
      setStatus: (status: TournamentsFilterState["status"]) =>
        set(() => ({ status: status?.trim() || undefined })),
      setSortBy: (sortBy: TournamentsFilterState["sortBy"]) =>
        set(() => ({ sortBy: sortBy.trim() || initialState.sortBy })),
      setSortDirection: (sortDirection: TournamentsFilterState["sortDirection"]) =>
        set(() => ({ sortDirection }))
    }),
    {
      name: "tournaments-filters",
      storage: createJSONStorage(() => localStorage),
    },
  ),
);

export const useGetTournamentsFilter = () => {
  return useTournamentsFilterStore(
    useShallow((state) => ({
      search: state.search,
      status: state.status,
      pageSize: state.pageSize,
      sortBy: state.sortBy,
      sortDirection: state.sortDirection,
    })),
  );
};

export const setFilterSearch = (input: TournamentsFilterState["search"]) =>
  useTournamentsFilterStore.getState().setSearch(input);

export const setFilterStatus = (input: TournamentsFilterState["status"]) =>
  useTournamentsFilterStore.getState().setStatus(input);

export const setFilterSortBy = (input: TournamentsFilterState["sortBy"]) =>
  useTournamentsFilterStore.getState().setSortBy(input);

export const setFilterSortDirection = (input: TournamentsFilterState["sortDirection"]) =>
  useTournamentsFilterStore.getState().setSortDirection(input);
