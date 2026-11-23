import { useEffect, useMemo, useState } from 'react'
import { ArrowLeftRight, Eye, Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, DataTablePagination, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { SegmentedControl, TextField } from '@app/components/form'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, EmptyState, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { appConfig } from '@app/config/app.config'
import { EventBand, useEventCurrency, EventMoreMenu } from '@modules/event-context'
import { SponsorAvatar } from '../components/SponsorLogo'
import { SponsorLockNotice } from '../components/SponsorLockNotice'
import { useDeleteSponsor, useSponsorList } from '../hooks/useSponsors'
import type { Sponsor, SponsorFormState } from '../types/Sponsor.types'
import { donationLabel, donationText, eventIdFromQuery, sponsorshipLabel, toSponsorQuery } from '../utils/sponsorUtils'
import { SponsorCards } from './partials/SponsorCards'
import { SponsorEventPicker } from './partials/SponsorEventPicker'

const PAGE_TITLE = 'Sponsors'

/** The two ways to see the list: the cards of the legacy page (the default) or the table. */
const LIST_VIEWS = [{ value: 'cards', label: 'Cards' }, { value: 'table', label: 'Table' }] as const

/**
 * Sponsors: the sponsors of one event of the signed-in user's parish. The event comes from the address (`/sponsors?eventId=12`); without it the
 * page shows the event picker (searched on the server). The list is paged, searched (start of the name) and sorted on the server (the column ids
 * `name` and `sponsorshipType` are the sort keys the API whitelists). Add, Edit and Delete show only with Write, for an event that is not
 * Completed and whose Sponsors module is on; otherwise the row opens the read-only form (View).
 */
export default function SponsorListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const access = useFeatureAccess('/sponsors')
  const remove = useDeleteSponsor()
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [view, setView] = useState<string>(LIST_VIEWS[0].value)
  const [searchText, setSearchText] = useState('')
  const debouncedSearch = useDebounce(searchText, appConfig.searchDebounceMs)
  const [toDelete, setToDelete] = useState<Sponsor | null>(null)
  const { data, isLoading, isFetching, error } = useSponsorList(toSponsorQuery(eventId, state))
  const currency = useEventCurrency(eventId)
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

  const addSponsor = () => {
    const formState: SponsorFormState = { eventId: eventId ?? 0 }
    void navigate('/add-sponsor', { state: formState })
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
  const columns = useMemo<ColumnDef<Sponsor>[]>(() => [
    { id: 'logo', header: 'Logo', enableSorting: false, cell: ({ row }) => <SponsorAvatar eventId={eventId ?? 0} sponsor={row.original} /> },
    { id: 'name', header: 'Sponsor Name', accessorKey: 'name' },
    { id: 'sponsorshipType', header: 'Type Of Sponsorship', accessorFn: (row) => sponsorshipLabel(row), cell: ({ row }) => <Badge tone="primary">{sponsorshipLabel(row.original)}</Badge> },
    { id: 'donationType', header: 'Type Of Donation', accessorFn: (row) => donationLabel(row), enableSorting: false },
    { id: 'donation', header: 'Donation', accessorFn: (row) => donationText(row, currency), enableSorting: false },
    actionsColumn<Sponsor>((row) => {
      const formState: SponsorFormState = { eventId: eventId ?? 0, id: row.id }
      return canChange
        ? [
            { key: 'edit', id: 'menuItemEditSponsor', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-sponsor', { state: formState }) } },
            { key: 'delete', id: 'menuItemDeleteSponsor', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : [{ key: 'view', id: 'menuItemViewSponsor', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/edit-sponsor', { state: formState }) } }]
    }),
  ], [eventId, canChange, currency, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuSponsorMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } }]} />
            <Show when={canChange}>
              <Button id="btnAddSponsor" startIcon={<Icon as={Plus} />} onClick={addSponsor}>Add Sponsor</Button>
            </Show>
          </Show>
        }
      />
      <Show when={eventId === undefined}>
        <SponsorEventPicker pageTitle={PAGE_TITLE} onPick={pickEvent} />
      </Show>
      <Show when={eventId !== undefined}>
        <Show when={error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={data}>
          <EventBand id="txtSponsorEventName" eventId={eventId} name={data?.eventName} />
          <SponsorLockNotice pageTitle={PAGE_TITLE} isCompleted={data?.isCompleted ?? false} isModuleEnabled={data?.isModuleEnabled ?? true} />
        </Show>
        <SegmentedControl id="rdoSponsorView" label="View" options={[...LIST_VIEWS]} value={view} onChange={setView} />
        {view === LIST_VIEWS[0].value ? (
          <Stack gap={4}>
            <Row justify="between" wrap>
              <TextField id="txtSearchSponsors" label="Search" value={searchText} onChange={(e) => { setSearchText(e.target.value) }} placeholder="Search By Sponsor Name" />
            </Row>
            <SponsorCards eventId={eventId ?? 0} items={data?.items ?? []} canChange={canChange} onEdit={(row) => { void navigate('/edit-sponsor', { state: { eventId: eventId ?? 0, id: row.id } }) }} onDelete={setToDelete} />
            <Show when={data !== undefined && data.items.length === 0 && !isFetching}>
              <EmptyState title="No Sponsors Found" description={state.search !== '' ? 'Try a different search.' : (canChange ? 'Add the first sponsor to get started.' : 'No sponsors have been added to this event.')} />
            </Show>
            <DataTablePagination id="sponsorsCards" pageIndex={state.pageIndex} pageSize={state.pageSize} total={data?.totalCount ?? 0} onPageChange={(pageIndex) => { setState((current) => ({ ...current, pageIndex })) }} onPageSizeChange={(pageSize) => { setState((current) => ({ ...current, pageSize, pageIndex: 0 })) }} />
          </Stack>
        ) : (
          <DataTable
            id="tblSponsors"
            actionsPlacement="end"
            columns={columns}
            data={data?.items ?? []}
            getRowId={(row) => String(row.id)}
            loading={isLoading || isFetching}
            searchPlaceholder="Search By Sponsor Name"
            exportFileName="sponsors"
            emptyTitle="No Sponsors Found"
            emptyDescription={state.search !== '' ? 'Try a different search.' : (canChange ? 'Add the first sponsor to get started.' : 'No sponsors have been added to this event.')}
            server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
          />
        )}
      </Show>
      <ConfirmDialog
        id="dlgDeleteSponsor"
        open={toDelete !== null}
        title="Delete Sponsor"
        message={toDelete ? `${toDelete.name} Will Be Deleted. This Cannot Be Undone.` : ''}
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
