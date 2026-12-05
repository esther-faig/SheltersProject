import Icon from './Icon';

export const PUBLIC_INFO_TEXT =
  'מידע ציבורי: פרטי המקלט נאספו ממאגרי מידע ציבוריים (למשל עיריות) ועשויים להיות לא מעודכנים.';

export function formatTravel(seconds: number) {
  return seconds < 60 ? `${seconds} שנ׳` : `${Math.ceil(seconds / 60)} דק׳`;
}

export function formatDistance(meters: number) {
  return meters >= 1000 ? `${(meters / 1000).toFixed(1)} ק״מ` : `${Math.round(meters)} מטר`;
}

export function formatFloor(floor: number | null | undefined): string | null {
  if (floor === null || floor === undefined) return null;
  if (floor === 0) return 'קומת קרקע';
  if (floor < 0) return `קומה מינוס ${Math.abs(floor)} (מתחת לקרקע)`;
  return `קומה ${floor}`;
}

// קומה + דירה בשורה אחת, או null אם אין שום מידע
export function formatInside(
  floor: number | null | undefined,
  apartment: string | null | undefined
): string | null {
  const parts = [formatFloor(floor)];
  const apt = apartment?.trim();
  if (apt) parts.push(`דירה ${apt}`);
  const filled = parts.filter(Boolean);
  return filled.length > 0 ? filled.join(', ') : null;
}

// סוג המקלט
export function TypeChip({ type }: { type: string }) {
  return (
    <span className="chip">
      <Icon name="shield" />
      {type}
    </span>
  );
}

// מי הוסיף את המקלט: מידע ציבורי או משתמש
export function ShelterSourceBadge({ isImported }: { isImported: boolean }) {
  return isImported ? (
    <span className="chip warn">
      <Icon name="info" />
      מידע ציבורי
    </span>
  ) : (
    <span className="chip ok">
      <Icon name="heart" />
      שותף ע״י משתמש
    </span>
  );
}

export function ShelterSourceNote({ isImported }: { isImported: boolean }) {
  if (!isImported) return null;
  return (
    <div className="info" style={{ marginTop: 10 }}>
      <Icon name="info" />
      <span>{PUBLIC_INFO_TEXT}</span>
    </div>
  );
}

// מוצג בכל כרטיס מקלט בתוצאות ובפרטי המקלט: לאן לעלות או לרדת ולאיזו דירה
export function FloorInfo({
  floor,
  apartment,
  isImported,
}: {
  floor?: number | null;
  apartment?: string | null;
  isImported: boolean;
}) {
  const apt = apartment?.trim();
  const hasFloor = floor !== null && floor !== undefined;

  if (!hasFloor && !apt) {
    if (isImported) return null;
    return (
      <div className="info" style={{ marginTop: 10 }}>
        <Icon name="alert" />
        <span>בעל המקלט לא ציין את הקומה והדירה. בהגעה לבניין חפשו שילוט, או פנו לבעל המקלט.</span>
      </div>
    );
  }

  const how = !hasFloor
    ? ''
    : (floor as number) > 0
      ? 'עלו במדרגות'
      : (floor as number) < 0
        ? 'רדו במדרגות'
        : 'הכניסה בקומת הקרקע';

  return (
    <div className="info" style={{ marginTop: 10 }}>
      <Icon name={hasFloor && (floor as number) < 0 ? 'arrow-down' : 'arrow-up'} />
      <span>
        <b>המקלט נמצא: {formatInside(floor, apt)}</b>
        {how && (
          <>
            <br />
            {how}
          </>
        )}
      </span>
    </div>
  );
}