import { useCallback, useMemo, useState } from 'react'
import { ChartColumn, CircleCheck, CirclePause, Eye, Pencil, Plus, Share2, Trash2 } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { SegmentedControl } from '@app/components/form'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { SurveyAvatar } from '../components/SurveyImage'
import { SurveyEventSelect } from '../components/SurveyEventSelect'
import { useDeleteSurvey, useSetSurveyStatus, useSurveyList } from '../hooks/useSurveys'
import type { SurveyFormState, SurveyResultsState, SurveyRow } from '../types/Survey.types'
import { SURVEY_AUDIENCES, audienceLabel, createdText, eventText, isPublished, statusLabel, statusTone, toSurveyQuery } from '../utils/surveyUtils'
import { SURVEY_CODES, SURVEY_STATUS_VALUES } from '../validators/Survey.validator'
import { ShareSurveyModal } from './partials/ShareSurveyModal'

const PAGE_TITLE = 'Surveys'

type SurveyTab = 'event' | 'default'

/**
 * Surveys: the surveys of the signed-in user's parish in two tabs (Event Surveys, Default Surveys), for the participants or as the staff
 * evaluation questionnaire, filtered by event on the first tab. The list is paged, searched (start of the title) and sorted on the server (the
 * column ids `title` and `created` are the sort keys the API whitelists). Add, Edit, Publish, Close, Share and Delete show only with Write;
 * Results show for every role that can read.
 */
export default function SurveyListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/surveys')
  const remove = useDeleteSurvey()
  const setStatus = useSetSurveyStatus()
  //#endregion

  //#region States
  const [tab, setTab] = useState<SurveyTab>('event')
  const [audience, setAudience] = useState<string>(SURVEY_CODES.audienceParticipants)
  const [eventFilter, setEventFilter] = useState<string | null>(null)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<SurveyRow | null>(null)
  const [toShare, setToShare] = useState<SurveyRow | null>(null)
  const [pendingStatus, setPendingStatus] = useState<{ row: SurveyRow; status: number } | null>(null)
  const scope = tab === 'event' ? SURVEY_CODES.scopeEvent : SURVEY_CODES.scopeDefault
  const { data, isLoading, isFetching, error } = useSurveyList(toSurveyQuery(scope, audience, eventFilter, state))
  //#endregion

  //#region Handlers
  const chooseTab = (next: SurveyTab) => {
    setTab(next)
    setState(INITIAL_TABLE_STATE)
  }

  const chooseAudience = (next: string) => {
    setAudience(next)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const chooseEvent = (next: string | null) => {
    setEventFilter(next)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const { mutate: mutateStatus } = setStatus
  /** Publish and Close ask first (Close stops answers, Publish opens the survey to attendees). */
  const changeStatus = useCallback((row: SurveyRow, status: number) => { setPendingStatus({ row, status }) }, [])

  const confirmStatus = () => {
    if (!pendingStatus) return
    mutateStatus({ id: pendingStatus.row.id, status: pendingStatus.status }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setPendingStatus(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setPendingStatus(null) },
    })
  }

  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SurveyRow>[]>(() => [
    { id: 'image', header: 'Image', enableSorting: false, cell: ({ row }) => <SurveyAvatar id={row.original.id} title={row.original.title} hasImage={row.original.hasImage} /> },
    { id: 'title', header: 'Survey Title', accessorKey: 'title' },
    { id: 'event', header: 'Event', accessorFn: (row) => eventText(row), enableSorting: false },
    { id: 'audience', header: 'Audience', accessorFn: (row) => audienceLabel(row), enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => statusLabel(row), enableSorting: false, cell: ({ row }) => <Badge tone={statusTone(row.original)} dot>{statusLabel(row.original)}</Badge> },
    { id: 'questionCount', header: 'Questions', accessorKey: 'questionCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'responseCount', header: 'Responses', accessorKey: 'responseCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'created', header: 'Created', accessorFn: (row) => createdText(row) },
    actionsColumn<SurveyRow>((row) => {
      const editState: SurveyFormState = { id: row.id }
      const resultsState: SurveyResultsState = { id: row.id, eventId: row.eventId ?? undefined }
      const results = { key: 'results', id: 'menuItemSurveyResults', label: 'Results', icon: <Icon as={ChartColumn} />, onSelect: () => { void navigate('/survey-results', { state: resultsState }) } }
      if (!access.canWrite) {
        return [{ key: 'view', id: 'menuItemViewSurvey', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/edit-survey', { state: editState }) } }, results]
      }
      const items = [{ key: 'edit', id: 'menuItemEditSurvey', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-survey', { state: editState }) } }, results]
      const published = isPublished(row)
      const statusItem = published
        ? { key: 'close', id: 'menuItemCloseSurvey', label: 'Close', icon: <Icon as={CirclePause} />, onSelect: () => { changeStatus(row, SURVEY_STATUS_VALUES.closed) } }
        : { key: 'publish', id: 'menuItemPublishSurvey', label: 'Publish', icon: <Icon as={CircleCheck} />, onSelect: () => { changeStatus(row, SURVEY_STATUS_VALUES.published) } }
      const shareItem = { key: 'share', id: 'menuItemShareSurvey', label: 'Share', icon: <Icon as={Share2} />, onSelect: () => { setToShare(row) } }
      const deleteItem = { key: 'delete', id: 'menuItemDeleteSurvey', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }
      return published ? [...items, statusItem, shareItem, deleteItem] : [...items, statusItem, deleteItem]
    }),
  ], [access.canWrite, navigate, changeStatus])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddSurvey" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-survey') }}>Add Survey</Button>
          </Show>
        }
      />
      <Tabs
        id="tabsSurveys"
        value={tab}
        onChange={chooseTab}
        items={[
          { key: 'event', id: 'tabEventSurveys', label: 'Event Surveys' },
          { key: 'default', id: 'tabDefaultSurveys', label: 'Default Surveys' },
        ]}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <SegmentedControl id="filterSurveyAudience" label="Audience" options={SURVEY_AUDIENCES.map((choice) => ({ value: choice.value, label: choice.label }))} value={audience} onChange={chooseAudience} />
        <Show when={tab === 'event'}>
          <SurveyEventSelect id="filterSurveyEvent" label="Filter By Event" placeholder="All events" value={eventFilter} onChange={chooseEvent} />
        </Show>
      </FilterBar>
      <DataTable
        id="tblSurveys"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search By Survey Title"
        exportFileName="surveys"
        emptyTitle="No Surveys Found"
        emptyDescription={access.canWrite ? 'Try a different search or filter, or add the first survey.' : 'Try a different search or filter.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ShareSurveyModal survey={toShare} pageTitle={PAGE_TITLE} onClose={() => { setToShare(null) }} />
      <ConfirmDialog
        id="dlgSurveyStatus"
        open={pendingStatus !== null}
        title={pendingStatus?.status === SURVEY_STATUS_VALUES.published ? 'Publish Survey' : 'Close Survey'}
        message={pendingStatus ? (pendingStatus.status === SURVEY_STATUS_VALUES.published ? `${pendingStatus.row.title} Will Be Published. Attendees Can Answer It.` : `${pendingStatus.row.title} Will Be Closed. Nobody Can Answer It Until It Is Published Again.`) : ''}
        confirmLabel={pendingStatus?.status === SURVEY_STATUS_VALUES.published ? 'Publish' : 'Close'}
        loading={setStatus.isPending}
        onConfirm={confirmStatus}
        onCancel={() => { setPendingStatus(null) }}
      />
      <ConfirmDialog
        id="dlgDeleteSurvey"
        open={toDelete !== null}
        title="Delete Survey"
        message={toDelete ? `${toDelete.title} Will Be Deleted. Its Responses Are Kept.` : ''}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
