const DAY_NAMES: Record<string, string> = {
  Mo: 'Mon', Tu: 'Tue', We: 'Wed', Th: 'Thu', Fr: 'Fri', Sa: 'Sat', Su: 'Sun', PH: 'Public holidays'
};

/** One readable line per OpenStreetMap opening_hours rule, e.g. "Mo-Fr 09:00-18:00; Sa off" → ["Mon–Fri 09:00–18:00", "Sat closed"]. */
export function describeOpeningHours(openingHours: string | null | undefined): string[] {
  if (!openingHours?.trim()) return [];
  if (openingHours.trim() === '24/7') return ['Open 24/7'];
  return openingHours
    .split(';')
    .map(rule => rule.trim())
    .filter(rule => rule.length > 0)
    .map(rule => rule
      .replace(/\b(Mo|Tu|We|Th|Fr|Sa|Su|PH)\b/g, day => DAY_NAMES[day])
      .replace(/(\d)-(\d)/g, '$1–$2')
      .replace(/([a-z])-([A-Z])/g, '$1–$2')
      .replace(/\boff\b/g, 'closed'));
}
