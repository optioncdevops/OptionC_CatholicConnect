import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Show } from '@app/components/layout'
import { Alert, SecondaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useInvitationList } from '../../hooks/usePromotions'
import type { Invitation } from '../../types/Promotion.types'
import { statusText, toInvitationQuery } from '../../utils/promotionUtils'
import { SendInvitationForm } from './SendInvitationForm'
import { FormPanelSection } from '@app/components/form'

export interface InvitationsPanelProps {
  /** The event whose invitations are shown and sent. */
  eventId: number
  /** The title of the page the panel sits on: the title of every toast and alert (rule F-11). */
  pageTitle: string
}

/**
 * The Send Invitations section of the Promotions page (the Events right): the Send Invitation form and the history of the addresses already invited to one event, paged,
 * searched (start of the address) and sorted (`createdAt`, `email`) on the server, newest first. The form shows only with Write, for an event that is not Completed.
 * Mail sending is off in every environment for now: the API says so after a send.
 */
export function InvitationsPanel({ eventId, pageTitle }: InvitationsPanelProps) {
  //#region Hooks
  const access = useFeatureAccess('/events')
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useInvitationList(toInvitationQuery(eventId, state))
  //#endregion

  //#region Functions
  const canSend = access.canWrite && data !== undefined && !data.isCompleted
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<Invitation>[]>(() => [
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'subject', header: 'Subject', accessorKey: 'subject', enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => statusText(row), enableSorting: false },
    { id: 'createdAt', header: 'Invited On', accessorFn: (row) => formatUtcDateTime(row.createdAt) },
    { id: 'sentAt', header: 'Sent On', accessorFn: (row) => formatUtcDateTime(row.sentAt), enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  const table = (
    <DataTable
      id="tblInvitations"
      embedded
      columns={columns}
      data={data?.items ?? []}
      getRowId={(row) => String(row.id)}
      loading={isLoading || isFetching}
      exportFileName="invitations"
      emptyTitle="No Invitations Found"
      emptyDescription={canSend ? 'Try a different search, or send the first invitation.' : 'Try a different search.'}
      server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
    />
  )
  const history = (
    <SecondaryCard flush>
      {table}
    </SecondaryCard>
  )
  const errorAlert = error ? <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert> : undefined
  // With the form, the form fields, the history and the Send and Cancel footer are the sections of one panel; without it (a completed event or a read-only role) the history stands in a section of its own.
  if (canSend) return <SendInvitationForm eventId={eventId} pageTitle={pageTitle} note={errorAlert} history={history} />
  return (
    <FormPanelSection id="sectionInvitations" title="Send Invitations">
      {errorAlert}
      <Show when={data?.isCompleted}>
        <Alert tone="warning" title={pageTitle}>This event is completed: its invitations can be viewed but no new one can be sent.</Alert>
      </Show>
      <SecondaryCard id="sectionInvitationHistory" title="Already Invited" flush>
        {table}
      </SecondaryCard>
    </FormPanelSection>
  )
  //#endregion
}
