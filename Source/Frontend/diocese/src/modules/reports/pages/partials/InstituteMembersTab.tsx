import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, Stack } from '@app/components/layout'
import { ReportTable, type ReportTabProps } from '../../components/ReportTable'
import { useInstituteMemberReport, useInstituteOptions } from '../../hooks/useReports'
import type { InstituteMemberReportRow } from '../../types/Report.types'
import { ALL_INSTITUTES_LABEL, REPORT_TITLES, instituteLine, toInstituteMemberQuery, toInstituteOptions } from '../../utils/reportUtils'

/**
 * The Members tab of the Institute Report: the pastors who belong to an institute, paged, sorted and searched on the server. The Institute filter on top limits the list to one
 * institute; its options are the institutes of the diocese, and a change of the filter returns the list to the first page.
 */
export function InstituteMembersTab({ onPrintChange }: ReportTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [instituteFilter, setInstituteFilter] = useState('')
  //#endregion

  //#region Functions
  const query = toInstituteMemberQuery(state, instituteFilter)
  const { list, loadAll } = useInstituteMemberReport(query)
  const institutes = useInstituteOptions()
  const instituteOptions = useMemo(() => toInstituteOptions(institutes.data ?? []), [institutes.data])
  //#endregion

  //#region Handlers
  const handleInstituteChange = (value: string | null) => {
    setInstituteFilter(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InstituteMemberReportRow>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'role', header: 'Role', accessorFn: (member) => member.roleName ?? '-', enableSorting: false },
    { id: 'institute', header: 'Institute', accessorFn: (member) => member.instituteName ?? '-' },
    { id: 'parishName', header: 'Parish', accessorFn: (member) => member.parishName ?? '-', enableSorting: false },
    { id: 'mobile', header: 'Mobile', accessorFn: (member) => member.mobile ?? '-', enableSorting: false },
    { id: 'email', header: 'Email', accessorFn: (member) => member.email ?? '-', enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <FilterBar>
        <Select
          id="ddlReportInstitute"
          label="Institute"
          placeholder={ALL_INSTITUTES_LABEL}
          options={instituteOptions}
          value={instituteFilter}
          loading={institutes.isLoading}
          onChange={handleInstituteChange}
        />
      </FilterBar>
      <ReportTable
        id="tblReportInstituteMembers"
        pageTitle={REPORT_TITLES.institutes}
        columns={columns}
        page={list.data}
        loading={list.isLoading || list.isFetching}
        error={list.error}
        state={state}
        onStateChange={setState}
        loadAll={loadAll}
        exportFileName="institute-members"
        getRowId={(row) => String(row.id)}
        searchPlaceholder="Search by first or last name..."
        printSubtitle={['Members', instituteLine(instituteFilter, instituteOptions)]}
        onPrintChange={onPrintChange}
        emptyTitle="No Members Found"
        emptyDescription="Try a different search or institute."
      />
    </Stack>
  )
  //#endregion
}
