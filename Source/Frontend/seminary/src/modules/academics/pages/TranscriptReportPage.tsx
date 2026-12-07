import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, PrintableDocument } from '@app/components/ui'
import { formatDate, todayIsoDate } from '@app/utilities/dateFormat'
import { useTranscript } from '../hooks/useAcademics'
import type { TranscriptLine } from '../types/Academics.types'
import { ACADEMICS_PATHS, creditsText, gradeText, semesterLabel } from '../utils/academicsUtils'

const PAGE_TITLE = 'Transcript'

/** The courses of a transcript grouped by semester, in the order the API gives them (oldest first). */
const groupBySemester = (lines: readonly TranscriptLine[]): TranscriptLine[][] =>
  [...lines.reduce((groups, line) => groups.set(line.semesterId, [...(groups.get(line.semesterId) ?? []), line]), new Map<number, TranscriptLine[]>()).values()]

/** The transcript on screen (printed by the browser): completed courses by academic year and semester with credit hours, the credit totals and the theology prerequisites (no GPA). */
export default function TranscriptReportPage() {
  //#region Hooks
  const navigate = useNavigate()
  const seminarianId = (useLocation().state as { seminarianId?: number } | null)?.seminarianId
  const { data, isLoading, error } = useTranscript(seminarianId)
  //#endregion

  //#region Render
  if (!seminarianId) return <Navigate to={ACADEMICS_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  const header = data?.header ?? null
  const lastRelease = data?.releases.at(0)
  const met = (have: number, need: number) => `${creditsText(have)} of ${creditsText(need)} credit hours (${have >= need ? 'Met' : 'Not Met'})`
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={header ? `${PAGE_TITLE} · ${header.name}` : PAGE_TITLE} breadcrumbs={[{ label: 'Academics', to: ACADEMICS_PATHS.list }, { label: PAGE_TITLE }]} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {data && header ? (
        <PrintableDocument
          id="docTranscript"
          title="Academic Transcript"
          letterhead={[header.seminaryName, 'Office Of The Academic Dean']}
          intro="Completed courses: a passing grade in a locked semester. Only the grade is recorded; no GPA is calculated."
          fields={[
            { id: 'txtTranscriptName', label: 'Seminarian', value: header.name },
            { id: 'txtTranscriptNumber', label: 'Seminarian Number', value: header.seminarianNumber },
            { id: 'txtTranscriptBirth', label: 'Date Of Birth', value: formatDate(header.dateOfBirth) },
            { id: 'txtTranscriptSponsor', label: 'Sponsor', value: header.sponsorName ?? '' },
            { id: 'txtTranscriptStage', label: 'Stage And Year Level', value: [header.stageName, header.yearLevel].filter(Boolean).join(' · ') },
            { id: 'txtTranscriptCredits', label: 'Credit Hours Completed', value: creditsText(header.totalCredits) },
            { id: 'txtTranscriptPhilosophy', label: 'Philosophy Prerequisite', value: met(header.philosophyCredits, header.philosophyNeeded) },
            { id: 'txtTranscriptTheology', label: 'Undergraduate Theology Prerequisite', value: met(header.theologyCredits, header.theologyNeeded) },
            { id: 'txtTranscriptRelease', label: 'Released To Sponsor', value: lastRelease ? `${formatDate(lastRelease.releasedAt)}${lastRelease.releasedBy ? ` by ${lastRelease.releasedBy}` : ''}` : 'Not Released' },
          ]}
          tables={groupBySemester(data.lines).map((group, index) => ({
            id: `tblTranscriptGroup${String(index)}`,
            title: `${group[0] ? semesterLabel(group[0]) : ''} · ${creditsText(group.reduce((total, line) => total + (line.creditsEarned ?? 0), 0))} Credit Hours`,
            headers: ['Code', 'Title', 'Area', 'Credit Hours', 'Grade'],
            rows: group.map((line) => [line.courseCode, line.title, line.areaName, creditsText(line.creditHours), gradeText(line)]),
          }))}
          notesLabel="Confidential"
          notes="Grades are protected under FERPA. This transcript is released only to the sponsor with the seminarian's signed consent."
          issued={`Printed On ${formatDate(todayIsoDate())}`}
          signatures={[{ id: 'txtSignatureDean', label: 'Academic Dean' }, { id: 'txtSignatureRector', label: 'Rector' }]}
          printButtonId="btnPrintTranscript"
          actions={<Button id="btnBackToAcademics" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(-1) }}>Back</Button>}
        />
      ) : null}
    </Stack>
  )
  //#endregion
}
