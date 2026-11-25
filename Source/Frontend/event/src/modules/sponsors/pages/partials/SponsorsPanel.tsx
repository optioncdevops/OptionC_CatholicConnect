import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, PrimaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useEventCurrency } from '@modules/event-context'
import { SponsorAvatar } from '../../components/SponsorLogo'
import { SponsorLockNotice } from '../../components/SponsorLockNotice'
import { useDeleteSponsor, useSponsorList } from '../../hooks/useSponsors'
import type { Sponsor, SponsorFormState } from '../../types/Sponsor.types'
import { donationLabel, donationText, sponsorshipLabel, toSponsorQuery } from '../../utils/sponsorUtils'

export interface SponsorsPanelProps {
  /** The event whose sponsors are shown. */
  eventId: number
  /** The title of the page the panel sits on: the title of every toast and alert (rule F-11). */
  pageTitle: string
}

/**
 * The Sponsors section of the Speakers And Sponsors page: the sponsors of one event, paged, searched (start of the name) and sorted on the server (the column ids
 * `name` and `sponsorshipType` are the sort keys the API whitelists), as cards (default) or a table. Add, Edit and Delete show only with Write, for an event that is not
 * Completed and whose Sponsors module is on; otherwise the row opens the read-only form (View).
 */
export function SponsorsPanel({ eventId, pageTitle }: SponsorsPanelProps) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/sponsors')
  const remove = useDeleteSponsor()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<Sponsor | null>(null)
  const { data, isLoading, isFetching, error } = useSponsorList(toSponsorQuery(eventId, state))
  const currency = useEventCurrency(eventId)
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted && data.isModuleEnabled
  //#endregion

  //#region Handlers
  const addSponsor = () => {
    const formState: SponsorFormState = { eventId }
    void navigate('/add-sponsor', { state: formState })
  }

  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate({ eventId, id: toDelete.id }, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<Sponsor>[]>(() => [
    { id: 'logo', header: 'Logo', enableSorting: false, cell: ({ row }) => <SponsorAvatar eventId={eventId} sponsor={row.original} /> },
    { id: 'name', header: 'Sponsor Name', accessorKey: 'name' },
    { id: 'sponsorshipType', header: 'Type Of Sponsorship', accessorFn: (row) => sponsorshipLabel(row), cell: ({ row }) => <Badge tone="primary">{sponsorshipLabel(row.original)}</Badge> },
    { id: 'donationType', header: 'Type Of Donation', accessorFn: (row) => donationLabel(row), enableSorting: false },
    { id: 'donation', header: 'Donation', accessorFn: (row) => donationText(row, currency), enableSorting: false },
    actionsColumn<Sponsor>((row) => {
      const formState: SponsorFormState = { eventId, id: row.id }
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
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={data}>
        <SponsorLockNotice pageTitle={pageTitle} isCompleted={data?.isCompleted ?? false} isModuleEnabled={data?.isModuleEnabled ?? true} />
      </Show>
      <PrimaryCard
        id="sectionSponsors"
        title="Sponsors"
        actions={
          <Show when={canChange}>
            <Button id="btnAddSponsor" startIcon={<Icon as={Plus} />} onClick={addSponsor}>Add Sponsor</Button>
          </Show>
        }
        flush
      >
        <DataTable
          id="tblSponsors"
          embedded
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
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
