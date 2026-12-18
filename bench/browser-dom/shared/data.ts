export const ADJECTIVES = [
  "pretty",
  "large",
  "big",
  "small",
  "tall",
  "short",
  "long",
  "handsome",
  "plain",
  "quaint",
  "clean",
  "elegant",
  "easy",
  "angry",
  "crazy",
  "helpful",
  "mushy",
  "odd",
  "unsightly",
  "adorable",
  "important",
  "inexpensive",
  "cheap",
  "expensive",
  "fancy",
] as const;

export const COLOURS = [
  "red",
  "yellow",
  "blue",
  "green",
  "pink",
  "brown",
  "purple",
  "brown",
  "white",
  "black",
  "orange",
] as const;

export const NOUNS = [
  "table",
  "chair",
  "house",
  "bbq",
  "desk",
  "car",
  "pony",
  "cookie",
  "sandwich",
  "burger",
  "pizza",
  "mouse",
  "keyboard",
] as const;

export function createRowGenerator<TRow>(buildRow: (id: number, label: string) => TRow) {
  let nextId = 1;

  return (count: number): TRow[] => {
    const result: TRow[] = new Array(count);

    for (let index = 0; index < count; index++) {
      const id = nextId++;
      const adj = ADJECTIVES[id % ADJECTIVES.length]!;
      const colour = COLOURS[(id * 3) % COLOURS.length]!;
      const noun = NOUNS[(id * 7) % NOUNS.length]!;

      result[index] = buildRow(id, `${adj} ${colour} ${noun}`);
    }

    return result;
  };
}
