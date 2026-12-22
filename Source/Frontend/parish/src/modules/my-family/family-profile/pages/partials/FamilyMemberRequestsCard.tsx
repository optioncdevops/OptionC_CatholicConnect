import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { UserPlus } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { PortalCard } from '@app/components/portal'
import { Badge, Icon } from '@app/components/ui'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { useFamilyMemberRequests } from '../../hooks/useFamilyProfile'
import type { FamilyMemberRequest } from '../../types/FamilyProfile.types'
import { memberRequestName, memberRequestStatus } from '../../utils/familyProfileUtils'

/**
 * Family Member Requests of the Family Profile (Head of Family only, script 908): the head's requests for new family members with their status, the reason of a
 * rejection and the member id an approval gave; newest first.
 */
export function FamilyMemberRequestsCard() {
  //#region Hooks
  const requests = useFamilyMemberRequests(true)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<FamilyMemberRequest>[]>(() => [
    { id: 'name', header: 'Name', accessorFn: (row) => memberRequestName(row) },
    { id: 'relationshipName', header: 'Relationship', accessorFn: (row) => row.relationshipName ?? '-' },
    { id: 'dateOfBirth', header: 'Date Of Birth', accessorFn: (row) => formatDate(row.dateOfBirth) },
    { id: 'submittedAt', header: 'Requested On', accessorFn: (row) => formatDateTime(row.submittedAt) },
    {
      id: 'status', header: 'Status', enableSorting: false, accessorFn: (row) => memberRequestStatus(row.status).label,
      cell: ({ row }) => <Badge tone={memberRequestStatus(row.original.status).tone} dot>{memberRequestStatus(row.original.status).label}</Badge>,
    },
    { id: 'reason', header: 'Reason', enableSorting: false, accessorFn: (row) => row.reason ?? '-' },
    { id: 'memberCode', header: 'Member Code', enableSorting: false, accessorFn: (row) => row.memberCode ?? '-' },
  ], [])
  //#endregion

  //#region Render
  return (
    <PortalCard id="sectionFamilyMemberRequests" title="Family Member Requests" icon={<Icon as={UserPlus} size="md" />} description="Your requests to add a member to the family. The parish office approves or rejects them.">
      <DataTable
        id="tblFamilyMemberRequests"
        embedded
        columns={columns}
        data={requests.data ?? []}
        getRowId={(row) => String(row.id)}
        loading={requests.isLoading || requests.isFetching}
        error={requests.error ? errorMessage(requests.error) : null}
        onRetry={() => { void requests.refetch() }}
        searchable={false}
        columnMenu={false}
        emptyTitle="No Requests Yet"
        emptyDescription="Use Add Family Member to ask the parish to add a member to your family."
      />
    </PortalCard>
  )
  //#endregion
}
