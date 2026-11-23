import { useMemo, useState } from 'react'
import { ChartColumn } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormSelect, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { FilterAction, FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useMassRequestReport } from '../hooks/useReports'
import type { MassRequestReportFormValues, MassRequestReportRow } from '../types/Report.types'
import { MASS_REQUEST_STATUS_FILTER_OPTIONS, REPORT_PATHS, defaultMassRequestFilters, massRequestStatusText, toMassRequestFilter, toMassRequestQuery } from '../utils/reportUtils'
import { massRequestReportSchema } from '../validators/Report.validator'
import { ReportActions } from './partials/ReportActions'

const PAGE_TITLE = 'Mass Request Report'

/**
 * Mass Request Report (legacy `mass-request`, feature 75, owner decision O7): the mass requests of the signed-in parish made in the range (the legacy procedure
 * ignored the parish and listed every parish's requests), the last six months by default, optionally of one status. Paged, searched (a prefix of the
 * requester's name, the dedicated to or the intention) and sorted on the server (`requestedAt` newest first, `firstChoiceDate`, `requesterName`, `status`,
 * `intention`), with Print and Export To Excel.
 */
export default function MassRequestReportPage() {
  //#region States
  const [filters, setFilters] = useState<MassRequestReportFormValues>(defaultMassRequestFilters)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useMassRequestReport(toMassRequestQuery(filters, state))
  //#endregion

  //#region Form
  const { control, handleSubmit } = useForm<MassRequestReportFormValues>({ resolver: zodResolver(massRequestReportSchema), defaultValues: filters })
  //#endregion

  //#region Handlers
  const apply = (values: MassRequestReportFormValues) => {
    setFilters(values)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  const onInvalid = (errors: FieldErrors<MassRequestReportFormValues>) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MassRequestReportRow>[]>(() => [
    { id: 'familyName', header: 'Family Name', accessorFn: (row) => row.familyName ?? '', enableSorting: false },
    { id: 'requesterName', header: 'Member Name', accessorKey: 'requesterName' },
    { id: 'dedicatedTo', header: 'Dedicated To', accessorFn: (row) => row.dedicatedTo ?? '', enableSorting: false },
    { id: 'email', header: 'Email', accessorKey: 'email', enableSorting: false },
    { id: 'mobile', header: 'Mobile Number', accessorKey: 'mobile', enableSorting: false },
    { id: 'intention', header: 'Mass Intention', accessorKey: 'intention' },
    { id: 'churchName', header: 'Parish', accessorKey: 'churchName', enableSorting: false },
    { id: 'firstChoiceDate', header: 'First Choice Date', accessorFn: (row) => formatDate(row.firstChoiceDate) },
    { id: 'secondChoiceDate', header: 'Second Choice Date', accessorFn: (row) => formatDate(row.secondChoiceDate), enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => massRequestStatusText(row.status), cell: ({ row }) => <Badge tone={row.original.status === 2 ? 'success' : row.original.status === 3 ? 'danger' : 'warning'}>{massRequestStatusText(row.original.status)}</Badge> },
    { id: 'requestedAt', header: 'Request Date', accessorFn: (row) => formatDate(row.requestedAt) },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formMassRequestReport" onSubmit={(e) => { void handleSubmit(apply, onInvalid)(e) }}>
        <FormRequiredNote id="txtRequiredNote" />
        <FilterBar>
          <FormTextField control={control} id="dtpFromDate" name="fromDate" label="Date From" type="date" required autoFocus placeholder="Select date from" />
          <FormTextField control={control} id="dtpToDate" name="toDate" label="Date To" type="date" required placeholder="Select date to" />
          <FormSelect control={control} id="ddlStatus" name="status" label="Status" placeholder="All" options={[...MASS_REQUEST_STATUS_FILTER_OPTIONS]} />
          <FilterAction>
            <Button startIcon={<Icon as={ChartColumn} />} id="btnShowReport" type="submit" variant="primary" loading={isFetching}>Show Report</Button>
          </FilterAction>
        </FilterBar>
      </Form>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMassRequestReport"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name, dedicated to or intention"
        toolbarActions={<ReportActions request={{ kind: 'massRequests', filter: toMassRequestFilter(filters, state) }} pageTitle={PAGE_TITLE} backTo={REPORT_PATHS.massRequests} disabled={!data || data.totalCount === 0} />}
        emptyTitle="No Mass Requests Found"
        emptyDescription="No mass request was made in this range. Try a different range, status or search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
