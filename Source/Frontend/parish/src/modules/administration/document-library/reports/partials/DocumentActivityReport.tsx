import { useMemo, useState } from 'react'
import { ChartColumn } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormRequiredNote, FormSelect, FormTextField, type FieldOption } from '@app/components/formControls'
import { FilterAction, FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { intToText } from '@app/utilities/valueConvert'
import { useDocumentActivityReport } from '../../hooks/useDocumentLibrary'
import type { DocumentActivityReportRow, DocumentLookup, DocumentReportFormValues } from '../../types/DocumentLibrary.types'
import { defaultDocumentReportValues, lookupName, toDocumentActivityReportQuery } from '../../utils/documentLibraryUtils'
import { documentReportSchema } from '../../validators/DocumentLibrary.validator'

export interface DocumentActivityReportProps {
  pageTitle: string
  /** The Category choices (the active categories). */
  categories: readonly FieldOption[]
  /** The statuses, for the Status column. */
  statuses: readonly DocumentLookup[] | undefined
}

/**
 * The Document Activity tab of Document Reports: Start Date, End Date (the last 30 days first) and Category, applied with Show Report, then each document's
 * previews, downloads and distinct users in that period and its last activity, paged, sorted (Previews by default) and searched on the title on the server. The
 * period rules (both days, end on or after start, at most 366 days) are checked in the validator and again by the API.
 */
export function DocumentActivityReport({ pageTitle, categories, statuses }: DocumentActivityReportProps) {
  //#region States
  const [filters, setFilters] = useState<DocumentReportFormValues>(defaultDocumentReportValues)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useDocumentActivityReport(toDocumentActivityReportQuery(filters, state))
  //#endregion

  //#region Form
  const { control, handleSubmit } = useForm<DocumentReportFormValues>({ resolver: zodResolver(documentReportSchema), defaultValues: filters })
  //#endregion

  //#region Handlers
  const apply = (values: DocumentReportFormValues) => {
    setFilters(values)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const onInvalid = (errors: FieldErrors<DocumentReportFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DocumentActivityReportRow>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'category', header: 'Category', accessorKey: 'categoryName' },
    { id: 'status', header: 'Status', accessorFn: (row) => lookupName(statuses, row.status), enableSorting: false },
    { id: 'previews', header: 'Previews', accessorFn: (row) => intToText(row.previewCount), meta: { align: 'right' } },
    { id: 'downloads', header: 'Downloads', accessorFn: (row) => intToText(row.downloadCount), meta: { align: 'right' } },
    { id: 'users', header: 'Users', accessorFn: (row) => intToText(row.userCount), meta: { align: 'right' } },
    { id: 'lastActivity', header: 'Last Activity', accessorFn: (row) => formatUtcDateTime(row.lastActivityAt) },
  ], [statuses])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Form id="formDocumentActivityReport" onSubmit={(e) => { void handleSubmit(apply, onInvalid)(e) }}>
        <FormRequiredNote id="txtRequiredNote" />
        <FilterBar>
          <FormTextField control={control} id="dtpStartDate" name="startDate" label="Start Date" type="date" required autoFocus placeholder="Select start date" />
          <FormTextField control={control} id="dtpEndDate" name="endDate" label="End Date" type="date" required placeholder="Select end date" />
          <FormSelect control={control} id="filterCategory" name="categoryId" label="Category" placeholder="All" options={categories} />
          <FilterAction>
            <Button startIcon={<Icon as={ChartColumn} />} id="btnShowReport" type="submit" variant="primary" loading={isFetching}>Show Report</Button>
          </FilterAction>
        </FilterBar>
      </Form>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblDocumentActivityReport"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="document-activity-report"
        emptyTitle="No Documents Found"
        emptyDescription="No document matches the period, category or search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}
