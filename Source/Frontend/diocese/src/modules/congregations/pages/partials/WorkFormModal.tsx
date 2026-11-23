import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { FormCheckbox, FormGrid, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import {
  useCongregationAssignmentOptions,
  useCongregationParishOptions,
  useCongregationWork,
  useCongregationWorkOptions,
  useSaveCongregationWork,
} from '../../hooks/useCongregationDetails'
import type { CongregationWorkDetail, CongregationWorkFormValues } from '../../types/Congregation.types'
import {
  ASSIGNMENT_KIND_INSTITUTION,
  EMPTY_WORK,
  toLookupOptions,
  toParishOptions,
  toTargetOptions,
  toWorkFields,
  toWorkFormValues,
  type CongregationKindConfig,
} from '../../utils/congregationUtils'
import { CONGREGATION_WORK_LIMITS, congregationWorkSchema } from '../../validators/Congregation.validator'

export interface WorkFormModalProps {
  kind: CongregationKindConfig
  presenceId: number
  /** The work to edit, or `undefined` to add one. */
  workId?: number
  onClose: () => void
}

interface WorkFormProps extends WorkFormModalProps {
  existing?: CongregationWorkDetail
}

/** The fields of the dialog, once the edited work (if any) is read. */
function WorkForm({ kind, presenceId, workId, existing, onClose }: WorkFormProps) {
  //#region States
  const [parishSearch, setParishSearch] = useState('')
  const [institutionSearch, setInstitutionSearch] = useState('')
  //#endregion

  //#region Hooks
  const debouncedParish = useDebounce(parishSearch, appConfig.searchDebounceMs)
  const debouncedInstitution = useDebounce(institutionSearch, appConfig.searchDebounceMs)
  const save = useSaveCongregationWork(kind, presenceId, workId)
  const options = useCongregationWorkOptions(kind)
  const parishes = useCongregationParishOptions(kind, undefined, debouncedParish)
  const institutions = useCongregationAssignmentOptions(kind, presenceId, toPositiveInt(ASSIGNMENT_KIND_INSTITUTION) ?? 0, debouncedInstitution)
  //#endregion

  //#region Form
  const { control, handleSubmit } = useForm<CongregationWorkFormValues>({ resolver: zodResolver(congregationWorkSchema), defaultValues: existing ? toWorkFormValues(existing) : EMPTY_WORK })
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const workTypeOptions = toLookupOptions(options.data?.workTypes ?? [])
  const parishOptions = toParishOptions(parishes.data ?? [])
  if (existing?.parishId && existing.parishName && !parishOptions.some((option) => option.value === String(existing.parishId))) {
    parishOptions.unshift({ value: String(existing.parishId), label: existing.parishName })
  }
  const institutionOptions = toTargetOptions(institutions.data?.targets ?? [])
  if (existing?.parishInstitutionId && existing.parishInstitutionName && !institutionOptions.some((option) => option.value === String(existing.parishInstitutionId))) {
    institutionOptions.unshift({ value: String(existing.parishInstitutionId), label: existing.parishInstitutionName })
  }
  //#endregion

  //#region Handlers
  const onValid = (values: CongregationWorkFormValues) => {
    save.mutate(toWorkFields(values, existing), {
      onSuccess: (result) => { notify.result(kind.title, result); onClose() },
      onError: (e) => { notify.failure(kind.title, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<CongregationWorkFormValues>) => {
    notify.error(kind.title, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id={`dlg${workId === undefined ? 'Add' : 'Edit'}${kind.label}Work`}
      open
      onClose={onClose}
      title={workId === undefined ? 'Add Work' : 'Edit Work'}
      footer={(
        <>
          <Button id={`btnSave${kind.label}Work`} variant="primary" startIcon={<Icon as={Save} />} loading={save.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id={`btnCancel${kind.label}Work`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormGrid cols={2}>
          <FormTextField id="txtWorkName" control={control} name="name" label="Work Name" required autoFocus placeholder="Enter work name" maxLength={CONGREGATION_WORK_LIMITS.name} />
          <FormSelect id="ddlWorkType" control={control} name="workTypeId" label="Work Type" required placeholder="Select work type" searchable={false} options={workTypeOptions} loading={options.isFetching} />
          <FormSelect id="ddlWorkParish" control={control} name="parishId" label="Parish" placeholder="Select parish" clearable options={parishOptions} onSearch={setParishSearch} loading={parishes.isFetching} />
          <FormSelect
            id="ddlWorkParishInstitution"
            control={control}
            name="parishInstitutionId"
            label="Parish Institution"
            placeholder="Select parish institution"
            clearable
            options={institutionOptions}
            onSearch={setInstitutionSearch}
            loading={institutions.isFetching}
          />
          <FormTextField id="dtpWorkStartedOn" control={control} name="startedOn" label="Started On" type="date" placeholder="Select started on" max={today} />
          <FormTextField id="dtpWorkEndedOn" control={control} name="endedOn" label="Ended On" type="date" placeholder="Select ended on" />
          <FormTextField id="txtWorkAddressLine1" control={control} name="addressLine1" label="Address Line 1" placeholder="Enter address line 1" maxLength={CONGREGATION_WORK_LIMITS.address} />
          <FormTextField id="txtWorkAddressLine2" control={control} name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={CONGREGATION_WORK_LIMITS.address} />
          <FormTextField id="txtWorkCity" control={control} name="city" label="City" placeholder="Enter city" maxLength={CONGREGATION_WORK_LIMITS.city} />
          <FormTextField id="txtWorkZipCode" control={control} name="zipCode" label="Zip Code" placeholder="Enter zip code" maxLength={CONGREGATION_WORK_LIMITS.zip} />
          <FormTextField id="txtWorkPhone" control={control} name="phone" label="Phone" placeholder="Enter phone" maxLength={CONGREGATION_WORK_LIMITS.phone} />
          <FormTextField id="txtWorkEmail" control={control} name="email" label="Email" type="email" placeholder="Enter email" maxLength={CONGREGATION_WORK_LIMITS.email} />
          <FormTextField id="txtWorkWebsite" control={control} name="website" label="Website" placeholder="Enter website" maxLength={CONGREGATION_WORK_LIMITS.website} />
        </FormGrid>
        <FormTextarea id="txtaWorkNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={CONGREGATION_WORK_LIMITS.notes} />
        <FormCheckbox id="chkWorkActive" control={control} name="isActive" label="Active" />
      </Stack>
    </Modal>
  )
  //#endregion
}

/**
 * The Add Work and Edit Work dialog (RC5): name, type, the parish it is located in and the parish institution it is (both searched on the server among those of the diocese; the
 * API sets the parish of a work given only its institution), the dates, address, contact, website, notes and Active. It is mounted only while open; an edit reads the work first.
 * It closes after a successful save and stays open on a refusal.
 */
export function WorkFormModal(props: WorkFormModalProps) {
  const existing = useCongregationWork(props.kind, props.workId)
  if (props.workId === undefined) return <WorkForm {...props} />
  if (existing.isLoading) return <PageSpinner />
  if (existing.error || !existing.data) return <Alert tone="danger" title={props.kind.title}>{errorMessage(existing.error)}</Alert>
  return <WorkForm {...props} existing={existing.data} />
}
