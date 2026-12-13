export interface HighlightPart {
  text: string;
  match: boolean;
}

/** Lower-cases and strips diacritics, so "muller" finds "Müller" and "e" matches "é". */
export function normalize(value: string | null | undefined): string {
  return (value ?? '').normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase();
}

/** Splits a query into normalized words; every word has to match (AND). */
export function tokenize(query: string | null | undefined): string[] {
  return normalize(query).split(/\s+/).filter(Boolean);
}

export function matchesTokens(tokens: string[], ...fields: (string | null | undefined)[]): boolean {
  if (tokens.length === 0) return true;
  const haystack = normalize(fields.filter(Boolean).join(' '));
  return tokens.every((token) => haystack.includes(token));
}

/** Splits `text` into parts so the matching words can be wrapped in <mark>. */
export function highlight(text: string, tokens: string[]): HighlightPart[] {
  if (!text || tokens.length === 0) return [{ text, match: false }];

  const chars = Array.from(text);
  const folded = chars.map((c) => normalize(c));
  // Only highlight when folding keeps a 1:1 character mapping.
  if (folded.some((f) => f.length !== 1)) return [{ text, match: false }];

  const flat = folded.join('');
  const marked = new Array<boolean>(chars.length).fill(false);

  for (const token of tokens) {
    let from = 0;
    let index = flat.indexOf(token, from);
    while (index !== -1) {
      for (let i = index; i < index + token.length; i++) marked[i] = true;
      from = index + token.length;
      index = flat.indexOf(token, from);
    }
  }

  const parts: HighlightPart[] = [];
  chars.forEach((char, i) => {
    const last = parts[parts.length - 1];
    if (last && last.match === marked[i]) {
      last.text += char;
    } else {
      parts.push({ text: char, match: marked[i] });
    }
  });
  return parts;
}
