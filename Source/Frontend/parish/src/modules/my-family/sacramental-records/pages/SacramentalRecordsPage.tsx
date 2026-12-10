import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useSacramentalRecordMembers, useSacramentalRecords } from '../hooks/useSacramentalRecords'
import type { SacramentalRecord } from '../types/SacramentalRecord.types'
import { memberFilterOptions, registerReference, sacramentName, sacramentalRecordRowId, toSacramentalRecordQuery } from '../utils/sacramentalRecordUtils'

const PAGE_TITLE = 'Sacramental Records'

/**
 * Sacramental Records (`/sacramental-records`, menu "My Family", feature 302, phase 16 step B): the signed-in member's own register entries, or the whole
 * family's for its head with a Family Member filter (owner decision F4), from every parish (an entry stays with the parish that registered it), read only.
 * The list is one family's entries (bounded), bound in the browser.
 */
export default function SacramentalRecordsPage() {
  //#region Hooks
  const members = useSacramentalRecordMembers()
  //#endregion

  //#region States
  const [memberFilter, setMemberFilter] = useState('')
  const records = useSacramentalRecords(toSacramentalRecordQuery(memberFilter), members.data !== undefined)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<SacramentalRecord>[]>(() => [
    { id: 'sacrament', header: 'Sacrament', accessorFn: (row) => sacramentName(row.kind) },
    { id: 'memberName', header: 'Family Member', accessorKey: 'memberName' },
    { id: 'sacramentDate', header: 'Date', accessorFn: (row) => row.sacramentDate, cell: ({ row }) => formatDate(row.original.sacramentDate) },
    { id: 'place', header: 'Church Or Place', accessorKey: 'place' },
    { id: 'parishName', header: 'Registered Parish', accessorKey: 'parishName' },
    { id: 'ministerName', header: 'Minister', accessorKey: 'ministerName' },
    { id: 'code', header: 'Record Id', accessorKey: 'code' },
    { id: 'register', header: 'Register', enableSorting: false, accessorFn: (row) => registerReference(row) || '-' },
    { id: 'spouseName', header: 'Spouse', enableSorting: false, accessorFn: (row) => row.spouseName ?? '-' },
  ], [])
  //#endregion

  //#region Render
  if (members.isLoading) return <PageSpinner />
  if (members.error || !members.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(members.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description="The sacraments recorded by the parishes. Contact the parish office if a record is missing or wrong." />
      <Show when={members.data.length > 1}>
        <FilterBar>
          <Select
            id="filterFamilyMember"
            label="Family Member"
            placeholder="All family members"
            value={memberFilter}
            options={memberFilterOptions(members.data)}
            onChange={(value) => { setMemberFilter(value ?? '') }}
          />
        </FilterBar>
      </Show>
      <DataTable
        id="tblSacramentalRecords"
        columns={columns}
        data={records.data ?? []}
        getRowId={sacramentalRecordRowId}
        loading={records.isLoading || records.isFetching}
        error={records.error ? errorMessage(records.error) : null}
        onRetry={() => { void records.refetch() }}
        exportFileName="sacramental-records"
        emptyTitle="No Sacramental Records Found"
        emptyDescription="No sacrament is recorded for the selected family member yet."
      />
    </Stack>
  )
  //#endregion
}
