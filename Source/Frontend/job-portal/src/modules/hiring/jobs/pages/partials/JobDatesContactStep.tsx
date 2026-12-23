import type { ReactNode } from 'react'
import type { Control } from 'react-hook-form'
import { FormGrid, FormSection, FormTextField } from '@app/components/formControls'
import { todayIsoDate } from '@app/utilities/dateFormat'
import type { JobFormValues } from '../../types/Job.types'
import { JOB_FIELD_LIMITS } from '../../validators/Job.validator'

export interface JobDatesContactStepProps {
  /** The step bar (Back, Next, Save, Publish, Cancel), drawn as the footer of this step's panel. */
  footer?: ReactNode
  control: Control<JobFormValues>
}

/** Step 5, Dates And Contact: the work start date (the first day of the job, which may be after the closing date), the closing date for applications (today or later) and the contact person shown with the job. */
export function JobDatesContactStep({ footer, control }: JobDatesContactStepProps) {
  //#region Render
  return (
    <FormSection footer={footer} id="sectionJobDatesContact" title="Dates And Contact">
      <FormGrid cols={3}>
        <FormTextField control={control} id="dtpJobStartDate" name="startDate" label="Work Start Date" type="date" placeholder="Select work start date" />
        <FormTextField control={control} id="dtpJobClosingDate" name="closingDate" label="Closing Date" type="date" required placeholder="Select closing date" min={todayIsoDate()} />
        <FormTextField control={control} id="txtJobContactName" name="contactName" label="Contact Name" autoFocus placeholder="Enter contact name" maxLength={JOB_FIELD_LIMITS.contactName} />
        <FormTextField control={control} id="txtJobContactEmail" name="contactEmail" label="Contact Email" type="email" placeholder="Enter contact email" maxLength={JOB_FIELD_LIMITS.contactEmail} />
        <FormTextField control={control} id="txtJobContactPhone" name="contactPhone" label="Contact Phone" type="tel" inputFormat="phone" placeholder="Enter contact phone" maxLength={JOB_FIELD_LIMITS.contactPhone} />
      </FormGrid>
    </FormSection>
  )
  //#endregion
}
