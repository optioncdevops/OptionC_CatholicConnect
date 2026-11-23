import { useEffect, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { INITIAL_TABLE_STATE } from '@app/components/dataTable'
import { FormSelect, FormTextarea, FormTextField, InputField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useAbsenceOptions, useMembers, useSaveAbsence } from '../hooks/useMembers'
import type { Absence, AbsenceFormValues, MemberRef } from '../types/Member.types'
import { emptyAbsence, memberName, toAbsenceFields, toAbsenceFormValues, toLookupOptions, toMemberOptions, toMemberQuery } from '../utils/memberUtils'
import { ASSIGNMENT_FIELD_LIMITS, absenceSchema } from '../validators/Member.validator'

/** The number of members one search of the Member select returns. */
const MEMBER_SEARCH_PAGE_SIZE = 20

export interface AbsenceFormModalProps {
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
  /** The member of the Member Details page; `undefined` on the Away & Abroad page, where the dialog asks for the member. */
  member?: MemberRef
  /** The absence to edit, or `undefined` to add one. */
  absence?: Absence
  onClose: () => void
}

/**
 * The Add Absence and Edit Absence dialog (record only): the member (on the Away & Abroad page), the purpose, the country (the diocese's by default), city, host
 * institution, address, contact phone and e-mail, Start Date, Expected Return Date, Return Date (a past absence can be recorded whole) and notes.
 */
export function AbsenceFormModal({ pageTitle, member, absence, onClose }: AbsenceFormModalProps) {
  //#region States
  const [memberSearch, setMemberSearch] = useState('')
  //#endregion

  //#region Hooks
  const debouncedMember = useDebounce(memberSearch, appConfig.searchDebounceMs)
  const save = useSaveAbsence(absence?.id)
  const options = useAbsenceOptions(member?.presenceId ?? absence?.presenceId)
  const members = useMembers({ ...toMemberQuery({ ...INITIAL_TABLE_STATE, pageSize: MEMBER_SEARCH_PAGE_SIZE, search: debouncedMember }, null, null, null), sortBy: 'name' })
  //#endregion

  //#region Form
  const needsMember = member === undefined && absence === undefined
  const { control, handleSubmit, setValue } = useForm<AbsenceFormValues>({
    resolver: zodResolver(absenceSchema(needsMember)),
    defaultValues: absence ? toAbsenceFormValues(absence) : emptyAbsence(options.data?.dioceseCountryId),
  })
  const countryId = useWatch({ control, name: 'countryId' })
  //#endregion

  //#region Effects
  // A new absence takes the diocese's country once the options have loaded (the form may have opened before them).
  const defaultCountry = options.data?.dioceseCountryId
  useEffect(() => {
    if (!absence && countryId === '' && defaultCountry) setValue('countryId', String(defaultCountry))
  }, [absence, countryId, defaultCountry, setValue])
  //#endregion

  //#region Handlers
  const onValid = (values: AbsenceFormValues) => {
    const target = member?.id ?? absence?.memberId ?? toPositiveInt(values.memberId) ?? 0
    save.mutate({ memberId: target, fields: toAbsenceFields(values) }, {
      onSuccess: (result) => { notify.result(pageTitle, result); onClose() },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<AbsenceFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id={`dlg${absence ? 'Edit' : 'Add'}Absence`}
      open
      onClose={onClose}
      title={absence ? 'Edit Absence' : 'Add Absence'}
      footer={(
        <>
          <Button id="btnSaveAbsence" variant="primary" startIcon={<Icon as={Save} />} loading={save.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id="btnCancelAbsence" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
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
        <FormTextField id="txtAbsenceCity" control={control} name="city" label="City" required placeholder="Enter city" maxLength={ASSIGNMENT_FIELD_LIMITS.city} />
        <FormTextField id="txtAbsenceHostInstitution" control={control} name="hostInstitution" label="Host Institution" placeholder="Enter host institution" maxLength={ASSIGNMENT_FIELD_LIMITS.hostInstitution} />
        <FormTextField id="txtAbsenceAddress" control={control} name="addressAbroad" label="Address" placeholder="Enter address" maxLength={ASSIGNMENT_FIELD_LIMITS.address} />
        <FormTextField id="txtAbsenceContactPhone" control={control} name="contactPhone" label="Contact Phone" placeholder="Enter contact phone" maxLength={ASSIGNMENT_FIELD_LIMITS.phone} />
        <FormTextField id="txtAbsenceContactEmail" control={control} name="contactEmail" label="Contact Email" type="email" placeholder="Enter contact email" maxLength={ASSIGNMENT_FIELD_LIMITS.email} />
        <FormTextField id="dtpAbsenceStartDate" control={control} name="startDate" label="Start Date" type="date" required placeholder="Select start date" />
        <FormTextField id="dtpAbsenceExpectedReturnDate" control={control} name="expectedReturnDate" label="Expected Return Date" type="date" placeholder="Select expected return date" />
        <FormTextField id="dtpAbsenceReturnDate" control={control} name="returnDate" label="Return Date" type="date" placeholder="Select return date" />
        <FormTextarea id="txtaAbsenceNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={ASSIGNMENT_FIELD_LIMITS.notes} />
      </Stack>
    </Modal>
  )
  //#endregion
}
