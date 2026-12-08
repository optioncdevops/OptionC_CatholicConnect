import { useCallback, useMemo, useState, type ReactNode } from 'react'
import { ChartColumn, CircleCheck, CirclePause, Eye, Pencil, Plus, Share2, Trash2, User, UserCheck, UserCog, Users } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { FilterBar, PageHeader, Show, Stack, PagePanel } from '@app/components/layout'
import { Alert, Badge, Button, ButtonNavbar, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { SurveyAvatar } from '../components/SurveyImage'
import { SurveyEventSelect } from '../components/SurveyEventSelect'
import { useDeleteSurvey, useSetSurveyStatus, useSurveyList } from '../hooks/useSurveys'
import type { SurveyFormState, SurveyListViewKey, SurveyResultsState, SurveyRow } from '../types/Survey.types'
import { SURVEY_LIST_VIEWS, audienceLabel, createdText, eventText, isPublished, statusLabel, statusTone, surveyListView, toSurveyQuery } from '../utils/surveyUtils'
import { SURVEY_STATUS_VALUES } from '../validators/Survey.validator'
import { ShareSurveyModal } from './partials/ShareSurveyModal'

/** The icon at the end of each list button, by view key. */
const VIEW_ICONS: Record<SurveyListViewKey, ReactNode> = {
  eventParticipants: <Icon as={Users} />,
  eventStaff: <Icon as={UserCog} />,
  defaultParticipants: <Icon as={User} />,
  defaultStaff: <Icon as={UserCheck} />,
}

const PAGE_TITLE = 'Surveys'

/** A published survey has up to five row actions: Edit and Results stay as icons, the rest open from the row's "..." menu, so the Actions column stays narrow (QA D22). */
const SURVEY_MAX_ROW_ACTIONS = 3

/**
 * Surveys: the surveys of the signed-in user's parish in one row of four tabs (Event Participants, Event Staff, Default Participants, Default Staff: who the
 * survey is for, then who answers it; the line under the title says which one is shown), filtered by event on the two event tabs. The list is paged, searched (start of the title) and sorted on the server (the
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
  const [viewKey, setViewKey] = useState<SurveyListViewKey>('eventParticipants')
  const [eventFilter, setEventFilter] = useState<string | null>(null)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<SurveyRow | null>(null)
  const [toShare, setToShare] = useState<SurveyRow | null>(null)
  const [pendingStatus, setPendingStatus] = useState<{ row: SurveyRow; status: number } | null>(null)
  const view = surveyListView(viewKey)
  const isEventView = view.key === 'eventParticipants' || view.key === 'eventStaff'
  const { data, isLoading, isFetching, error } = useSurveyList(toSurveyQuery(view.scope, view.audience, isEventView ? eventFilter : null, state))
  //#endregion

  //#region Handlers
  const chooseView = (next: SurveyListViewKey) => {
    setViewKey(next)
    setState(INITIAL_TABLE_STATE)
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
      const edit = { key: 'edit', id: 'menuItemEditSurvey', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-survey', { state: editState }) } }
      const published = isPublished(row)
      const statusItem = published
        ? { key: 'close', id: 'menuItemCloseSurvey', label: 'Close', icon: <Icon as={CirclePause} />, onSelect: () => { changeStatus(row, SURVEY_STATUS_VALUES.closed) } }
        : { key: 'publish', id: 'menuItemPublishSurvey', label: 'Publish', icon: <Icon as={CircleCheck} />, onSelect: () => { changeStatus(row, SURVEY_STATUS_VALUES.published) } }
      const shareItem = { key: 'share', id: 'menuItemShareSurvey', label: 'Share', icon: <Icon as={Share2} />, onSelect: () => { setToShare(row) } }
      const deleteItem = { key: 'delete', id: 'menuItemDeleteSurvey', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }
      // Edit, Delete, then the other actions (owner order 2026-12-07).
      return published ? [edit, deleteItem, results, statusItem, shareItem] : [edit, deleteItem, results, statusItem]
    }, undefined, SURVEY_MAX_ROW_ACTIONS),
  ], [access.canWrite, navigate, changeStatus])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddSurvey" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-survey') }}>Add Survey</Button>
          </Show>
        }
      />
      <PagePanel>
      <ButtonNavbar
        id="navSurveys"
        ariaLabel="Choose Survey List"
        value={viewKey}
        onChange={chooseView}
        items={SURVEY_LIST_VIEWS.map((item) => ({ key: item.key, id: item.id, label: item.label, icon: VIEW_ICONS[item.key] }))}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={isEventView}>
        <FilterBar>
          <SurveyEventSelect id="filterSurveyEvent" label="Filter By Event" placeholder="All events" value={eventFilter} onChange={chooseEvent} />
        </FilterBar>
      </Show>
      <DataTable
        level="secondary"
        id="tblSurveys"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="surveys"
        initiallyHidden={['audience', 'questionCount']}
        emptyTitle="No Surveys Found"
        emptyDescription={access.canWrite ? 'Try a different search or filter, or add the first survey.' : 'Try a different search or filter.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      </PagePanel>
      <ShareSurveyModal survey={toShare} pageTitle={PAGE_TITLE} onClose={() => { setToShare(null) }} />
      <ConfirmDialog
        id="dlgSurveyStatus"
        open={pendingStatus !== null}
        title={pendingStatus?.status === SURVEY_STATUS_VALUES.published ? 'Publish Survey' : 'Close Survey'}
        message={pendingStatus?.status === SURVEY_STATUS_VALUES.published ? 'Are you sure to publish this Survey? Attendees can answer it.' : 'Are you sure to close this Survey? Nobody can answer it until it is published again.'}
        recordName={pendingStatus?.row.title}
        confirmLabel={pendingStatus?.status === SURVEY_STATUS_VALUES.published ? 'Publish' : 'Close'}
        tone={pendingStatus?.status === SURVEY_STATUS_VALUES.published ? 'primary' : 'warning'}
        loading={setStatus.isPending}
        onConfirm={confirmStatus}
        onCancel={() => { setPendingStatus(null) }}
      />
      <ConfirmDialog
        id="dlgDeleteSurvey"
        open={toDelete !== null}
        title="Delete Survey"
        message="Are you sure to delete this Survey? Its responses are kept."
        recordName={toDelete?.title}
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
