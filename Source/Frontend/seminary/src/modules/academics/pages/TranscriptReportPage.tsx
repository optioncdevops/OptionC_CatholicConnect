import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, PrintableDocument } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useTranscript } from '../hooks/useAcademics'
import { ACADEMICS_PATHS, ACADEMICS_TODAY } from '../utils/academicsUtils'

const PAGE_TITLE = 'Transcript'

/** The printable transcript: completed courses by academic year and semester with credit hours, the credit totals and the theology prerequisites (no GPA). */
export default function TranscriptReportPage() {
  //#region Hooks
  const navigate = useNavigate()
  const seminarianId = (useLocation().state as { seminarianId?: number } | null)?.seminarianId
  const { data, isLoading, error } = useTranscript(seminarianId)
  //#endregion

  //#region Render
  if (!seminarianId) return <Navigate to={ACADEMICS_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  const lastRelease = data?.releases.at(-1)
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={data ? `${PAGE_TITLE} · ${data.name}` : PAGE_TITLE} breadcrumbs={[{ label: 'Academics', to: ACADEMICS_PATHS.list }, { label: PAGE_TITLE }]} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {data ? (
        <PrintableDocument
          id="docTranscript"
          title="Academic Transcript"
          letterhead={[data.seminary, 'Office Of The Academic Dean']}
          intro="Completed courses: a passing grade in a locked semester. Only the grade is recorded; no GPA is calculated."
          fields={[
            { id: 'txtTranscriptName', label: 'Seminarian', value: data.name },
            { id: 'txtTranscriptBirth', label: 'Date Of Birth', value: formatDate(data.dateOfBirth) },
            { id: 'txtTranscriptSponsor', label: 'Sponsor', value: data.sponsor },
            { id: 'txtTranscriptStage', label: 'Stage And Year Level', value: `${data.stage} · ${data.yearLevel}` },
            { id: 'txtTranscriptCredits', label: 'Credit Hours Completed', value: intToText(data.credits.total) },
            { id: 'txtTranscriptPhilosophy', label: 'Philosophy Prerequisite', value: `${intToText(data.prerequisites.philosophy.have)} of ${intToText(data.prerequisites.philosophy.need)} credit hours (${data.prerequisites.philosophy.ok ? 'Met' : 'Not Met'})` },
            { id: 'txtTranscriptTheology', label: 'Undergraduate Theology Prerequisite', value: `${intToText(data.prerequisites.theology.have)} of ${intToText(data.prerequisites.theology.need)} credit hours (${data.prerequisites.theology.ok ? 'Met' : 'Not Met'})` },
            { id: 'txtTranscriptRelease', label: 'Released To Sponsor', value: lastRelease ? `${formatDate(lastRelease.releasedOn)} to ${lastRelease.releasedTo}` : 'Not Released' },
          ]}
          tables={data.groups.map((group, index) => ({
            id: `tblTranscriptGroup${String(index)}`,
            title: `${group.term} ${group.year} · ${intToText(group.credits)} Credit Hours`,
            headers: ['Code', 'Title', 'Area', 'Credit Hours', 'Grade'],
            rows: group.courses.map((course) => [course.code, course.title, course.area, intToText(course.credits), course.grade]),
          }))}
          notesLabel="Confidential"
          notes="Grades are protected under FERPA. This transcript is released only to the sponsor with the seminarian's signed consent."
          issued={`Printed On ${formatDate(ACADEMICS_TODAY)}`}
          signatures={[{ id: 'txtSignatureDean', label: 'Academic Dean' }, { id: 'txtSignatureRector', label: 'Rector' }]}
          printButtonId="btnPrintTranscript"
          actions={<Button id="btnBackToAcademics" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(-1) }}>Back</Button>}
        />
      ) : null}
    </Stack>
  )
  //#endregion
}
