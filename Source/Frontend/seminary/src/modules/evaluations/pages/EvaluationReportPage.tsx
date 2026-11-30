import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import logoIcon from '@assets/brand/logo-icon.png'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, PrintableDocument } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useEvaluation } from '../hooks/useEvaluations'
import { EVALUATIONS_PATHS, ratingLabel } from '../utils/evaluationsUtils'

const PAGE_TITLE = 'Evaluation Report'

/** The released evaluation laid out for paper (Print PDF): the values, each dimension's ratings and narratives, the goals, the signatures and the confidentiality line. */
export default function EvaluationReportPage() {
  //#region Hooks
  const navigate = useNavigate()
  const id = (useLocation().state as { id?: number } | null)?.id
  const { data: detail, isLoading, error } = useEvaluation(id)
  //#endregion

  //#region Render
  if (!id) return <Navigate to={EVALUATIONS_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  const back = <Button id="btnBackToEvaluation" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(EVALUATIONS_PATHS.details, { state: { id } }) }}>Back</Button>
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} breadcrumbs={[{ label: 'Evaluations', to: EVALUATIONS_PATHS.list }, { label: PAGE_TITLE }]} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={detail && !detail.permissions.canPrint}>
        <Alert tone="warning" title={PAGE_TITLE}>Only a released evaluation can be printed.</Alert>
      </Show>
      {detail?.permissions.canPrint ? (
        <PrintableDocument
          id="docEvaluationReport"
          title={`${detail.cycle.type} Evaluation ${detail.cycle.year}`}
          letterhead={[detail.sponsor ? 'Seminary Formation Report' : null, `Version ${intToText(detail.version)}`]}
          logoSrc={logoIcon}
          logoAlt="Seminary Logo"
          intro={`Program of Priestly Formation evaluation of ${detail.seminarian}.`}
          fields={[
            { id: 'txtPrintSeminarian', label: 'Seminarian', value: detail.seminarian },
            { id: 'txtPrintSponsor', label: 'Sponsor', value: detail.sponsor },
            { id: 'txtPrintStage', label: 'Stage', value: detail.stage },
            { id: 'txtPrintYearLevel', label: 'Year Level', value: detail.yearLevel },
            { id: 'txtPrintFormator', label: 'Formator', value: detail.formator },
            { id: 'txtPrintRecommendation', label: 'Recommendation', value: detail.recommendation },
            { id: 'txtPrintReleasedTo', label: 'Released To', value: detail.releasedTo },
            { id: 'txtPrintReleasedOn', label: 'Released On', value: formatDate(detail.releasedOn) },
            { id: 'txtPrintGoals', label: 'Development Goals', value: detail.goals, wide: true },
            { id: 'txtPrintResponse', label: 'Seminarian Response', value: detail.refusedToSign ? `Refused to sign. ${detail.seminarianResponse ?? ''}` : detail.seminarianResponse, wide: true },
          ]}
          notesLabel="Strengths And Areas For Growth"
          notes={(
            <Stack gap={2}>
              {detail.template.dimensions.map((dimension) => (
                <Text key={dimension.name} size="sm">
                  <Text as="strong" weight="semibold">{dimension.name}: </Text>
                  {detail.dimensions[dimension.name]?.strengths || '-'} Growth: {detail.dimensions[dimension.name]?.growth || '-'}
                </Text>
              ))}
            </Stack>
          )}
          tables={[
            ...detail.template.dimensions.map((dimension) => ({
              id: `tblPrint${dimension.name}`, title: `${dimension.name} Dimension`, headers: ['Criterion', 'Rating'],
              rows: dimension.criteria.map((criterion) => [criterion, ratingLabel(detail.template, detail.dimensions[dimension.name]?.ratings[criterion])]),
            })),
            {
              id: 'tblPrintCourses', title: 'Academic Summary (Completed Courses)', headers: ['Course', 'Title', 'Semester', 'Credits', 'Grade'], emptyText: 'No completed course.',
              rows: detail.intellectual.courses.map((course) => [course.code, course.title, `${course.term} ${course.year}`, intToText(course.credits), course.grade]),
            },
          ]}
          signatures={[
            { id: 'txtSignFormator', label: 'Formator', name: detail.signatures.formator?.name },
            { id: 'txtSignAdmin', label: 'Admin', name: detail.signatures.admin?.name },
            { id: 'txtSignSeminarian', label: 'Seminarian', name: detail.signatures.seminarian?.name ?? (detail.refusedToSign ? 'Refused To Sign' : undefined) },
          ]}
          issued={`Confidential - Released To Sponsor On ${formatDate(detail.releasedOn)}`}
          printButtonId="btnPrintReport"
          actions={back}
        />
      ) : back}
    </Stack>
  )
  //#endregion
}
