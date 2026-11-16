import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { shortenText } from '@app/utilities/valueConvert'
import { useMemberNotes } from '../hooks/useReports'
import type { MemberNoteReportRow, ReportRangeFormValues } from '../types/Report.types'
import { REPORT_PATHS, defaultRecentFilters, toRangeFilter, toRangeQuery } from '../utils/reportUtils'
import { REPORT_LIMITS } from '../validators/Report.validator'
import { RangeFilterForm } from './partials/RangeFilterForm'
import { ReportActions } from './partials/ReportActions'

const PAGE_TITLE = 'Member Notes'

/**
 * Member Notes (legacy `notes-report`, feature 77): the dated notes of the members of the parish in the range (the legacy read one note per user row), the last
 * six months by default, latest first. Paged, searched (the member's name, id or family, or the note title) and sorted on the server (`noteDate`, `name`,
 * `code`), with Print and Export To Excel (the whole note).
 */
export default function MemberNotesReportPage() {
  //#region States
  const [filters, setFilters] = useState<ReportRangeFormValues>(defaultRecentFilters)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useMemberNotes(toRangeQuery(filters, state))
  //#endregion

  //#region Handlers
  const apply = (values: ReportRangeFormValues) => {
    setFilters(values)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MemberNoteReportRow>[]>(() => [
    { id: 'code', header: 'Id', accessorKey: 'code' },
    { id: 'name', header: 'Member Name', accessorKey: 'fullName' },
    { id: 'mobile', header: 'Mobile Number', accessorKey: 'mobile', enableSorting: false },
    { id: 'noteDate', header: 'Note Date', accessorFn: (row) => formatDate(row.noteDate) },
    { id: 'title', header: 'Title', accessorFn: (row) => row.title ?? '', enableSorting: false },
    { id: 'notes', header: 'Notes', accessorFn: (row) => shortenText(row.notes, REPORT_LIMITS.notePreviewLength), enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <RangeFilterForm id="formMemberNotesReport" pageTitle={PAGE_TITLE} defaultValues={filters} loading={isFetching} onApply={apply} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMemberNotesReport"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.noteId)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name, id, family or title"
        toolbarActions={<ReportActions request={{ kind: 'memberNotes', filter: toRangeFilter(filters, state) }} pageTitle={PAGE_TITLE} backTo={REPORT_PATHS.memberNotes} disabled={!data || data.totalCount === 0} />}
        emptyTitle="No Notes Found"
        emptyDescription="No note is dated in this range. Try a different range or search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
