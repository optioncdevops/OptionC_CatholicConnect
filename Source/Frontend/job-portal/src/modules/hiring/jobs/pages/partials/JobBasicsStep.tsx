import type { ReactNode } from 'react'
import type { Control } from 'react-hook-form'
import { FormGrid, FormSection, FormSelect, FormSpan, FormTextField, type FieldOption } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import type { JobFormValues } from '../../types/Job.types'
import { JOB_FIELD_LIMITS } from '../../validators/Job.validator'

export interface JobBasicsStepProps {
  /** The step bar (Back, Next, Save, Publish, Cancel), drawn as the footer of this step's panel. */
  footer?: ReactNode
  control: Control<JobFormValues>
  hiringUnits: readonly FieldOption[]
  categories: readonly FieldOption[]
  employmentTypes: readonly FieldOption[]
  /** The chosen unit is a diocese: the Curia Office field applies. */
  showCuriaOffice: boolean
}

/** Step 1, Basics: who the job is for (the poster's unit or an institution it sponsors), the Curia office of a diocese job, the title, category, type and openings. */
export function JobBasicsStep({ footer, control, hiringUnits, categories, employmentTypes, showCuriaOffice }: JobBasicsStepProps) {
  //#region Render
  return (
    <FormSection footer={footer} id="sectionJobBasics" title="Basics" description="Choosing who you hire for proposes that unit's location on the Place And Pay step.">
      <FormGrid cols={3}>
        <FormSpan>
          <FormTextField control={control} id="txtJobTitle" name="title" label="Job Title" required autoFocus placeholder="Enter job title" maxLength={JOB_FIELD_LIMITS.title} />
        </FormSpan>
        <FormSelect control={control} id="ddlJobHiringFor" name="hiringUnit" label="Hiring For" required placeholder="Select hiring for" options={hiringUnits} clearable={false} />
        <Show when={showCuriaOffice}>
          <FormTextField control={control} id="txtJobCuriaOffice" name="curiaOffice" label="Curia Office" placeholder="Enter curia office" maxLength={JOB_FIELD_LIMITS.curiaOffice} />
        </Show>
        <FormSelect control={control} id="ddlJobCategory" name="categoryId" label="Category" required placeholder="Select category" options={categories} />
        <FormSelect control={control} id="ddlJobEmploymentType" name="employmentTypeId" label="Employment Type" required placeholder="Select employment type" options={employmentTypes} searchable={false} />
        <FormTextField control={control} id="txtJobOpenings" name="openings" label="Openings" required placeholder="Enter openings" inputFormat="digits" maxLength={JOB_FIELD_LIMITS.openingsDigits} />
      </FormGrid>
    </FormSection>
  )
  //#endregion
}
