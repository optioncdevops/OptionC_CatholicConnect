import type { ReactNode } from 'react'
import type { Control } from 'react-hook-form'
import { FormGrid, FormRadioGroup, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField, type FieldOption } from '@app/components/formControls'
import type { JobFormValues } from '../../types/Job.types'
import { JOB_FIELD_LIMITS, JOB_SALARY_PER_OPTIONS } from '../../validators/Job.validator'

export interface JobPlacePayStepProps {
  /** The step bar (Back, Next, Save, Publish, Cancel), drawn as the footer of this step's panel. */
  footer?: ReactNode
  control: Control<JobFormValues>
  workplaceTypes: readonly FieldOption[]
}

/** Step 4, Place And Pay: the workplace type and location, the salary range with its currency and period, and whether seekers see the salary. */
export function JobPlacePayStep({ footer, control, workplaceTypes }: JobPlacePayStepProps) {
  //#region Render
  return (
    <FormSection footer={footer} id="sectionJobPlacePay" title="Place And Pay">
      <FormGrid cols={3}>
        <FormSelect control={control} id="ddlJobWorkplaceType" name="workplaceTypeId" label="Workplace Type" required placeholder="Select workplace type" options={workplaceTypes} searchable={false} />
        <FormTextField control={control} id="txtJobLocation" name="location" label="Location" required autoFocus placeholder="Enter location" maxLength={JOB_FIELD_LIMITS.location} />
        <FormTextField control={control} id="txtJobSalaryFrom" name="salaryFrom" label="Salary From" placeholder="Enter salary from" validationRule="decimalOnly" decimalPlaces={2} maxLength={JOB_FIELD_LIMITS.salaryLength} />
        <FormTextField control={control} id="txtJobSalaryTo" name="salaryTo" label="Salary To" placeholder="Enter salary to" validationRule="decimalOnly" decimalPlaces={2} maxLength={JOB_FIELD_LIMITS.salaryLength} />
        <FormTextField control={control} id="txtJobCurrency" name="currencyCode" label="Currency" hint="A three-letter code such as USD." placeholder="Enter currency" maxLength={JOB_FIELD_LIMITS.currencyCode} />
        <FormRadioGroup control={control} id="rdoJobSalaryPer" name="salaryPer" legend="Per" inline options={JOB_SALARY_PER_OPTIONS} />
        <FormSpan>
          <FormSwitch control={control} id="chkJobShowSalary" name="showSalary" label="Show Salary" description="Seekers see the salary on the job." />
        </FormSpan>
      </FormGrid>
    </FormSection>
  )
  //#endregion
}
