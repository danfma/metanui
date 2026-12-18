export const InitialVisibility = {
  Default: 0,
  Hidden: 1,
  Visible: 2,
} as const;

export type InitialVisibility = typeof InitialVisibility[keyof typeof InitialVisibility];
