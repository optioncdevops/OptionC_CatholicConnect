import { useMemo, useState } from 'react'
import { ArrowLeft, Pencil } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { idToText } from '@app/utilities/valueConvert'
import { useFamilyHeadIssues } from '../hooks/useFamilies'
import type { FamilyHeadIssue } from '../types/Family.types'
import { FAMILY_HEAD_ISSUES, familyHeadIssueLabel, familyStatusTone, toFamilyHeadIssueQuery, toFamilyHeadIssueType } from '../utils/familyUtils'

const PAGE_TITLE = 'Head Of Family Report'

/**
 * Head Of Family Report (`/family-head-report`, phase 16 step A): the data correction report of the families of the parish whose Head of Family is
 * missing or not valid (no head, not a live member, archived or inactive, a relationship that is not head-eligible, under 18), paged, searched (prefix of
 * the id or name) and sorted on the server (`code`, `name`, `issue`). Read only: nothing is assigned automatically; Edit opens the family, where the head
 * is changed with the Change Head Of Family dialog.
 */
export default function FamilyHeadReportPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/families')
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [issueFilter, setIssueFilter] = useState('')
  const { data, isLoading, isFetching, error } = useFamilyHeadIssues(toFamilyHeadIssueQuery(state, toFamilyHeadIssueType(issueFilter)))
  //#endregion

  //#region Handlers
  const selectIssue = (value: string | null) => {
    setIssueFilter(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<FamilyHeadIssue>[]>(() => [
    { id: 'code', header: 'Code', accessorKey: 'code' },
    { id: 'name', header: 'Family Name', accessorKey: 'name' },
    { id: 'headName', header: 'Current Head', accessorFn: (row) => row.headName ?? '-', enableSorting: false },
    { id: 'issue', header: 'Issue', accessorFn: (row) => familyHeadIssueLabel(row.issueType), cell: ({ row }) => <Badge tone="warning">{familyHeadIssueLabel(row.original.issueType)}</Badge> },
    { id: 'eligibleMemberCount', header: 'Eligible Members', accessorKey: 'eligibleMemberCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'status', header: 'Status', enableSorting: false, accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'), cell: ({ row }) => <Badge tone={familyStatusTone(row.original.isActive)} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge> },
    actionsColumn<FamilyHeadIssue>((row) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditFamily' : 'menuItemViewFamily', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-family', { state: { id: row.id } }) } },
    ]),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        description="Families whose Head of Family is missing or does not meet the rules. Nothing is changed automatically."
        actions={<Button id="btnBackToFamilies" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/families') }}>Back To Families</Button>}
      />
      <FilterBar>
        <Select
          id="filterHeadIssue"
          label="Filter By Issue"
          placeholder="All issues"
          value={issueFilter}
          options={FAMILY_HEAD_ISSUES.map((item) => ({ value: idToText(item.value), label: item.label }))}
          onChange={selectIssue}
        />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblFamilyHeadIssues"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/edit-family', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="head-of-family-report"
        emptyTitle="No Families Found"
        emptyDescription="Every family matching the search has a valid Head of Family."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
