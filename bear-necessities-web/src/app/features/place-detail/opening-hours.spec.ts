import { describeOpeningHours } from './opening-hours';

describe('describeOpeningHours', () => {
  it('gives one readable line per rule', () => {
    expect(describeOpeningHours('Mo-Fr 09:00-18:00; Sa 10:00-14:00; Su off'))
      .toEqual(['Mon–Fri 09:00–18:00', 'Sat 10:00–14:00', 'Sun closed']);
  });

  it('spells out always open', () => {
    expect(describeOpeningHours('24/7')).toEqual(['Open 24/7']);
  });

  it('returns nothing for empty hours', () => {
    expect(describeOpeningHours(null)).toEqual([]);
    expect(describeOpeningHours('  ')).toEqual([]);
  });
});
