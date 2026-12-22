import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Eye, Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSpan, FormTextField, FormTextarea, Select } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, PrimaryCard, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { CustomReportResultTable } from '../components/CustomReportResultTable'
import { useCustomReport, useCustomReportColumns, useCustomReportRun, useSaveCustomReport } from '../hooks/useCustomReports'
import type { CustomReportFormValues, CustomReportPreviewTarget } from '../types/CustomReport.types'
import {
  CUSTOM_REPORT_PATHS,
  CUSTOM_REPORT_TITLE,
  CUSTOM_REPORT_TYPE_OPTIONS,
  customReportTargetFromState,
  emptyCustomReport,
  toCustomReportFormValues,
  toCustomReportInput,
  toPreviewRunQuery,
} from '../utils/customReportUtils'
import { CUSTOM_REPORT_FIELD_LIMITS, customReportSchema, validateCustomReportPreview } from '../validators/CustomReport.validator'
import { CustomReportColumnPicker } from './partials/CustomReportColumnPicker'

/**
 * Add and edit one custom report (legacy custom report builder). An add starts with the type chooser (Pastor, Staff, Religious Orders Men or Religious Orders Women); the columns the person can pick
 * are the server's catalogue of that type, grouped by category, and changing the type clears the selection. An edit keeps the type (it never changes). Preview runs the report
 * for the chosen columns without saving it (a page of the result below the form); Save stores the name, the description and the columns in the order they were chosen.
 */
function CustomReportForm({ isEdit, id }: { isEdit: boolean; id: number | undefined }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(CUSTOM_REPORT_PATHS.list)
  const existing = useCustomReport(id)
  const save = useSaveCustomReport(id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [preview, setPreview] = useState<CustomReportPreviewTarget>()
  const [previewState, setPreviewState] = useState<TableState>(INITIAL_TABLE_STATE)
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { errors, isDirty, isSubmitting } } = useForm<CustomReportFormValues>({
    resolver: zodResolver(customReportSchema),
    defaultValues: emptyCustomReport(),
    values: existing.data ? toCustomReportFormValues(existing.data) : undefined,
  })
  const [typeIdText, columnIds] = useWatch({ control, name: ['typeId', 'columnIds'] })
  //#endregion

  //#region Functions
  const catalogue = useCustomReportColumns(toPositiveInt(typeIdText))
  const { run } = useCustomReportRun(toPreviewRunQuery(preview, previewState))
  //#endregion

  //#region Handlers
  const handleTypeChange = (typeId: string | null) => {
    setValue('typeId', typeId ?? '', { shouldDirty: true, shouldValidate: true })
    setValue('columnIds', [], { shouldDirty: true })
    setPreview(undefined)
    setPreviewState(INITIAL_TABLE_STATE)
  }

  const handleColumnsChange = (next: string[]) => {
    setValue('columnIds', next, { shouldDirty: true, shouldValidate: true })
  }

  const handlePreview = () => {
    const message = validateCustomReportPreview(typeIdText, columnIds)
    if (message) {
      notify.warning(CUSTOM_REPORT_TITLE, message)
      return
    }
    setPreview({ typeId: typeIdText, columnIds })
    setPreviewState(INITIAL_TABLE_STATE)
  }

  const handleValid = async (values: CustomReportFormValues) => {
    setFormError(undefined)
    try {
      notify.result(CUSTOM_REPORT_TITLE, await save.mutateAsync(toCustomReportInput(values)))
      void navigate(CUSTOM_REPORT_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (invalid: FieldErrors<CustomReportFormValues>) => {
    notify.error(CUSTOM_REPORT_TITLE, collectFieldErrorMessages(invalid))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={CUSTOM_REPORT_PATHS.list} replace />
  if (isEdit && existing.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={CUSTOM_REPORT_TITLE}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={isEdit ? 'Edit Custom Report' : 'Add Custom Report'} />
      <Form id="formCustomReport" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={CUSTOM_REPORT_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionCustomReportDetails" title="Report Details">
          <FormGrid>
            <Select
              id="ddlCustomReportType"
              label="Report Type"
              required
              clearable={false}
              disabled={isEdit}
              placeholder="Select report type"
              options={CUSTOM_REPORT_TYPE_OPTIONS}
              value={typeIdText}
              onChange={handleTypeChange}
              error={errors.typeId?.message}
            />
            <FormTextField id="txtCustomReportName" control={control} name="name" label="Report Name" required autoFocus={isEdit} placeholder="Enter report name" maxLength={CUSTOM_REPORT_FIELD_LIMITS.name} />
            <FormSpan>
              <FormTextarea id="txtaCustomReportDescription" control={control} name="description" label="Report Description" placeholder="Enter report description" rows={3} maxLength={CUSTOM_REPORT_FIELD_LIMITS.description} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormSection id="sectionCustomReportColumns" title="Columns" description="Columns appear in the report in the order you select them.">
          <CustomReportColumnPicker
            groups={catalogue.data}
            loading={catalogue.isLoading}
            hasType={toPositiveInt(typeIdText) !== undefined}
            selected={columnIds}
            onChange={handleColumnsChange}
            error={errors.columnIds?.message}
          />
          <Show when={catalogue.error}>
            <Alert tone="danger" title={CUSTOM_REPORT_TITLE}>{errorMessage(catalogue.error)}</Alert>
          </Show>
          <Row justify="end">
            <Button id="btnPreviewCustomReport" variant="outline" startIcon={<Icon as={Eye} />} onClick={handlePreview}>Preview</Button>
          </Row>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveCustomReport" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelCustomReport" variant="outline" onClick={() => { void navigate(CUSTOM_REPORT_PATHS.list) }}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={preview}>
        <PrimaryCard title="Preview">
          <CustomReportResultTable
            id="tblCustomReportPreview"
            result={run.data}
            loading={run.isLoading || run.isFetching}
            error={run.error}
            state={previewState}
            onStateChange={setPreviewState}
          />
        </PrimaryCard>
      </Show>
    </Stack>
  )
  //#endregion
}

/** The add and edit screen of a custom report (`/add-custom-report` and `/edit-custom-report`): an edit takes the id from `location.state`, an add has none. */
export default function CustomReportFormPage() {
  const location = useLocation()
  const isEdit = location.pathname === CUSTOM_REPORT_PATHS.edit
  const id = isEdit ? customReportTargetFromState(location.state)?.id : undefined
  return <CustomReportForm key={`${location.pathname}-${String(id)}`} isEdit={isEdit} id={id} />
}
