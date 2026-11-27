export const CONTENT_TYPES = [
  { value: 1, label: 'Kavita' },
  { value: 2, label: 'Shayari' },
  { value: 3, label: 'Thoughts' },
  { value: 4, label: 'Quotes' },
  { value: 5, label: 'Short Stories' },
  { value: 6, label: 'Articles' },
];

export const VISIBILITY_OPTIONS = [
  { value: 1, label: 'Public', description: 'Anyone can discover and read once published.' },
  { value: 2, label: 'Private', description: 'Only you and explicitly approved readers can view.' },
  { value: 3, label: 'Unlisted', description: 'Hidden from search; requires a direct share link.' },
];

export const PUBLICATION_STATUSES = [
  { value: 1, label: 'Draft' },
  { value: 2, label: 'Published' },
  { value: 3, label: 'Archived' },
];

export const LANGUAGES = ['English', 'Hindi', 'Gujarati'];

export const getContentTypeLabel = (value) =>
  CONTENT_TYPES.find((t) => t.value === Number(value))?.label || 'Kavita';

export const getVisibilityLabel = (value) =>
  VISIBILITY_OPTIONS.find((v) => v.value === Number(value))?.label || 'Public';

export const getPublicationStatusLabel = (value) =>
  PUBLICATION_STATUSES.find((s) => s.value === Number(value))?.label || 'Draft';
