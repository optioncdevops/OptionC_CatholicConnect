import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { NativeSelect } from '@app/components/form'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, PrimaryCard } from '@app/components/ui'
import { downloadBlob } from '@app/utilities/downloadFile'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { ReportActions } from '../components/ReportActions'
import { useExportGroupReport, useGroupReport, useGroupReportPicker } from '../hooks/useReports'
import type { GroupReportFilter, GroupReportRow } from '../types/Report.types'
import { REPORT_FILE_NAMES, groupPickerOptions, groupTypeText, orDash, toPageQuery, toSortQuery } from '../utils/reportUtils'

const PAGE_TITLE = 'Donor Groups'

/**
 * Donor Groups (`/group-details-report`, Admin, menu 217; legacy `group-details-report`): the Group picker (All, optgroups Family Groups and
 * Friends Groups; a change reloads, as the legacy); the organisation's groups, Family Groups first, paged, sorted (`name` default, `active`,
 * `inactive`) and searched on the server; the legacy sub-header rows become the Group Type column; Export To Excel (server) and Print.
 */
export default function DonorGroupReportPage() {
  //#region Hooks
  const picker = useGroupReportPicker()
  const exportReport = useExportGroupReport()
  //#endregion

  //#region States
  const [groupText, setGroupText] = useState('')
  const [table, setTable] = useState<TableState>(INITIAL_TABLE_STATE)
  const filter = useMemo<GroupReportFilter>(() => ({ groupId: toPositiveInt(groupText) }), [groupText])
  const { data, isLoading, isFetching, error } = useGroupReport({ ...toPageQuery(table), ...filter })
  const options = useMemo(() => groupPickerOptions(picker.data ?? []), [picker.data])
  //#endregion

  //#region Handlers
  const handleGroup = (value: string) => {
    setGroupText(value)
    setTable((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleExport = () => {
    exportReport.mutate({ ...filter, ...toSortQuery(table) }, {
      onSuccess: (file) => { downloadBlob(file, REPORT_FILE_NAMES.groups) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<GroupReportRow>[]>(() => [
    {
      id: 'type',
      header: 'Group Type',
      enableSorting: false,
      accessorFn: (row) => groupTypeText(row.isFamilyGroup),
      cell: ({ row }) => <Badge tone={row.original.isFamilyGroup ? 'info' : 'neutral'}>{groupTypeText(row.original.isFamilyGroup)}</Badge>,
    },
    { id: 'name', header: 'Group Name', accessorFn: (row) => row.groupName },
    { id: 'purpose', header: 'Group Purpose', accessorFn: (row) => orDash(row.purpose), enableSorting: false },
    { id: 'active', header: 'Active Members', accessorFn: (row) => row.activeCount, meta: { align: 'right' } },
    { id: 'inactive', header: 'Inactive Members', accessorFn: (row) => row.inactiveCount, meta: { align: 'right' } },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={picker.error ?? error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(picker.error ?? error)}</Alert>
      </Show>
      <PrimaryCard id="cardDonorGroupFilters" title="Filters">
        <Stack gap={4}>
          <FilterBar>
            <NativeSelect
              id="ddlGroup"
              label="Group"
              placeholder="All"
              options={options}
              disabled={picker.isLoading}
              value={groupText}
              onChange={(e) => { handleGroup(e.target.value) }}
            />
          </FilterBar>
          <ReportActions onExport={handleExport} exporting={exportReport.isPending} />
        </Stack>
      </PrimaryCard>
      <DataTable
        id="tblDonorGroups"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.groupId)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search group name"
        emptyTitle="No Groups Found"
        server={{ total: data?.totalCount ?? 0, state: table, onStateChange: setTable }}
      />
    </Stack>
  )
  //#endregion
}
