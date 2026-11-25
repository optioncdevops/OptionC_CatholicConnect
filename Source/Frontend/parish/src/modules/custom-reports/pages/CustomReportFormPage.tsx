import { useMemo, useState } from 'react'
import { RefreshCw, Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckboxGroup, FormGrid, FormRequiredNote, FormSection, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { intToText } from '@app/utilities/valueConvert'
import { useCreateCustomReport, useCustomReport, useCustomReportColumns, useCustomReportPreview, useUpdateCustomReport } from '../hooks/useCustomReports'
import type { CustomReportFormValues, CustomReportRow } from '../types/CustomReport.types'
import {
  CUSTOM_REPORT_PATHS,
  chosenColumns,
  columnGroups,
  customReportCell,
  customReportIdFromState,
  customReportTypeText,
  emptyCustomReport,
  moveColumn,
  reportTypeFromState,
  toCustomReportFormValues,
  toCustomReportInput,
  toCustomReportUpdateInput,
  toPreviewQuery,
} from '../utils/customReportUtils'
import { CUSTOM_REPORT_FIELD_LIMITS, CUSTOM_REPORT_MESSAGES, customReportSchema, hasPreviewColumns } from '../validators/CustomReport.validator'
import { ColumnOrderList } from './partials/ColumnOrderList'

/**
 * The custom report builder: create (`/add-custom-report`, the type in `location.state`) or edit (`/edit-custom-report`, the id in `location.state`) a report of
 * the parish (legacy `Custom-Report/:ReportId/:TypeId`, ids encrypted in the browser). The columns of the type's catalogue by category (ticked in the order of
 * the report, reordered in Columns In Report), Refresh Data (a server-paged preview before the save, the name not needed yet), then the name, the description
 * and Save; Cancel and a save return to the list. The type never changes after the save.
 */
export default function CustomReportFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess(CUSTOM_REPORT_PATHS.list)
  const isEdit = location.pathname === CUSTOM_REPORT_PATHS.edit
  const id = isEdit ? customReportIdFromState(location.state) : undefined
  const existing = useCustomReport(id)
  const reportType = isEdit ? existing.data?.reportType : reportTypeFromState(location.state)
  const catalogue = useCustomReportColumns(reportType)
  const create = useCreateCustomReport()
  const update = useUpdateCustomReport()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [previewState, setPreviewState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [previewColumns, setPreviewColumns] = useState<string[]>()
  const preview = useCustomReportPreview(reportType !== undefined && previewColumns ? toPreviewQuery(reportType, previewColumns, previewState) : undefined)
  //#endregion

  //#region Form
  const values = useMemo(() => (existing.data ? toCustomReportFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, setValue, formState: { isSubmitting, isDirty, errors } } = useForm<CustomReportFormValues>({
    resolver: zodResolver(customReportSchema),
    defaultValues: emptyCustomReport(),
    values,
  })
  const columnIds = useWatch({ control, name: 'columnIds' })
  //#endregion

  //#region Functions
  const pageTitle = `${customReportTypeText(reportType)} Report`
  const goToList = () => { void navigate(CUSTOM_REPORT_PATHS.list) }
  const setColumns = (next: string[]) => { setValue('columnIds', next, { shouldDirty: true, shouldValidate: true }) }
  //#endregion

  //#region Handlers
  const refresh = () => {
    if (!hasPreviewColumns(columnIds)) {
      notify.error(pageTitle, CUSTOM_REPORT_MESSAGES.columnsRequired)
      return
    }
    setPreviewState((current) => ({ ...current, pageIndex: 0 }))
    setPreviewColumns([...columnIds])
  }

  const handleValid = async (v: CustomReportFormValues) => {
    if (reportType === undefined) return
    setFormError(undefined)
    try {
      const result = id === undefined ? await create.mutateAsync(toCustomReportInput(reportType, v)) : await update.mutateAsync(toCustomReportUpdateInput(id, v))
      notify.result(pageTitle, result)
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (invalid: FieldErrors<CustomReportFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(invalid))
  }
  //#endregion

  //#region Columns
  const previewData = preview.data
  const tableColumns = useMemo<ColumnDef<CustomReportRow>[]>(
    () => (previewData?.columns ?? []).map((column, index) => ({ id: intToText(column.id), header: column.label, accessorFn: (row) => customReportCell(row.values[index], column), enableSorting: false })),
    [previewData],
  )
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={CUSTOM_REPORT_PATHS.list} replace />
  if (!isEdit && reportType === undefined) return <Navigate to={CUSTOM_REPORT_PATHS.list} replace />
  if ((isEdit && existing.isLoading) || catalogue.isLoading) return <PageSpinner />
  if (isEdit && (existing.error || !existing.data)) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
  if (catalogue.error || !catalogue.data) return <Alert tone="danger" title={pageTitle}>{errorMessage(catalogue.error)}</Alert>

  const readOnly = !access.canWrite
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} description={existing.data ? existing.data.code : undefined} />
      <Form id="formCustomReport" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionReportColumns" title="Report Columns" description="Tick the columns of the report; they are added in the order you tick them.">
          <FormGrid cols={2}>
            {columnGroups(catalogue.data).map((group) => (
              <FormCheckboxGroup
                key={group.category}
                control={control}
                name="columnIds"
                id={`chk${group.category.replace(/\s/g, '')}`}
                legend={group.category}
                options={group.options.map((option) => ({ ...option, disabled: readOnly }))}
              />
            ))}
          </FormGrid>
        </FormSection>
        <FormSection id="sectionColumnsInReport" title="Columns In Report">
          <ColumnOrderList
            columns={chosenColumns(columnIds, catalogue.data)}
            readOnly={readOnly}
            onMove={(index, step) => { setColumns(moveColumn(columnIds, index, step)) }}
            onRemove={(index) => { setColumns(columnIds.filter((_, position) => position !== index)) }}
          />
          <Show when={errors.columnIds?.message}>
            <Alert tone="danger" title={pageTitle}>{errors.columnIds?.message}</Alert>
          </Show>
        </FormSection>
        <FormSection id="sectionSaveReport" title="Save Report">
          <FormGrid>
            <FormTextField control={control} id="txtReportName" name="name" label="Report Name" required placeholder="Enter report name" maxLength={CUSTOM_REPORT_FIELD_LIMITS.name} disabled={readOnly} />
            <FormSpan>
              <FormTextarea control={control} id="txtaReportDescription" name="description" label="Report Description" placeholder="Enter report description" rows={3} maxLength={CUSTOM_REPORT_FIELD_LIMITS.description} disabled={readOnly} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormActions variant="inline">
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveCustomReport" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={RefreshCw} />} id="btnRefreshData" variant="outline" loading={preview.isFetching} onClick={refresh}>Refresh Data</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelCustomReport" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={previewColumns}>
        <FormSection id="sectionReportData" title="Report Data">
          <Show when={preview.error}>
            <Alert tone="danger" title={pageTitle}>{errorMessage(preview.error)}</Alert>
          </Show>
          <DataTable level="secondary"
            id="tblCustomReportPreview"
            searchable={false}
            columns={tableColumns}
            data={previewData?.rows ?? []}
            getRowId={(row) => intToText(row.id)}
            loading={preview.isLoading || preview.isFetching}
            emptyTitle="No Rows Found"
            emptyDescription="The parish has no one of this report type yet."
            server={{ total: previewData?.totalCount ?? 0, state: previewState, onStateChange: setPreviewState }}
          />
        </FormSection>
      </Show>
    </Stack>
  )
  //#endregion
}
