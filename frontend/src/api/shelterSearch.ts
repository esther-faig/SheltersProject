import { request } from './http';

export type TravelMode = 'WALKING' | 'DRIVING';

export interface ShelterSearchResult {
  shelterId: number;
  name: string;
  address: string;
  shelterType: string;
  city: string;

  latitude: number;
  longitude: number;

  floor: number | null;
  apartment: string | null;

  isImported: boolean;

  distanceMeters: number;
  travelTimeSeconds: number;

  matchScore: number;
  isRecommended: boolean;
  isEstimate: boolean;

  matchReasons: string[];

  features: {
    preferenceId: number;
    name: string;
    isAvailable: boolean | null;
  }[];

  files: string[];
}

export interface ShelterSearchResponse {
  results: ShelterSearchResult[];

  hasResults: boolean;
  message: string;

  // פרטי האזור וזמן ההתגוננות שמחזיר השרת
  areaName: string;
  maxSecondsToReach: number;

  offerDrivingSearch: boolean;

  emergencyGuidance: {
    title: string;
    instructions: string;
    source: string;
    sourceUrl: string;
  } | null;
}

// אם קיים טוקן, הוא נשלח אוטומטית מתוך request.
// משתמש רשום יכול לקבל התאמה להעדפות שלו.
export function searchShelters(body: {
  latitude: number;
  longitude: number;
  travelMode: TravelMode;
}) {
  return request<ShelterSearchResponse>('/ShelterSearch', {
    method: 'POST',
    body: JSON.stringify(body),
  });
}