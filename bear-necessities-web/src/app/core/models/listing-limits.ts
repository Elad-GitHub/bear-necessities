/**
 * Field limits for places and events, matching the API's validation (CreatePlaceHandler, PlaceEdits, CreateEventHandler)
 * so the form never accepts what the server will refuse. The one form serves both, so a shared field takes the stricter limit.
 */
export const LISTING_LIMITS = {
  name: 200,
  description: 4000,
  address: 500,
  city: 100,
  country: 100,
  openingHours: 255
} as const;
