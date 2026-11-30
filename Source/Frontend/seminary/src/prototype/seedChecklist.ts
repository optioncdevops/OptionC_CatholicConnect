import type { ChecklistItem } from './model'

/** The papers of an admission file (the application checklist, then the seminarian's Documents tab). */
const CHECKLIST: Omit<ChecklistItem, 'status' | 'fileName' | 'note'>[] = [
  { key: 'sponsorLetter', label: 'Sponsor Letter', required: true, restricted: false },
  { key: 'sacraments', label: 'Baptism And Confirmation Certificates', required: true, restricted: false },
  { key: 'transcripts', label: 'Academic Transcripts', required: true, restricted: false },
  { key: 'background', label: 'Background Check', required: true, restricted: false },
  { key: 'safeEnvironment', label: 'Safe Environment Training', required: true, restricted: false },
  { key: 'medical', label: 'Medical Report', required: true, restricted: false },
  { key: 'psychological', label: 'Psychological Report', required: true, restricted: true },
  { key: 'consent', label: 'Consent Form', required: true, restricted: false },
  { key: 'references', label: 'Testimonials And References', required: false, restricted: false },
]

/** The checklist of an application: the keys listed in `missing` are Missing, the rest Received (with a mock file name). */
export const buildChecklist = (missing: readonly string[], allMissing = false): ChecklistItem[] =>
  CHECKLIST.map((item) => {
    const isMissing = allMissing || missing.includes(item.key)
    return { ...item, status: isMissing ? 'Missing' : 'Received', fileName: isMissing ? null : `${item.key}.pdf`, note: null }
  })
