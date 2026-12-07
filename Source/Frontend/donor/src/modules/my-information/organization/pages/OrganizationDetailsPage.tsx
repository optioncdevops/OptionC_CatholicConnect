import { useMemo, useState, type ReactNode } from 'react'
import { Check, Handshake, Mail, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack, PagePanel } from '@app/components/layout'
import { Alert, ButtonNavbar, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { formatPhoneMask } from '@app/utilities/phoneFormat'
import { idToText } from '@app/utilities/valueConvert'
import { useMemberships, useRespondToMembership } from '../hooks/useMemberships'
import type { Membership, MembershipStatus } from '../types/Membership.types'
import { MEMBERSHIP_PATHS, organizationLabel, toMembershipQuery } from '../utils/membershipUtils'
import { isMembershipStatus } from '../validators/Membership.validator'

const PAGE_TITLE = 'Organization Details'

const TABS: { key: MembershipStatus; id: string; label: string; icon: ReactNode }[] = [
  { key: 'Referred', id: 'tabReferredOrganization', label: 'Referred Organization', icon: <Icon as={Handshake} /> },
  { key: 'Invited', id: 'tabInvitedOrganization', label: 'Invited Organization', icon: <Icon as={Mail} /> },
]

/** An answer waiting for its confirmation. */
interface PendingAnswer {
  membership: Membership
  accept: boolean
}

/**
 * Organization Details (`/organization`, Donor; legacy `org-view`): Referred Organization (the home organisation and the accepted
 * memberships, with who referred the donor and when) and Invited Organization (the open invitations, with Join / Reject), each paged, sorted
 * (`name`, `id`, `date`) and searched (name prefix or the exact id) on the server.
 */
export default function OrganizationDetailsPage() {
  //#region Hooks
  const access = useFeatureAccess(MEMBERSHIP_PATHS.view)
  const respond = useRespondToMembership()
  //#endregion

  //#region States
  const [tab, setTab] = useState<MembershipStatus>('Referred')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [answer, setAnswer] = useState<PendingAnswer | null>(null)
  const { data, isLoading, isFetching, error } = useMemberships(toMembershipQuery(tab, state))
  const isInvited = tab === 'Invited'
  //#endregion

  //#region Handlers
  const handleTab = (next: string) => {
    if (!isMembershipStatus(next)) return
    setTab(next)
    setState(INITIAL_TABLE_STATE)
  }

  const confirmAnswer = () => {
    if (!answer) return
    respond.mutate({ membershipId: answer.membership.membershipId, accept: answer.accept }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setAnswer(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setAnswer(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<Membership>[]>(() => [
    { id: 'id', header: 'Org ID', accessorKey: 'organizationId' },
    { id: 'name', header: 'Organization Name', accessorFn: (row) => organizationLabel(row) },
    { id: 'principal', header: 'Principal Name', accessorFn: (row) => row.principalName || '-', enableSorting: false },
    ...(isInvited
      ? []
      : [
          { id: 'address', header: 'Address', accessorFn: (row: Membership) => row.address || '-', enableSorting: false },
          { id: 'city', header: 'City', accessorFn: (row: Membership) => row.city || '-', enableSorting: false },
          { id: 'country', header: 'Country', accessorFn: (row: Membership) => row.country || '-', enableSorting: false },
          { id: 'zipCode', header: 'Zip Code', accessorFn: (row: Membership) => row.zipCode || '-', enableSorting: false },
          { id: 'phone', header: 'Phone Number', accessorFn: (row: Membership) => formatPhoneMask(row.phoneNumber) || row.phoneNumber || '-', enableSorting: false, meta: { nowrap: true } },
        ]),
    { id: 'date', header: isInvited ? 'Invited Date' : 'Referred On', accessorFn: (row) => formatDate(row.date) },
    { id: 'referredBy', header: isInvited ? 'Invited By' : 'Referred By', accessorFn: (row) => row.referredBy || '-', enableSorting: false },
    ...(isInvited && access.canWrite
      ? [actionsColumn<Membership>((row) => [
          { key: 'join', id: 'menuItemJoinOrganization', label: 'Join', icon: <Icon as={Check} />, onSelect: () => { setAnswer({ membership: row, accept: true }) } },
          { key: 'reject', id: 'menuItemRejectOrganization', label: 'Reject', icon: <Icon as={X} />, tone: 'danger' as const, onSelect: () => { setAnswer({ membership: row, accept: false }) } },
        ])]
      : []),
  ], [isInvited, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
      <ButtonNavbar id="navOrganizations" ariaLabel="Choose List" items={TABS} value={tab} onChange={handleTab} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={isInvited ? 'tblInvitedOrganizations' : 'tblReferredOrganizations'}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => idToText(row.organizationId)}
        loading={isLoading || isFetching}
        emptyTitle="No Organizations Found"
        emptyDescription={isInvited ? 'Invitations to join an organization appear here.' : 'The organizations you belong to appear here.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgAnswerOrganization"
        open={answer !== null}
        title={answer?.accept ? 'Join Organization' : 'Reject Organization'}
        message={answer?.accept ? 'Are you sure to join this Organization?' : 'Are you sure to reject this Organization?'}
        recordName={answer?.membership.organizationName}
        confirmLabel={answer?.accept ? 'Join' : 'Reject'}
        tone={answer?.accept ? 'primary' : 'warning'}
        loading={respond.isPending}
        onConfirm={confirmAnswer}
        onCancel={() => { setAnswer(null) }}
      />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
