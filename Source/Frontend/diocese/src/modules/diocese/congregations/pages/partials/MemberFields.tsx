import type { Control, FieldPath } from 'react-hook-form'
import { FormGrid, FormSection, FormSelect, FormRichTextEditor, FormTextField } from '@app/components/formControls'
import { todayIsoDate } from '@app/utilities/dateFormat'
import type { CongregationMemberFormValues } from '../../types/Congregation.types'
import { MEMBER_STATUS_OPTIONS } from '../../utils/congregationUtils'
import { CONGREGATION_MEMBER_LIMITS } from '../../validators/Congregation.validator'

export interface MemberFieldsProps<T extends CongregationMemberFormValues> {
  control: Control<T>
  /** The Entry Date takes the focus (the first text control of a form page). */
  autoFocus?: boolean
}

/** The member fields shared by the Add Member page and the Details tab of the Member Details page: the entry and profession dates, the status with its date, and notes. */
export function MemberFields<T extends CongregationMemberFormValues>({ control, autoFocus }: MemberFieldsProps<T>) {
  //#region Functions
  const today = todayIsoDate()
  const name = (field: keyof CongregationMemberFormValues) => field as FieldPath<T>
  //#endregion

  //#region Render
  return (
    <>
      <FormSection id="sectionMember" title="Membership">
      <FormGrid cols={3}>
        <FormTextField id="dtpMemberEntryDate" control={control} name={name('entryDate')} label="Entry Date" type="date" explainYearRange placeholder="Select entry date" max={today} autoFocus={autoFocus} />
        <FormTextField id="dtpMemberFirstProfessionDate" control={control} name={name('firstProfessionDate')} label="First Profession Date" type="date" explainYearRange placeholder="Select first profession date" max={today} />
        <FormTextField id="dtpMemberPerpetualProfessionDate" control={control} name={name('perpetualProfessionDate')} label="Perpetual Profession Date" type="date" explainYearRange placeholder="Select perpetual profession date" max={today} />
        <FormSelect id="ddlMemberStatus" control={control} name={name('memberStatus')} label="Status" required placeholder="Select status" options={[...MEMBER_STATUS_OPTIONS]} />
        <FormTextField id="dtpMemberStatusDate" control={control} name={name('statusDate')} label="Status Date" type="date" explainYearRange placeholder="Select status date" max={today} />
      </FormGrid>
      </FormSection>
      <FormSection id="sectionMemberNotes" title="Notes">
      <FormRichTextEditor id="txtaMemberNotes" control={control} name={name('notes')} label="Notes" placeholder="Enter notes" maxLength={CONGREGATION_MEMBER_LIMITS.notes} minHeight={140} />
      </FormSection>
    </>
  )
  //#endregion
}
