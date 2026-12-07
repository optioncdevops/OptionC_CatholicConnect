import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import logoIcon from '@assets/brand/logo-icon.png'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, PrintableDocument } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useEvaluation } from '../hooks/useEvaluations'
import {
  CYCLE_TYPE_LABEL, DIMENSIONS, EVALUATIONS_PATHS, FORMATOR_KIND, RECOMMENDATION_LABEL, answerOf, criteriaOf, isReleased, narrativeOf, versionText,
} from '../utils/evaluationsUtils'

const PAGE_TITLE = 'Evaluation Report'

/** The released evaluation laid out for paper, from the data of `GetEvaluation`: the values, each dimension's ratings and narratives, the goals, the signatures and the confidentiality line. */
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
  const evaluation = detail?.evaluation
  const released = evaluation ? isReleased(evaluation.status) : false
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} breadcrumbs={[{ label: 'Evaluations', to: EVALUATIONS_PATHS.list }, { label: PAGE_TITLE }]} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={evaluation && !released}>
        <Alert tone="warning" title={PAGE_TITLE}>Only a released evaluation has a report.</Alert>
      </Show>
      {detail && evaluation && released ? (
        <PrintableDocument
          id="docEvaluationReport"
          title={joinFilled([CYCLE_TYPE_LABEL[evaluation.cycleType], 'Evaluation', evaluation.cycleName], ' ')}
          letterhead={['Seminary Formation Report', versionText(evaluation.versionNumber)]}
          logoSrc={logoIcon}
          logoAlt="Seminary Logo"
          intro={`Program of Priestly Formation evaluation of ${evaluation.seminarianName}.`}
          fields={[
            { id: 'txtPrintSeminarian', label: 'Seminarian', value: evaluation.seminarianName },
            { id: 'txtPrintSponsor', label: 'Sponsor', value: evaluation.sponsorName },
            { id: 'txtPrintStage', label: 'Stage', value: evaluation.stageName },
            { id: 'txtPrintYearLevel', label: 'Year Level', value: evaluation.yearLevel },
            { id: 'txtPrintFormator', label: 'Formator', value: evaluation.formatorName },
            { id: 'txtPrintRecommendation', label: 'Recommendation', value: evaluation.recommendation ? RECOMMENDATION_LABEL[evaluation.recommendation] : null },
            { id: 'txtPrintConditions', label: 'Conditions', value: evaluation.conditions, wide: true },
            { id: 'txtPrintReleasedTo', label: 'Released To', value: evaluation.sponsorName },
            { id: 'txtPrintReleasedOn', label: 'Released On', value: formatDate(evaluation.releasedAt) },
            { id: 'txtPrintGoals', label: 'Development Goals', value: evaluation.developmentGoals, wide: true },
            { id: 'txtPrintResponse', label: 'Seminarian Response', value: evaluation.seminarianRefused ? `Refused to sign. ${evaluation.seminarianResponse ?? ''}` : evaluation.seminarianResponse, wide: true },
          ]}
          notesLabel="Strengths And Areas For Growth"
          notes={(
            <Stack gap={2}>
              {DIMENSIONS.map((dimension) => {
                const narrative = narrativeOf(detail, dimension.id, FORMATOR_KIND)
                return (
                  <Text key={dimension.id} size="sm">
                    <Text as="strong" weight="semibold">{dimension.name}: </Text>
                    {narrative?.strengths || '-'} Growth: {narrative?.growthAreas || '-'}
                  </Text>
                )
              })}
            </Stack>
          )}
          tables={[
            ...DIMENSIONS.map((dimension) => ({
              id: `tblPrint${dimension.name}`, title: `${dimension.name} Dimension`, headers: ['Criterion', 'Rating'],
              rows: criteriaOf(detail, dimension.id).map((criterion) => [criterion.prompt, answerOf(detail, criterion.id, FORMATOR_KIND)?.ratingName ?? '-']),
            })),
            {
              id: 'tblPrintCourses', title: 'Academic Summary (Completed Courses)', headers: ['Course', 'Title', 'Area', 'Credits', 'Grade'], emptyText: 'No completed course.',
              rows: detail.courses.map((course) => [course.courseCode, course.title, course.areaName, String(course.creditsEarned), course.grade ?? course.passFail ?? '-']),
            },
          ]}
          signatures={[
            { id: 'txtSignFormator', label: 'Formator', name: evaluation.draftAuthorName ?? undefined },
            { id: 'txtSignAdmin', label: 'Admin', name: evaluation.adminSignedName ?? undefined },
            { id: 'txtSignSeminarian', label: 'Seminarian', name: evaluation.seminarianReadAt ? evaluation.seminarianName : (evaluation.seminarianRefused ? 'Refused To Sign' : undefined) },
          ]}
          issued={`Confidential - Released To Sponsor On ${formatDate(evaluation.releasedAt)}`}
          printButtonId="btnPrintReport"
          actions={back}
        />
      ) : back}
    </Stack>
  )
  //#endregion
}
