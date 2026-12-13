import { highlight, matchesTokens, normalize, tokenize } from './search.util';

describe('search.util', () => {
  it('normalizes case and diacritics', () => {
    expect(normalize('François Müller')).toBe('francois muller');
    expect(normalize('José Nuñez')).toBe('jose nunez');
  });

  it('tokenizes on whitespace and ignores empty input', () => {
    expect(tokenize('  dell   LATITUDE ')).toEqual(['dell', 'latitude']);
    expect(tokenize('')).toEqual([]);
    expect(tokenize(null)).toEqual([]);
  });

  it('requires every token to match somewhere in the fields', () => {
    const tokens = tokenize('dell ben');
    expect(matchesTokens(tokens, 'Dell Latitude 5440', 'Laptop', 'Ben Walker')).toBeTrue();
    expect(matchesTokens(tokens, 'Dell Latitude 5440', 'Laptop', 'Dora Hughes')).toBeFalse();
  });

  it('matches everything for an empty query', () => {
    expect(matchesTokens([], 'anything')).toBeTrue();
  });

  it('highlights matching text, ignoring diacritics', () => {
    const parts = highlight('Anna Müller', tokenize('muller'));
    expect(parts).toEqual([
      { text: 'Anna ', match: false },
      { text: 'Müller', match: true }
    ]);
  });

  it('returns the whole text when nothing matches', () => {
    expect(highlight('Laptop', tokenize('zzz'))).toEqual([{ text: 'Laptop', match: false }]);
  });
});
