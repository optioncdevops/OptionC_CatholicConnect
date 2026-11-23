import { useMemo, useState } from 'react'
import { ArrowLeftRight, Share2 } from 'lucide-react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, PrimaryCard, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { EventBand, EventMoreMenu } from '@modules/event-context'
import { PromotionEventPicker } from '../components/PromotionEventPicker'
import { useInvitationList } from '../hooks/usePromotions'
import type { Invitation } from '../types/Promotion.types'
import { eventIdFromQuery, promotionPath, statusText, toInvitationQuery } from '../utils/promotionUtils'
import { SendInvitationForm } from './partials/SendInvitationForm'

const PAGE_TITLE = 'Send Invitations'

/**
 * Send Invitations (the Events right; no menu entry, opened from the event page): the Send Invitation form and the history of the addresses already
 * invited to one event, paged, searched (start of the address) and sorted (`createdAt`, `email`) on the server, newest first. The form shows only
 * with Write, for an event that is not Completed. Mail sending is off in every environment for now: the API says so after a send.
 */
export default function SendInvitationsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const access = useFeatureAccess('/events')
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useInvitationList(toInvitationQuery(eventId, state))
  //#endregion

  //#region Functions
  const canSend = access.canWrite && data !== undefined && !data.isCompleted
  //#endregion

  //#region Handlers
  const pickEvent = (id: number) => {
    setState(INITIAL_TABLE_STATE)
    setParams({ eventId: String(id) })
  }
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
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuSendInvitationsMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } }]} />
            <Button id="btnGoToMarketing" variant="outline" startIcon={<Icon as={Share2} />} onClick={() => { void navigate(promotionPath('marketing', eventId ?? 0)) }}>Marketing</Button>
          </Show>
        }
      />
      <Show when={eventId === undefined}>
        <PromotionEventPicker id="ddlInvitationEvent" pageTitle={PAGE_TITLE} description="Choose the event you want to invite people to." onPick={pickEvent} />
      </Show>
      <Show when={eventId !== undefined}>
        <Show when={error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={data}>
          <EventBand id="txtInvitationEventName" eventId={eventId} name={data?.eventName} />
          <Show when={data?.isCompleted}>
            <Alert tone="warning" title={PAGE_TITLE}>This event is completed: its invitations can be viewed but no new one can be sent.</Alert>
          </Show>
        </Show>
        <Show when={canSend}>
          <SendInvitationForm eventId={eventId ?? 0} pageTitle={PAGE_TITLE} />
        </Show>
        <PrimaryCard title="Already Invited">
          <DataTable
            id="tblInvitations"
            level="secondary"
            columns={columns}
            data={data?.items ?? []}
            getRowId={(row) => String(row.id)}
            loading={isLoading || isFetching}
            searchPlaceholder="Search By Email"
            exportFileName="invitations"
            emptyTitle="No Invitations Found"
            emptyDescription={canSend ? 'Try a different search, or send the first invitation.' : 'Try a different search.'}
            server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
          />
        </PrimaryCard>
      </Show>
    </Stack>
  )
  //#endregion
}
