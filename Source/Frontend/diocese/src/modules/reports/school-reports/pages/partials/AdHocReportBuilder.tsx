import { useMemo, useState } from 'react'
import { Play, Save, Trash2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { Controller, useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormTextField, FormTextarea } from '@app/components/formControls'
import { Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, EmptyState, Icon, SecondaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { ReportTableCard } from '../../components/ReportTableCard'
import { useAdHocResults, useDeleteAdHocReport, useSaveAdHocReport } from '../../hooks/useAdHocReports'
import type { AdHocDefinition, AdHocFormValues, AdHocRun, AdHocType } from '../../types/AdHocReport.types'
import { toAdHocResultsQuery, toSaveAdHocInput } from '../../utils/adHocReportUtils'
import { SCHOOL_REPORT_PATHS } from '../../utils/schoolReportUtils'
import { AD_HOC_FIELD_LIMITS, VISIBLE_TO_OPTIONS, adHocReportSchema, adHocRunFields, validateAdHocRun } from '../../validators/AdHocReport.validator'
import { AdHocColumnPicker } from './AdHocColumnPicker'
import { AdHocFilterFields } from './AdHocFilterFields'

export interface AdHocReportBuilderProps {
  type: AdHocType
  /** The saved report's id; undefined for a new report. */
  id: number | undefined
  definition: AdHocDefinition
  canWrite: boolean
  pageTitle: string
}

/**
 * The ad hoc builder of one type (legacy `/ad-hoc/{type}`): the filters, the columns, "Run Report" (the rows on screen) and the saved
 * template (name, category, sharing, description). A run needs only the filters and at least one column; a save needs every field and
 * Read/Write. The legacy API answers the whole result at once (no paging), so the table pages in the browser.
 */
export function AdHocReportBuilder({ type, id, definition, canWrite, pageTitle }: AdHocReportBuilderProps) {
  //#region Hooks
  const navigate = useNavigate()
  const save = useSaveAdHocReport()
  const remove = useDeleteAdHocReport()
  const schema = useMemo(() => adHocReportSchema(type), [type])
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [submitted, setSubmitted] = useState<AdHocRun>()
  const [confirmDelete, setConfirmDelete] = useState(false)
  //#endregion

  //#region Form
  const { control, handleSubmit, getValues, trigger, formState: { isSubmitting } } = useForm<AdHocFormValues>({
    resolver: zodResolver(schema),
    defaultValues: definition.values,
  })
  //#endregion

  //#region Functions
  const results = useAdHocResults(type, submitted?.query, submitted?.run ?? 0)
  //#endregion

  //#region Handlers
  const handleRun = () => {
    const values = getValues()
    const messages = validateAdHocRun(type, values)
    if (messages.length > 0) {
      void trigger(adHocRunFields(type))
      notify.error(pageTitle, messages)
      return
    }
    setSubmitted((current) => ({ query: toAdHocResultsQuery(type, values), run: (current?.run ?? 0) + 1 }))
  }

  const onValid = async (values: AdHocFormValues) => {
    setFormError(undefined)
    try {
      const result = await save.mutateAsync(toSaveAdHocInput(type, values, id))
      notify.result(pageTitle, result)
      if ((result.data ?? 0) > 0) void navigate(SCHOOL_REPORT_PATHS.adHocList)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<AdHocFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const handleConfirmDelete = () => {
    if (id === undefined) return
    remove.mutate(id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmDelete(false); void navigate(SCHOOL_REPORT_PATHS.adHocList) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmDelete(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Form id="formAdHocReport" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtRequiredNote" />
      <FormSection id="sectionReportFilters" title="Report Filters" level="secondary">
        <AdHocFilterFields control={control} type={type} definition={definition} />
      </FormSection>
      <FormSection id="sectionReportColumns" title="Report Columns" level="secondary">
        <Controller
          control={control}
          name="columns"
          render={({ field, fieldState }) => <AdHocColumnPicker groups={definition.columnGroups} selected={field.value} onChange={field.onChange} error={fieldState.error?.message} />}
        />
        <Row justify="end">
          <Button id="btnRunAdHocReport" startIcon={<Icon as={Play} />} loading={results.isFetching} onClick={handleRun}>Run Report</Button>
        </Row>
      </FormSection>
      <Stack gap={6}>
        <Show when={results.error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(results.error)}</Alert>
        </Show>
        {submitted === undefined ? (
          <SecondaryCard id="sectionAdHocResults" title="Report Data">
            <EmptyState title="Run The Report" description="Choose the filters and the columns, then select Run Report." />
          </SecondaryCard>
        ) : (
          <ReportTableCard
            id="adHocResults"
            title="Report Data"
            columns={results.data?.columns ?? []}
            rows={results.data?.rows ?? []}
            loading={results.isLoading || results.isFetching}
            exportFileName={`${type}-ad-hoc-report`}
            nested
          />
        )}
      </Stack>
      <FormSection id="sectionSaveReportTemplate" title="Save Report Template" level="secondary">
        <FormGrid cols={3}>
          <FormTextField id="txtReportName" control={control} name="name" label="Report Name" placeholder="Enter report name" required maxLength={AD_HOC_FIELD_LIMITS.name} autoComplete="off" />
          <FormSelect id="ddlReportCategory" control={control} name="category" label="Category" placeholder="Select category" required clearable={false} options={definition.categoryOptions} />
          <FormRadioGroup id="rdoShareReport" control={control} name="visibleTo" legend="Share Report" required inline options={[...VISIBLE_TO_OPTIONS]} />
        </FormGrid>
        <FormTextarea id="txtaReportDescription" control={control} name="description" label="Description" placeholder="Enter description" maxLength={AD_HOC_FIELD_LIMITS.description} showCount />
      </FormSection>
      <FormActions>
        <Show when={canWrite}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveAdHocReport" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Show when={canWrite && id !== undefined}>
          <Button startIcon={<Icon as={Trash2} />} id="btnDeleteAdHocReport" variant="danger" onClick={() => { setConfirmDelete(true) }}>Delete</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelAdHocReport" variant="outline" onClick={() => { void navigate(SCHOOL_REPORT_PATHS.adHocList) }}>Cancel</Button>
      </FormActions>
      <ConfirmDialog
        id="dlgDeleteAdHocReport"
        open={confirmDelete}
        title="Delete Ad Hoc Report"
        message="Are you sure to delete this Ad Hoc Report?"
        recordName={definition.name}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setConfirmDelete(false) }}
      />
    </Form>
  )
  //#endregion
}
