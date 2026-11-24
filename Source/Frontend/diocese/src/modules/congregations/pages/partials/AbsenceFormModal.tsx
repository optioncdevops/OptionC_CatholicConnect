import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { INITIAL_TABLE_STATE } from '@app/components/dataTable'
import { FormSelect, FormTextarea, FormTextField, InputField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useCongregationAbsenceOptions, useCongregationMembers, useSaveCongregationAbsence } from '../../hooks/useCongregationDetails'
import type { CongregationAbsence, CongregationAbsenceFormValues } from '../../types/Congregation.types'
import { emptyAbsence, memberName, toAbsenceFields, toAbsenceFormValues, toLookupOptions, toMemberOptions, toMemberQuery, type CongregationKindConfig } from '../../utils/congregationUtils'
import { CONGREGATION_ASSIGNMENT_LIMITS, congregationAbsenceSchema } from '../../validators/Congregation.validator'

export interface AbsenceFormModalProps {
  kind: CongregationKindConfig
  presenceId: number
  /** The member of the Member Details page; `undefined` on Congregation Details, where the dialog asks for the member. */
  member?: { id: number; firstName: string; lastName: string }
  /** The absence to edit, or `undefined` to add one. */
  absence?: CongregationAbsence
  /** The diocese's country (the default Country of a new absence). */
  dioceseCountryId: number | null | undefined
  onClose: () => void
}

/**
 * The Add Absence and Edit Absence dialog (decision RC8, record only): the member (on Congregation Details), the purpose, the country (the diocese's by default), city, host
 * institution, address, contact phone and e-mail, Start Date, Expected Return Date, Return Date (a past absence can be recorded whole) and notes. It closes after a successful save.
 */
export function AbsenceFormModal({ kind, presenceId, member, absence, dioceseCountryId, onClose }: AbsenceFormModalProps) {
  //#region States
  const [memberSearch, setMemberSearch] = useState('')
  //#endregion

  //#region Form
  const needsMember = member === undefined && absence === undefined
  const { control, handleSubmit } = useForm<CongregationAbsenceFormValues>({
    resolver: zodResolver(congregationAbsenceSchema(needsMember)),
    defaultValues: absence ? toAbsenceFormValues(absence) : emptyAbsence(dioceseCountryId),
  })
  //#endregion

  //#region Hooks
  const debouncedMember = useDebounce(memberSearch, appConfig.searchDebounceMs)
  const save = useSaveCongregationAbsence(kind, absence?.id)
  const options = useCongregationAbsenceOptions(kind)
  const members = useCongregationMembers(kind, { ...toMemberQuery(presenceId, { ...INITIAL_TABLE_STATE, pageSize: 20, search: debouncedMember }, null), sortBy: 'name' })
  //#endregion

  //#region Handlers
  const onValid = (values: CongregationAbsenceFormValues) => {
    const memberId = member?.id ?? absence?.memberId ?? toPositiveInt(values.memberId) ?? 0
    save.mutate({ memberId, fields: toAbsenceFields(values) }, {
      onSuccess: (result) => { notify.result(kind.title, result); onClose() },
      onError: (e) => { notify.failure(kind.title, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<CongregationAbsenceFormValues>) => {
    notify.error(kind.title, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id={`dlg${absence ? 'Edit' : 'Add'}${kind.label}Absence`}
      open
      onClose={onClose}
      title={absence ? 'Edit Absence' : 'Add Absence'}
      footer={(
        <>
          <Button id={`btnSave${kind.label}Absence`} variant="primary" startIcon={<Icon as={Save} />} loading={save.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id={`btnCancel${kind.label}Absence`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        {needsMember ? (
          <FormSelect id="ddlAbsenceMember" control={control} name="memberId" label="Member" required placeholder="Select member" options={toMemberOptions(members.data?.items ?? [])} onSearch={setMemberSearch} loading={members.isFetching} />
        ) : (
          <InputField id="txtAbsenceMember" label="Member" value={memberName(member ?? absence ?? { firstName: '', lastName: '' })} readOnly disabled />
        )}
        <FormSelect id="ddlAbsencePurpose" control={control} name="absencePurposeId" label="Purpose" required placeholder="Select purpose" searchable={false} options={toLookupOptions(options.data?.purposes ?? [])} loading={options.isFetching} />
        <FormSelect id="ddlAbsenceCountry" control={control} name="countryId" label="Country" required placeholder="Select country" options={toLookupOptions(options.data?.countries ?? [])} loading={options.isFetching} />
        <FormTextField id="txtAbsenceCity" control={control} name="city" label="City" required placeholder="Enter city" maxLength={CONGREGATION_ASSIGNMENT_LIMITS.city} />
        <FormTextField id="txtAbsenceHostInstitution" control={control} name="hostInstitution" label="Host Institution" placeholder="Enter host institution" maxLength={CONGREGATION_ASSIGNMENT_LIMITS.hostInstitution} />
        <FormTextField id="txtAbsenceAddress" control={control} name="addressAbroad" label="Address" placeholder="Enter address" maxLength={CONGREGATION_ASSIGNMENT_LIMITS.address} />
        <FormTextField id="txtAbsenceContactPhone" control={control} name="contactPhone" label="Contact Phone" placeholder="Enter contact phone" maxLength={CONGREGATION_ASSIGNMENT_LIMITS.phone} />
        <FormTextField id="txtAbsenceContactEmail" control={control} name="contactEmail" label="Contact Email" type="email" placeholder="Enter contact email" maxLength={CONGREGATION_ASSIGNMENT_LIMITS.email} />
        <FormTextField id="dtpAbsenceStartDate" control={control} name="startDate" label="Start Date" type="date" required placeholder="Select start date" />
        <FormTextField id="dtpAbsenceExpectedReturnDate" control={control} name="expectedReturnDate" label="Expected Return Date" type="date" placeholder="Select expected return date" />
        <FormTextField id="dtpAbsenceReturnDate" control={control} name="returnDate" label="Return Date" type="date" placeholder="Select return date" />
        <FormTextarea id="txtaAbsenceNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={CONGREGATION_ASSIGNMENT_LIMITS.notes} />
      </Stack>
    </Modal>
  )
  //#endregion
}
