import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { useNavigate } from 'react-router-dom'
import { Printer, ShieldCheck } from '@app/components/icons/fontAwesome'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, PagePanel, Row, Stack } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { ReportTable } from '../components/ReportTable'
import type { ReportPrinter } from '../hooks/usePrintRows'
import { useInstitutionReport, useInstitutionReportOptions } from '../hooks/useReports'
import type { InstitutionReportFilter, InstitutionReportRow } from '../types/InstitutionReport.types'
import { INSTITUTION_COMPLIANCE_PATH } from '../utils/institutionComplianceUtils'
import {
  EMPTY_INSTITUTION_REPORT_FILTER,
  INSTITUTION_OWNER_OPTIONS,
  INSTITUTION_REPORT_TITLE,
  INSTITUTION_STATUS_OPTIONS,
  institutionHeadText,
  institutionReportPrintLines,
  institutionStatusText,
  toInstitutionReportOptions,
  toInstitutionReportQuery,
} from '../utils/institutionReportUtils'

/**
 * The Institution Report (menu "Reports" > "General Reports" > "Institution Report", feature 75, Institutions phase IN4): every institution of the diocese (all owner kinds) with its
 * type, owner, located-in parish, head, current staff, staff who can sign in, dates and status, paged, sorted and searched (name or code prefix) on the server. The Owner, Type,
 * Located In Parish and Status filters apply at once. Export CSV writes the whole filtered list; Print reads every row of it and prints a report sheet.
 */
export default function InstitutionReportPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [printer, setPrinter] = useState<ReportPrinter | undefined>(undefined)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filter, setFilter] = useState<InstitutionReportFilter>(EMPTY_INSTITUTION_REPORT_FILTER)
  //#endregion

  //#region Functions
  const { list, loadAll } = useInstitutionReport(toInstitutionReportQuery(state, filter))
  const options = useInstitutionReportOptions()
  const typeOptions = useMemo(() => toInstitutionReportOptions(options.data?.types ?? []), [options.data])
  const parishOptions = useMemo(() => toInstitutionReportOptions(options.data?.parishes ?? []), [options.data])
  //#endregion

  //#region Handlers
  const handleFilter = (name: keyof InstitutionReportFilter) => (value: string | null) => {
    setFilter({ ...filter, [name]: value ?? '' })
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InstitutionReportRow>[]>(() => [
    { id: 'name', header: 'Institution', accessorKey: 'name' },
    { id: 'code', header: 'Code', accessorFn: (row) => row.code ?? '-' },
    { id: 'type', header: 'Type', accessorKey: 'institutionTypeName' },
    { id: 'owner', header: 'Owner', accessorKey: 'ownerName' },
    { id: 'parish', header: 'Located In Parish', accessorFn: (row) => row.locatedInParishName ?? '-' },
    { id: 'head', header: 'Head', accessorFn: (row) => institutionHeadText(row.headName, row.headJobRole), enableSorting: false },
    { id: 'staff', header: 'Current Staff', accessorKey: 'staffCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'signIn', header: 'Staff Who Can Sign In', accessorKey: 'signInCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'establishedOn', header: 'Established On', accessorFn: (row) => (row.establishedOn === null ? '-' : formatDate(row.establishedOn)) },
    { id: 'closedOn', header: 'Closed On', accessorFn: (row) => (row.closedOn === null ? '-' : formatDate(row.closedOn)) },
    { id: 'status', header: 'Status', accessorFn: (row) => institutionStatusText(row.isActive) },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={INSTITUTION_REPORT_TITLE}
        actions={<Row gap={2}><Button id="btnSafeEnvironmentCompliance" variant="outline" startIcon={<Icon as={ShieldCheck} />} onClick={() => { void navigate(INSTITUTION_COMPLIANCE_PATH) }}>Safe Environment Compliance</Button><Button id="btnPrintInstitutionReport" variant="outline" startIcon={<Icon as={Printer} />} loading={printer?.printing} disabled={printer === undefined} onClick={() => { void printer?.print() }}>Print</Button></Row>}
      />
      <PagePanel>
        <FilterBar fill>
          <Select id="ddlInstitutionReportOwner" label="Owner" placeholder="All Owners" clearable searchable={false} options={INSTITUTION_OWNER_OPTIONS} value={filter.sponsorKind} onChange={handleFilter('sponsorKind')} />
          <Select id="ddlInstitutionReportType" label="Type" placeholder="All Types" clearable options={typeOptions} loading={options.isLoading} value={filter.institutionTypeId} onChange={handleFilter('institutionTypeId')} />
          <Select id="ddlInstitutionReportParish" label="Located In Parish" placeholder="All Parishes" clearable options={parishOptions} loading={options.isLoading} value={filter.locatedInParishId} onChange={handleFilter('locatedInParishId')} />
          <Select id="ddlInstitutionReportStatus" label="Status" placeholder="All" clearable searchable={false} options={INSTITUTION_STATUS_OPTIONS} value={filter.status} onChange={handleFilter('status')} />
        </FilterBar>
        <ReportTable
          id="tblInstitutionReport"
          pageTitle={INSTITUTION_REPORT_TITLE}
          columns={columns}
          page={list.data}
          loading={list.isLoading || list.isFetching}
          error={list.error}
          state={state}
          onStateChange={setState}
          loadAll={loadAll}
          exportFileName="institution-report"
          getRowId={(row) => String(row.id)}
          printSubtitle={institutionReportPrintLines(filter, typeOptions, parishOptions)}
          onPrintChange={setPrinter}
          emptyTitle="No Institutions Found"
          emptyDescription="Try a different search or filter."
        />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
