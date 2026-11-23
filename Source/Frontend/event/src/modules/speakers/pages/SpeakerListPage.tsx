import { useEffect, useMemo, useState } from 'react'
import { ArrowLeftRight, Eye, Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, DataTablePagination, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { SegmentedControl, TextField } from '@app/components/form'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, EmptyState, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { appConfig } from '@app/config/app.config'
import { EventBand, EventMoreMenu } from '@modules/event-context'
import { SpeakerAvatar } from '../components/SpeakerLogo'
import { SpeakerLockNotice } from '../components/SpeakerLockNotice'
import { useDeleteSpeaker, useSpeakerList } from '../hooks/useSpeakers'
import type { Speaker, SpeakerFormState } from '../types/Speaker.types'
import { eventIdFromQuery, speakerName, toSpeakerQuery } from '../utils/speakerUtils'
import { SpeakerCards } from './partials/SpeakerCards'
import { SpeakerEventPicker } from './partials/SpeakerEventPicker'

const PAGE_TITLE = 'Speakers'

/** The two ways to see the list: the cards of the legacy page (the default) or the table. */
const LIST_VIEWS = [{ value: 'cards', label: 'Cards' }, { value: 'table', label: 'Table' }] as const

/**
 * Speakers: the speakers of one event of the signed-in user's parish. The event comes from the address (`/speakers?eventId=12`); without it the
 * page shows the event picker (searched on the server). The list is paged, searched (start of the first or last name) and sorted on the server
 * (the column ids `name` and `email` are the sort keys the API whitelists). Add, Edit and Delete show only with Write, for an event that is not
 * Completed and whose Speakers module is on; otherwise the row opens the read-only form (View).
 */
export default function SpeakerListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const access = useFeatureAccess('/speakers')
  const remove = useDeleteSpeaker()
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [view, setView] = useState<string>(LIST_VIEWS[0].value)
  const [searchText, setSearchText] = useState('')
  const debouncedSearch = useDebounce(searchText, appConfig.searchDebounceMs)
  const [toDelete, setToDelete] = useState<Speaker | null>(null)
  const { data, isLoading, isFetching, error } = useSpeakerList(toSpeakerQuery(eventId, state))
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted && data.isModuleEnabled
  //#endregion

  //#region Effects
  useEffect(() => {
    if (view === LIST_VIEWS[0].value) setState((current) => (current.search === debouncedSearch ? current : { ...current, search: debouncedSearch, pageIndex: 0 }))
  }, [debouncedSearch, view])
  //#endregion

  //#region Handlers
  const pickEvent = (id: number) => {
    setState(INITIAL_TABLE_STATE)
    setParams({ eventId: String(id) })
  }

  const addSpeaker = () => {
    const formState: SpeakerFormState = { eventId: eventId ?? 0 }
    void navigate('/add-speaker', { state: formState })
  }

  const confirmDelete = () => {
    if (!toDelete || eventId === undefined) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate({ eventId, id: toDelete.id }, {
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
  const columns = useMemo<ColumnDef<Speaker>[]>(() => [
    { id: 'logo', header: 'Photo', enableSorting: false, cell: ({ row }) => <SpeakerAvatar eventId={eventId ?? 0} speaker={row.original} /> },
    { id: 'name', header: 'Name', accessorFn: (row) => speakerName(row) },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'jobTitle', header: 'Job Title', accessorKey: 'jobTitle', enableSorting: false },
    { id: 'organization', header: 'Organization', accessorKey: 'organization', enableSorting: false },
    actionsColumn<Speaker>((row) => {
      const formState: SpeakerFormState = { eventId: eventId ?? 0, id: row.id }
      return canChange
        ? [
            { key: 'edit', id: 'menuItemEditSpeaker', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-speaker', { state: formState }) } },
            { key: 'delete', id: 'menuItemDeleteSpeaker', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : [{ key: 'view', id: 'menuItemViewSpeaker', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/edit-speaker', { state: formState }) } }]
    }),
  ], [eventId, canChange, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuSpeakerMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } }]} />
            <Show when={canChange}>
              <Button id="btnAddSpeaker" startIcon={<Icon as={Plus} />} onClick={addSpeaker}>Add Speaker</Button>
            </Show>
          </Show>
        }
      />
      <Show when={eventId === undefined}>
        <SpeakerEventPicker pageTitle={PAGE_TITLE} onPick={pickEvent} />
      </Show>
      <Show when={eventId !== undefined}>
        <Show when={error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={data}>
          <EventBand id="txtSpeakerEventName" eventId={eventId} name={data?.eventName} />
          <SpeakerLockNotice pageTitle={PAGE_TITLE} isCompleted={data?.isCompleted ?? false} isModuleEnabled={data?.isModuleEnabled ?? true} />
        </Show>
        <SegmentedControl id="rdoSpeakerView" label="View" options={[...LIST_VIEWS]} value={view} onChange={setView} />
        {view === LIST_VIEWS[0].value ? (
          <Stack gap={4}>
            <Row justify="between" wrap>
              <TextField id="txtSearchSpeakers" label="Search" value={searchText} onChange={(e) => { setSearchText(e.target.value) }} placeholder="Search By Speaker Name" />
            </Row>
            <SpeakerCards eventId={eventId ?? 0} items={data?.items ?? []} canChange={canChange} onEdit={(row) => { void navigate('/edit-speaker', { state: { eventId: eventId ?? 0, id: row.id } }) }} onDelete={setToDelete} />
            <Show when={data !== undefined && data.items.length === 0 && !isFetching}>
              <EmptyState title="No Speakers Found" description={state.search !== '' ? 'Try a different search.' : (canChange ? 'Add the first speaker to get started.' : 'No speakers have been added to this event.')} />
            </Show>
            <DataTablePagination id="speakersCards" pageIndex={state.pageIndex} pageSize={state.pageSize} total={data?.totalCount ?? 0} onPageChange={(pageIndex) => { setState((current) => ({ ...current, pageIndex })) }} onPageSizeChange={(pageSize) => { setState((current) => ({ ...current, pageSize, pageIndex: 0 })) }} />
          </Stack>
        ) : (
          <DataTable
            id="tblSpeakers"
            actionsPlacement="end"
            columns={columns}
            data={data?.items ?? []}
            getRowId={(row) => String(row.id)}
            loading={isLoading || isFetching}
            searchPlaceholder="Search By First Or Last Name"
            exportFileName="speakers"
            emptyTitle="No Speakers Found"
            emptyDescription={state.search !== '' ? 'Try a different search.' : (canChange ? 'Add the first speaker to get started.' : 'No speakers have been added to this event.')}
            server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
          />
        )}
      </Show>
      <ConfirmDialog
        id="dlgDeleteSpeaker"
        open={toDelete !== null}
        title="Delete Speaker"
        message={toDelete ? `${speakerName(toDelete)} Will Be Deleted. This Cannot Be Undone.` : ''}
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
