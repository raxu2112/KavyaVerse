import PoemCard from './PoemCard';

/**
 * Compatibility wrapper preserving ShayariSheetCard imports while all poem and
 * shayari cards share the unified HandmadeScrollSheet letter design.
 */
export default function ShayariSheetCard({ poem }) {
  return <PoemCard poem={poem} />;
}
