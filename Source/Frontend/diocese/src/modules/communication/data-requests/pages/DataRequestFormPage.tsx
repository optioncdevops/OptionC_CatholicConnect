import { useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { ArrowLeft, Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea, QuickAddButton } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useDataRequestFormOptions, useDataRequestList, useSaveDataRequest } from '../hooks/useDataRequests'
import type { DataRequestFormValues } from '../types/DataRequest.types'
import { DATA_REQUEST_PATHS, DATA_REQUEST_TITLE, categoryIdFromState, categoryOptionByName, emptyDataRequest, requestIdFromState, toDataRequestFormValues, toDataRequestInput } from '../utils/dataRequestUtils'
import { DATA_REQUEST_FIELD_LIMITS, dataRequestSchema } from '../validators/DataRequest.validator'
import { CategoryFormModal } from './partials/CategoryFormModal'

/**
 * Add and edit one data request to the Catholic schools (legacy `/request`): the name, the category, the type of data asked for, the type of
 * schools (All Catholic Schools only: the owner dropped Religious Ed), the due date, the description and whether it is mandatory. The legacy
 * API has no read of one request, so an edit takes the request from the active request list (the id in `location.state`).
 */
export default function DataRequestFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === DATA_REQUEST_PATHS.edit
  const id = isEdit ? requestIdFromState(location.state) : undefined
  const access = useFeatureAccess(DATA_REQUEST_PATHS.list)
  const options = useDataRequestFormOptions()
  const requests = useDataRequestList()
  const save = useSaveDataRequest()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [today] = useState(todayIsoDate)
  const [categoryAddOpen, setCategoryAddOpen] = useState(false)
  //#endregion

  //#region Form
  const existing = useMemo(() => (id === undefined ? undefined : requests.data?.find((request) => request.id === id)), [id, requests.data])
  const savedDueDate = isEdit ? existing?.dueDate ?? '' : ''
  const schema = useMemo(() => dataRequestSchema(today, savedDueDate), [today, savedDueDate])
  const { control, handleSubmit, setValue, formState: { isDirty, isSubmitting } } = useForm<DataRequestFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyDataRequest(categoryIdFromState(location.state)),
    values: existing ? toDataRequestFormValues(existing) : undefined,
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: DataRequestFormValues) => {
    setFormError(undefined)
    try {
      notify.result(DATA_REQUEST_TITLE, await save.mutateAsync(toDataRequestInput(values, id)))
      void navigate(DATA_REQUEST_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<DataRequestFormValues>) => {
    notify.error(DATA_REQUEST_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)

  // The legacy save answers no id: read the options again and select the category with the saved name.
  const categoryAdded = async (name: string) => {
    const fresh = await options.refetch()
    const added = categoryOptionByName(fresh.data?.categories ?? [], name)
    if (added) setValue('categoryId', added.value, { shouldValidate: true, shouldDirty: true })
  }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={DATA_REQUEST_PATHS.list} replace />
  if (isEdit && requests.isLoading) return <PageSpinner />
  if (isEdit && requests.error) return <Alert tone="danger" title={DATA_REQUEST_TITLE}>{errorMessage(requests.error)}</Alert>
  if (isEdit && !existing) {
    return (
      <Stack gap={6}>
        <PageHeader
          id="txtPageTitle"
          title={DATA_REQUEST_TITLE}
          actions={<Button id="btnBackToDataRequests" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(DATA_REQUEST_PATHS.list) }}>Back</Button>}
        />
        <EmptyState title="Data Request Not Found" description="This data request is not one of the diocese's active data requests." />
      </Stack>
    )
  }

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={isEdit ? 'Edit Data Request' : 'Add Data Request'} />
      <Form id="formDataRequest" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={DATA_REQUEST_TITLE} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <Show when={options.error}>
          <Alert tone="danger" title={DATA_REQUEST_TITLE}>{errorMessage(options.error)}</Alert>
        </Show>
        <Show when={isEdit}>
          <Alert id="txtEditNote" tone="info">You may modify a data request as long as no school has made a submission.</Alert>
        </Show>
        <FormSection id="sectionDataRequestDetails" title="Data Request Details">
          <FormGrid cols={3}>
            <FormTextField id="txtDataRequestName" control={control} name="name" label="Request Name" required autoFocus placeholder="Enter request name" maxLength={DATA_REQUEST_FIELD_LIMITS.name} />
            <FormSelect id="ddlDataRequestCategory" control={control} name="categoryId" label="Category" required placeholder="Select category" options={options.data?.categories ?? []} loading={options.isLoading}
              actionButton={access.canWrite ? <QuickAddButton id="ibtnAddDataRequestCategory" label="Add Category" onClick={() => { setCategoryAddOpen(true) }} disabled={isSubmitting} /> : undefined} />
            <FormSelect id="ddlDataRequestType" control={control} name="typeId" label="Type Of Data Requested" required placeholder="Select type of data requested" options={options.data?.types ?? []} loading={options.isLoading} />
            <FormSelect id="ddlDataRequestSchoolType" control={control} name="schoolType" label="Type Of Schools" required placeholder="Select type of schools" options={options.data?.schoolTypes ?? []} loading={options.isLoading} />
            <FormTextField id="dtpDataRequestDueDate" control={control} name="dueDate" label="Due Date" type="date" clearable={false} required placeholder="Select due date" min={savedDueDate !== '' && savedDueDate < today ? savedDueDate : today} />
            <FormCheckbox fieldAligned id="chkDataRequestMandatory" control={control} name="isMandatory" label="Mandatory Submission" />
            <FormSpan>
              <FormTextarea id="txtaDataRequestDescription" control={control} name="description" label="Description" required placeholder="Enter description" rows={6} maxLength={DATA_REQUEST_FIELD_LIMITS.description} showCount />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveDataRequest" type="submit" variant="primary" loading={save.isPending}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelDataRequest" variant="outline" onClick={() => { void navigate(DATA_REQUEST_PATHS.list) }}>Cancel</Button>
        </FormActions>
      </Form>
      <CategoryFormModal open={categoryAddOpen} onSaved={(name) => { void categoryAdded(name) }} onClose={() => { setCategoryAddOpen(false) }} />
    </Stack>
  )
  //#endregion
}
