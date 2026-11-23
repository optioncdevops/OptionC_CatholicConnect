import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { FormCheckbox, FormGrid, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useSaveWork, useWork, useWorkOptions } from '../../hooks/useWorks'
import type { WorkDetail, WorkFormValues, WorkPresenceOption } from '../../types/Work.types'
import { EMPTY_WORK, toLookupOptions, toParishOptions, toPresenceOptions, toWorkFields, toWorkFormValues } from '../../utils/workUtils'
import { WORK_FIELD_LIMITS, workSchema } from '../../validators/Work.validator'

export interface WorkFormModalProps {
  /** The page title: the title of every toast (rule F-11). */
  pageTitle: string
  /** The work to edit, or `undefined` to add one. */
  workId?: number
  /** The dioceses of the scope (the Diocese select of a new work). */
  presences: readonly WorkPresenceOption[]
  onClose: () => void
}

interface WorkFormProps extends WorkFormModalProps {
  existing?: WorkDetail
}

/** The fields of the dialog, once the edited work (if any) is read. */
function WorkForm({ pageTitle, workId, presences, existing, onClose }: WorkFormProps) {
  //#region States
  const [parishSearch, setParishSearch] = useState('')
  //#endregion

  //#region Form
  const isNew = workId === undefined
  const { control, handleSubmit } = useForm<WorkFormValues>({ resolver: zodResolver(workSchema(isNew)), defaultValues: existing ? toWorkFormValues(existing) : EMPTY_WORK })
  const presenceId = useWatch({ control, name: 'presenceId' })
  //#endregion

  //#region Hooks
  const debouncedSearch = useDebounce(parishSearch, appConfig.searchDebounceMs)
  const save = useSaveWork(workId)
  const options = useWorkOptions(toPositiveInt(presenceId), debouncedSearch)
  //#endregion

  //#region Functions
  const parishOptions = toParishOptions(options.data?.parishes ?? [])
  if (existing?.parishId && existing.parishName && !parishOptions.some((option) => option.value === String(existing.parishId))) {
    parishOptions.unshift({ value: String(existing.parishId), label: existing.parishName })
  }
  //#endregion

  //#region Handlers
  const onValid = (values: WorkFormValues) => {
    save.mutate({ presenceId: toPositiveInt(values.presenceId) ?? 0, fields: toWorkFields(values, existing) }, {
      onSuccess: (result) => { notify.result(pageTitle, result); onClose() },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<WorkFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id={`dlg${isNew ? 'Add' : 'Edit'}Work`}
      open
      onClose={onClose}
      title={isNew ? 'Add Work' : 'Edit Work'}
      size="lg"
      footer={(
        <>
          <Button id="btnSaveWork" variant="primary" startIcon={<Icon as={Save} />} loading={save.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id="btnCancelWork" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormGrid cols={2}>
          <Show when={isNew}>
            <FormSelect id="ddlWorkDiocese" control={control} name="presenceId" label="Diocese" required placeholder="Select diocese" options={toPresenceOptions(presences)} />
          </Show>
          <FormTextField id="txtWorkName" control={control} name="name" label="Work Name" required autoFocus placeholder="Enter work name" maxLength={WORK_FIELD_LIMITS.name} />
          <FormSelect id="ddlWorkType" control={control} name="workTypeId" label="Work Type" required placeholder="Select work type" searchable={false} options={toLookupOptions(options.data?.workTypes ?? [])} loading={options.isFetching} />
          <FormSelect id="ddlWorkParish" control={control} name="parishId" label="Parish" placeholder="Select parish" clearable options={parishOptions} onSearch={setParishSearch} loading={options.isFetching} disabled={presenceId === ''} />
          <FormTextField id="dtpWorkStartedOn" control={control} name="startedOn" label="Started On" type="date" placeholder="Select started on" max={todayIsoDate()} />
          <FormTextField id="dtpWorkEndedOn" control={control} name="endedOn" label="Ended On" type="date" placeholder="Select ended on" />
          <FormTextField id="txtWorkAddressLine1" control={control} name="addressLine1" label="Address Line 1" placeholder="Enter address line 1" maxLength={WORK_FIELD_LIMITS.address} />
          <FormTextField id="txtWorkAddressLine2" control={control} name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={WORK_FIELD_LIMITS.address} />
          <FormTextField id="txtWorkCity" control={control} name="city" label="City" placeholder="Enter city" maxLength={WORK_FIELD_LIMITS.city} />
          <FormTextField id="txtWorkZipCode" control={control} name="zipCode" label="Zip Code" placeholder="Enter zip code" maxLength={WORK_FIELD_LIMITS.zip} />
          <FormTextField id="txtWorkPhone" control={control} name="phone" label="Phone" placeholder="Enter phone" maxLength={WORK_FIELD_LIMITS.phone} />
          <FormTextField id="txtWorkEmail" control={control} name="email" label="Email" type="email" placeholder="Enter email" maxLength={WORK_FIELD_LIMITS.email} />
          <FormTextField id="txtWorkWebsite" control={control} name="website" label="Website" type="url" placeholder="Enter website" maxLength={WORK_FIELD_LIMITS.website} />
        </FormGrid>
        <FormTextarea id="txtaWorkNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={WORK_FIELD_LIMITS.notes} />
        <FormCheckbox id="chkWorkActive" control={control} name="isActive" label="Active" />
      </Stack>
    </Modal>
  )
  //#endregion
}

/**
 * The Add Work and Edit Work dialog: the diocese (a new work only), name, type, the parish it lies in (searched on the server), the dates, address, contact,
 * website, notes and Active. An edit reads the work first. It closes after a successful save.
 */
export function WorkFormModal(props: WorkFormModalProps) {
  const existing = useWork(props.workId)
  if (props.workId === undefined) return <WorkForm {...props} />
  if (existing.isLoading) return <PageSpinner />
  if (existing.error || !existing.data) return <Alert tone="danger" title={props.pageTitle}>{errorMessage(existing.error)}</Alert>
  return <WorkForm {...props} existing={existing.data} />
}
