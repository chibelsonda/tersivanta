import { create } from "zustand";

type UiState = {
  collapsed: boolean;
  mobileOpen: boolean;
  dark: boolean;
  toggleSidebar: () => void;
  toggleMobile: () => void;
  toggleDark: () => void;
  closeMobile: () => void;
};

export const useUiStore = create<UiState>((set) => ({
  collapsed: false,
  mobileOpen: false,
  dark: document.documentElement.classList.contains("dark"),
  toggleSidebar: () => set((state) => ({ collapsed: !state.collapsed })),
  toggleMobile: () => set((state) => ({ mobileOpen: !state.mobileOpen })),
  closeMobile: () => set({ mobileOpen: false }),
  toggleDark: () =>
    set((state) => {
      const dark = !state.dark;
      document.documentElement.classList.toggle("dark", dark);
      return { dark };
    }),
}));
