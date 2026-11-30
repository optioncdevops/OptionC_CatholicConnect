import { useCallback, useMemo, useState } from 'react'
import { useWatch, type Control, type UseFormGetValues, type UseFormSetValue } from 'react-hook-form'
import { FormGrid, FormSection, FormSelect, FormSpan, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { appConfig } from '@app/config/app.config'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { useDebounce } from '@app/hooks/useDebounce'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useMatrimonyMember, useMatrimonyMemberSearch } from '../../hooks/useMatrimonies'
import type { MatrimonyFormValues, MatrimonyMember, MatrimonySide } from '../../types/Matrimony.types'
import { MATRIMONY_SPOUSE_FIELDS, matrimonySpouseValues } from '../../utils/matrimonyUtils'
import { MATRIMONY_FIELD_LIMITS, MATRIMONY_MEMBER_PAGE_SIZE } from '../../validators/Matrimony.validator'

const SIDE_TITLE: Record<MatrimonySide, string> = { groom: 'Groom', bride: 'Bride' }

interface SpouseFieldsProps {
  side: MatrimonySide
  control: Control<MatrimonyFormValues>
  setValue: UseFormSetValue<MatrimonyFormValues>
  getValues: UseFormGetValues<MatrimonyFormValues>
  canWrite: boolean
  /** The member saved on this side of an edited entry, shown in the select while no search returns it. */
  stored: { value: string; label: string } | undefined
  /** The member whose data was last copied into this side. */
  applied: MatrimonyMember | undefined
  onApplied: (member: MatrimonyMember) => void
  /** The latest date of birth the date field offers (the date of the marriage, else today; the rule refuses the marriage day itself). */
  maxBirthDate: string
}

/**
 * One spouse of the matrimony form (the groom or the bride, decision P30): the member select (searched on the server; choosing a member fills the names, the date
 * of birth and the parents of the member's baptism) and the fields typed for a non-member. The parent keeps the member applied to each side for the baptism rule.
 */
export function SpouseFields({ side, control, setValue, getValues, canWrite, stored, applied, onApplied, maxBirthDate }: SpouseFieldsProps) {
  //#region States
  const fields = MATRIMONY_SPOUSE_FIELDS[side]
  const title = SIDE_TITLE[side]
  const [searchText, setSearchText] = useState('')
  /** The option of the chosen member, kept while later searches no longer return it. */
  const [chosen, setChosen] = useState<{ value: string; label: string }>()
  //#endregion

  //#region Data
  const memberId = useWatch({ control, name: fields.memberId })
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  const members = useMatrimonyMemberSearch({ search: emptyToUndefined(search), pageNumber: 1, pageSize: MATRIMONY_MEMBER_PAGE_SIZE }, canWrite)
  const chosenMemberId = toPositiveInt(memberId)
  const member = useMatrimonyMember(chosenMemberId !== undefined && chosenMemberId !== (applied?.id ?? toPositiveInt(stored?.value ?? '')) ? chosenMemberId : undefined)
  const found = useMemo(() => (members.data?.items ?? []).map((item) => ({ value: idToText(item.id), label: item.detail ? `${item.name} (${item.detail})` : item.name })), [members.data])
  const match = found.find((option) => option.value === memberId)
  if (match && (chosen?.value !== match.value || chosen.label !== match.label)) setChosen(match)
  if (!match && stored && chosen === undefined) setChosen(stored)
  const memberOptions = chosen && chosen.value === memberId && !match ? [chosen, ...found] : found
  //#endregion

  //#region Functions
  const applyMember = useCallback(() => {
    if (!member.data) return
    const values = matrimonySpouseValues(member.data, { fatherName: getValues(fields.fatherName), motherName: getValues(fields.motherName) })
    setValue(fields.firstName, values.firstName, { shouldDirty: true })
    setValue(fields.middleName, values.middleName, { shouldDirty: true })
    setValue(fields.lastName, values.lastName, { shouldDirty: true })
    setValue(fields.dateOfBirth, values.dateOfBirth, { shouldDirty: true })
    setValue(fields.fatherName, values.fatherName, { shouldDirty: true })
    setValue(fields.motherName, values.motherName, { shouldDirty: true })
    onApplied(member.data)
  }, [member.data, setValue, getValues, fields, onApplied])
  //#endregion

  //#region Effects
  // A member chosen in the select fills this side once its data has arrived.
  useClearStaleValue(member.data !== undefined && member.data.id !== applied?.id, true, applyMember)
  //#endregion

  //#region Render
  return (
    <FormSection id={`section${title}`} title={title} description={`Choose a baptised member of the parish, or leave ${title} Member empty and type the details.`}>
      <FormGrid>
        <Show when={canWrite}>
          <FormSpan>
            <FormSelect control={control} id={`ddl${title}Member`} name={fields.memberId} label={`${title} Member`} placeholder={`Select ${side} member`} options={memberOptions} loading={members.isFetching} onSearch={setSearchText} hint="Type the beginning of the last or first name." />
          </FormSpan>
        </Show>
        <FormTextField control={control} id={`txt${title}FirstName`} name={fields.firstName} label="First Name" required autoFocus={side === 'groom'} placeholder="Enter first name" maxLength={MATRIMONY_FIELD_LIMITS.name} />
        <FormTextField control={control} id={`txt${title}MiddleName`} name={fields.middleName} label="Middle Name" placeholder="Enter middle name" maxLength={MATRIMONY_FIELD_LIMITS.name} />
        <FormTextField control={control} id={`txt${title}LastName`} name={fields.lastName} label="Last Name" required placeholder="Enter last name" maxLength={MATRIMONY_FIELD_LIMITS.name} />
        <FormTextField control={control} id={`dtp${title}DateOfBirth`} name={fields.dateOfBirth} label="Date Of Birth" type="date" placeholder="Select date of birth" max={maxBirthDate} />
        <FormTextField control={control} id={`txt${title}FatherName`} name={fields.fatherName} label="Father Name" placeholder="Enter father name" maxLength={MATRIMONY_FIELD_LIMITS.personName} />
        <FormTextField control={control} id={`txt${title}MotherName`} name={fields.motherName} label="Mother Name" placeholder="Enter mother name" maxLength={MATRIMONY_FIELD_LIMITS.personName} />
      </FormGrid>
    </FormSection>
  )
  //#endregion
}
