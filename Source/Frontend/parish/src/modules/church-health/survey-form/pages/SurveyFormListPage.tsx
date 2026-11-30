import { useMemo, useState } from 'react'
import { ClipboardCheck, Eye } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useOpenSurveys } from '../hooks/useSurveyForm'
import type { OpenSurvey } from '../types/SurveyForm.types'
import { toOpenSurveyQuery } from '../utils/surveyFormUtils'

const PAGE_TITLE = 'Survey Form'

/**
 * Survey Form (legacy `survey-questions`): the open surveys of the parish (active, with questions), paged and searched on the server, with whether the
 * signed-in user answered each. Answer opens the form of a survey; an answered survey opens read only (one response per person and survey, P71).
 */
export default function SurveyFormListPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useOpenSurveys(toOpenSurveyQuery(state))
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<OpenSurvey>[]>(() => [
    { id: 'name', header: 'Survey Name', accessorKey: 'name', enableSorting: false },
    { id: 'description', header: 'Description', accessorFn: (row) => row.description ?? '-', enableSorting: false },
    { id: 'questions', header: 'Questions', accessorKey: 'questionCount', enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => (row.answered ? 'Answered' : 'Not Answered'), enableSorting: false, cell: ({ row }) => (
      <Badge tone={row.original.answered ? 'success' : 'warning'} dot>{row.original.answered ? `Answered ${formatDate(row.original.submittedAt)}` : 'Not Answered'}</Badge>
    ) },
    actionsColumn<OpenSurvey>((row) => [
      row.answered
        ? { key: 'view', id: 'menuItemViewSurveyAnswers', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/answer-survey', { state: { id: row.id } }) } }
        : { key: 'answer', id: 'menuItemAnswerSurvey', label: 'Answer', icon: <Icon as={ClipboardCheck} />, onSelect: () => { void navigate('/answer-survey', { state: { id: row.id } }) } },
    ]),
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblOpenSurveys"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/answer-survey', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        columnMenu={false}
        emptyTitle="No Open Surveys"
        emptyDescription="There is no survey to answer right now."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
