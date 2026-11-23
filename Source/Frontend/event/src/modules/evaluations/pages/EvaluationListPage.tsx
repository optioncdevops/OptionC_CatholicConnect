import { useMemo, useState } from 'react'
import { ChartColumn, ClipboardCheck } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Icon, TextLink } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useEvaluationEventCounts, useEvaluationForm, useEvaluationList } from '../hooks/useEvaluations'
import type { EvaluationRow, EvaluationState } from '../types/Evaluation.types'
import { emptyEvaluationText, myEvaluationText, startsAtText, toEvaluationQuery } from '../utils/evaluationUtils'

const PAGE_TITLE = 'Event Evaluations'

/**
 * Event Evaluations: the events of the signed-in user's parish with the number of staff evaluations and the user's own. The list is paged,
 * searched (start of the event name) and sorted on the server (the column ids `name` and `start` are the sort keys the API whitelists). Evaluate
 * shows only with Write; Results show for every role that can read.
 */
export default function EvaluationListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/event-evaluations')
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useEvaluationList(toEvaluationQuery(state))
  // One small call tells whether an evaluation form is published (the form belongs to the parish, not to an event): Evaluate and Results are off when it is not.
  const probe = useEvaluationForm(data?.items[0]?.eventId ?? 0)
  const formMissing = probe.isError
  // The empty-state help (how many events are ongoing or upcoming) is asked for only when the list is empty and not searched.
  const isEmptyList = data?.totalCount === 0 && state.search === ''
  const eventCounts = useEvaluationEventCounts(isEmptyList)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<EvaluationRow>[]>(() => [
    { id: 'name', header: 'Event', accessorKey: 'eventName' },
    { id: 'start', header: 'Starts', accessorFn: (row) => startsAtText(row) },
    { id: 'evaluationCount', header: 'Evaluations', accessorKey: 'evaluationCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'myEvaluation', header: 'My Evaluation', accessorFn: (row) => myEvaluationText(row), enableSorting: false },
    actionsColumn<EvaluationRow>((row) => {
      const eventState: EvaluationState = { eventId: row.eventId }
      const results = { key: 'results', id: 'menuItemEventEvaluationResults', label: 'Results', disabled: formMissing, icon: <Icon as={ChartColumn} />, onSelect: () => { void navigate('/event-evaluation-results', { state: eventState }) } }
      const evaluate = { key: 'evaluate', id: 'menuItemEvaluateEvent', label: row.myEvaluationAt === null ? 'Evaluate' : 'Update My Evaluation', disabled: formMissing, icon: <Icon as={ClipboardCheck} />, onSelect: () => { void navigate('/evaluate-event', { state: eventState }) } }
      return access.canWrite ? [evaluate, results] : [results]
    }),
  ], [access.canWrite, formMissing, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description="Only completed events can be evaluated." />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={formMissing}>
        <Alert tone="info" title={PAGE_TITLE}>{errorMessage(probe.error)}</Alert>
      </Show>
      <DataTable
        id="tblEventEvaluations"
        actionsPlacement="end"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.eventId)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search By Event Name"
        exportFileName="event-evaluations"
        emptyTitle={isEmptyList ? 'No Completed Events Yet' : 'No Events Found'}
        emptyDescription={isEmptyList ? emptyEvaluationText(eventCounts) : 'Try a different search.'}
        emptyAction={isEmptyList ? <TextLink id="lnkEvaluationGoToEvents" to="/events">Go To Events</TextLink> : undefined}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
