import { isInt32, type EnumType } from "metano-runtime";

export const Alignment = {
  None: 0,
  Start: 1,
  Center: 2,
  End: 3,
  Stretch: 4,
} as const;

export type Alignment = typeof Alignment[keyof typeof Alignment];

export const Alignment$runtimeType: EnumType<Alignment> = {
  kind: "enum",
  name: "Alignment",
  fullName: "Metanui.Spike.Builders.Core.Alignment",
  namespace: "Metanui.Spike.Builders.Core",
  values: [0, 1, 2, 3, 4],
  names: ["None", "Start", "Center", "End", "Stretch"],
  isFlags: false,
  default: () => 0,
  test: (v: unknown): v is Alignment => isInt32(v),
};
