import type { ReactNode } from 'react'
import type { Control } from 'react-hook-form'
import { FormGrid, FormMultiSelect, FormSection, FormSelect, FormSpan, FormTagInput, type FieldOption } from '@app/components/formControls'
import type { JobFormValues } from '../../types/Job.types'
import { JOB_FIELD_LIMITS, JOB_HINTS } from '../../validators/Job.validator'

export interface JobRequirementsStepProps {
  /** The step bar (Back, Next, Save, Publish, Cancel), drawn as the footer of this step's panel. */
  footer?: ReactNode
  control: Control<JobFormValues>
  experienceLevels: readonly FieldOption[]
  educationLevels: readonly FieldOption[]
  /** The fixed list of skills, then the job's skills that are no longer listed (marked and disabled: they can be removed, not chosen again). */
  skills: readonly FieldOption[]
}

/**
 * Step 3, Requirements: the experience and education levels, the skills (searched and chosen from the fixed list, JP1c), the languages and the stated
 * requirements (counts and lengths in `JOB_FIELD_LIMITS`).
 */
export function JobRequirementsStep({ footer, control, experienceLevels, educationLevels, skills }: JobRequirementsStepProps) {
  //#region Render
  return (
    <FormSection footer={footer} id="sectionJobRequirements" title="Requirements">
      <FormGrid cols={3}>
        <FormSelect control={control} id="ddlJobExperienceLevel" name="experienceLevelId" label="Experience Level" placeholder="Select experience level" options={experienceLevels} searchable={false} />
        <FormSelect control={control} id="ddlJobEducationLevel" name="educationLevelId" label="Education Level" placeholder="Select education level" options={educationLevels} searchable={false} />
        <FormMultiSelect control={control} id="ddlJobSkills" name="skillIds" label="Skills" hint={JOB_HINTS.skills} placeholder="Select skills" options={skills} scrollable />
        <FormTagInput control={control} id="txtJobLanguages" name="languages" label="Languages" hint={JOB_HINTS.languages} placeholder="Enter a language" maxTags={JOB_FIELD_LIMITS.languagesMax} />
        <FormSpan>
          <FormTagInput control={control} id="txtJobRequirements" name="requirements" label="Other Requirements" hint={JOB_HINTS.requirements} placeholder="Enter a requirement" maxTags={JOB_FIELD_LIMITS.requirementsMax} />
        </FormSpan>
      </FormGrid>
    </FormSection>
  )
  //#endregion
}
